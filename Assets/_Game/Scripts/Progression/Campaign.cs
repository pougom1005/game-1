using System;
using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasy
{
    public interface IProgressStore
    {
        ProgressRecord Load();
        void Save(ProgressRecord record);
    }

    // 저장 시 에셋 참조 대신 고유 ID와 누적 진행 상태만 전달한다.
    [Serializable] public sealed class ProgressRecord
    {
        [Serializable] public sealed class Purchase { public string job, passive; public int rank; }
        public int level = 1, mana, awakening;
        public bool unlocked;
        public string jobId, weaponId;
        public List<Purchase> purchases = new();

        public int Rank(string job,string id) =>
            purchases.Find(p=>p.job==job && p.passive==id)?.rank ?? 0;
    }

    // 플레이 세션 안에서만 유지한다. 방, 전투 객체, 인벤토리 참조는 보관하지 않는다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Campaign
    {
        public static ProgressRecord Record { get; private set; } = new();
        public static GrowthData Rules { get; private set; }
        public static ClassData Job { get; private set; }
        public static WeaponData Weapon { get; private set; }
        public static LabyrinthKind Destination { get; private set; }
        public static bool Loading { get; private set; }
        public static bool Running { get; private set; }
        public static bool Returning { get; private set; }
        public static int Reward { get; private set; }
        public static event Action Changed;
        static bool settled, busy;
        static readonly HashSet<string> transactions = new();
        static string runId;
        static IProgressStore store;
        public static bool InTown => Rules && !Running && !Loading && SceneManager.GetActiveScene().name=="Town";
        public static bool AppliesTo(GameObject owner) => Rules && (owner.scene.name=="Town" ||
            (Running && owner.scene.name=="LabyrinthTest"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Record = new();
            Rules = null;
            Job = null;
            Weapon = null;
            Loading = Running = Returning = settled = busy = false;
            Changed = null;
            transactions.Clear();
            store = null;
            Reward = 0;
        }

        public static void Connect(IProgressStore storage)
        {
            if (Rules) return;
            store = storage;
            Record = store?.Load() ?? new();
        }

        internal static void Arrive(GrowthData rules)
        {
            Rules = rules;
            Running = false;
            var group = Array.Find(rules.classes,x=>x.job.id==Record.jobId) ?? rules.classes[0];
            Job = group.job;
            Weapon = Array.Find(Job.exclusiveWeapons,x=>x && x.id==Record.weaponId && Valid(Job,x));
            if (!Weapon) Weapon = Array.Find(Job.exclusiveWeapons,x=>Valid(Job,x));
            Record.jobId = Job.id;
            Record.weaponId = Weapon ? Weapon.id : "";
            Time.timeScale = 1;
        }

        public static bool Valid(ClassData job,WeaponData weapon) => job && weapon && weapon.allowedClass==job &&
            weapon.weaponPrefab && Array.IndexOf(job.exclusiveWeapons,weapon)>=0;

        public static bool Choose(ClassData job, WeaponData weapon)
        {
            if (!InTown || !job || Rules.For(job)==null || !Valid(job,weapon)) return false;
            Job = job;
            Weapon = weapon;
            Record.jobId = job.id;
            Record.weaponId = weapon.id;
            Notify();
            return true;
        }

        static void Notify()
        {
            store?.Save(Record);
            Changed?.Invoke();
        }

        public static int Balance(CurrencyType currency) => currency==CurrencyType.ManaStone ? Record.mana :
            currency==CurrencyType.AwakeningStone ? Record.awakening : 0;

        // 지급과 소비는 요청 키로 멱등 처리한다. 잔액과 구매 결과를 함께 확정한 뒤 알린다.
        static bool Transact(CurrencyType currency,int delta,string key,Action commit)
        {
            long after = (long)Balance(currency)+delta;
            if (busy || delta==0 || after<0 || after>int.MaxValue || string.IsNullOrWhiteSpace(key) ||
                currency is not (CurrencyType.ManaStone or CurrencyType.AwakeningStone) ||
                !transactions.Add(key)) return false;
            busy = true;
            try
            {
                if (currency==CurrencyType.ManaStone) Record.mana=(int)after;
                else Record.awakening=(int)after;
                commit?.Invoke();
                Notify();
                return true;
            }
            finally { busy=false; }
        }

        public static bool Grant(CurrencyType type,int amount,string request) =>
            amount>0 && !string.IsNullOrWhiteSpace(request) && Transact(type,amount,"grant/"+request,null);
        public static bool Spend(CurrencyType type,int amount,string request) =>
            amount>0 && !string.IsNullOrWhiteSpace(request) && Transact(type,-amount,"spend/"+request,null);

        public static bool LevelUp(int expectedLevel)
        {
            if (!InTown || expectedLevel!=Record.level || expectedLevel>=GrowthData.MaxLevel) return false;
            int cost=Rules.levels[expectedLevel-1].cost;
            return cost>0 && Transact(CurrencyType.ManaStone,-cost,"level/"+expectedLevel,()=>Record.level++);
        }

        public static bool Buy(int index,int expectedRank)
        {
            if (!InTown || index<0 || index>=6 || Record.level<(index+1)*5) return false;
            var list=Rules.For(Job).passives;
            if (index>=list.Length) return false;
            var data=list[index];
            int rank=Record.Rank(Job.id,data.id);
            if (rank!=expectedRank || rank>=data.ranks.Length) return false;
            int cost=data.ranks[rank].cost;
            return cost>0 && Transact(CurrencyType.AwakeningStone,-cost,$"rank/{Job.id}/{data.id}/{rank}",()=>
            {
                var entry=Record.purchases.Find(x=>x.job==Job.id && x.passive==data.id);
                if (entry==null)
                {
                    entry=new ProgressRecord.Purchase{job=Job.id,passive=data.id};
                    Record.purchases.Add(entry);
                }
                entry.rank++;
            });
        }

        public static bool Enter(LabyrinthKind kind)
        {
            if (!InTown || !Valid(Job,Weapon) ||
                (kind!=LabyrinthKind.TrialLabyrinth && (kind!=LabyrinthKind.AwakeningLabyrinth || !Record.unlocked))) return false;
            Destination=kind;
            runId=Guid.NewGuid().ToString("N");
            settled=false;
            Reward=0;
            return Travel("LabyrinthTest",true);
        }

        internal static void Unlock()
        {
            if (!Running || Record.unlocked || Destination!=LabyrinthKind.TrialLabyrinth) return;
            Record.unlocked=true;
            Notify();
        }

        internal static void Settle(LabyrinthRunState run)
        {
            if (!Running || settled || !run.Ended) return;
            settled=true;
            if (run.Cleared && run.Final && run.Data.kind==LabyrinthKind.TrialLabyrinth &&
                Grant(CurrencyType.ManaStone,Rules.trialReward,runId)) Reward=Rules.trialReward;
        }

        public static bool Return() => Running && settled && Travel("Town",false);

        static bool Travel(string scene,bool entering)
        {
            if (Loading || !Application.CanStreamedLevelBeLoaded(scene)) return false;
            Loading=true;
            Running=entering;
            Returning=!entering;
            Time.timeScale=0;
            var operation=SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single);
            operation.completed += _=> { Loading=false; Time.timeScale=1; };
            return true;
        }
    }
}
