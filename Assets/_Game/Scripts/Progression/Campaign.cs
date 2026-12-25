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
    [Serializable] public sealed partial class ProgressRecord
    {
        [Serializable] public sealed class Purchase { public string job, passive; public int rank; }
        public int mana, awakening;
        [SerializeField,UnityEngine.Serialization.FormerlySerializedAs("level")] int legacyLevel=1;
        public int level
        {
            get=>Hero(jobId).level;
            set=>Hero(jobId).level=Mathf.Clamp(value,1,30);
        }
        [Serializable] public sealed class CharacterRecord
        {
            public string id,skin;
            public int level=1;
            public bool owned;
        }
        public List<CharacterRecord> characters=new();
        public CharacterRecord Hero(string id)
        {
            var found=characters.Find(x=>x.id==id);
            if(found!=null) return found;
            found=new CharacterRecord{id=id,owned=id=="warrior",level=id=="warrior"?Mathf.Clamp(legacyLevel,1,30):1};
            characters.Add(found);
            return found;
        }
        public int diamonds,moonstones,rareTickets;
        public List<string> skins=new();
        public bool unlocked;
        public int trialTier, awakeningTier;
        public int Highest(LabyrinthKind kind)=>kind==LabyrinthKind.TrialLabyrinth?trialTier:awakeningTier;
        public string jobId, weaponId;
        public List<Purchase> purchases = new();

        public int Rank(string job,string id) =>
            purchases.Find(p=>p.job==job && p.passive==id)?.rank ?? 0;
    }

    // 영구 기록과 진행 중인 도전의 시작 지점(RunCheckpoint)만 직렬화하고 전투 객체는 저장하지 않는다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class Campaign
    {
        public static ProgressRecord Record { get; private set; } = new();
        public static GrowthData Rules { get; private set; }
        public static ClassData Job { get; private set; }
        public static WeaponData Weapon { get; private set; }
        public static LabyrinthKind Destination { get; private set; }
        public static int Tier {get;private set;}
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
            PeriodKey=s=>PeriodAt(DateTime.UtcNow,s);
            Record = new();
            Rules = null;
            Job = null;
            Weapon = null;
            Pet = null;
            Loading = Running = Returning = Resuming = settled = busy = false;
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
            Record.Upgrade();
        }

        internal static void Arrive(GrowthData rules)
        {
            if(!Rules && store==null)
            {
                string directory=Application.persistentDataPath;
#if UNITY_EDITOR
                if(UnityEditor.SessionState.GetBool("DarkFantasy.IsolatedTests",false))
                    directory=System.IO.Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N"));
#endif
                Connect(new LocalProgressStore(directory,MockPurchaseService.Available));
            }
            Rules = rules;
            if(string.IsNullOrEmpty(Record.activePass) && rules.passes.Length==1 && rules.passes[0])
                Record.activePass=rules.passes[0].id;
            Running = false;
            var group = Array.Find(rules.classes,x=>x.job.id==Record.jobId && Record.Hero(x.job.id).owned) ?? rules.classes[0];
            Job = group.job;
            Weapon = Array.Find(Job.exclusiveWeapons,x=>x && x.id==Record.weaponId && Valid(Job,x));
            if (!Weapon) Weapon = Array.Find(Job.exclusiveWeapons,x=>Valid(Job,x));
            Record.jobId = Job.id;
            // 없어진 무기를 저장한 기록은 첫 번째 무기(철검)로 바꾸고 바로 저장한다.
            string gear = Weapon ? Weapon.id : "";
            bool replaced = !string.IsNullOrEmpty(Record.weaponId) && Record.weaponId != gear;
            Record.weaponId = gear;
            if (replaced) Flush();
            RestorePet();
            RefreshGuild();
            Time.timeScale = 1;
        }

        public static bool Valid(ClassData job,WeaponData weapon) => job && weapon && weapon.allowedClass==job &&
            weapon.weaponPrefab && Array.IndexOf(job.exclusiveWeapons,weapon)>=0;

        public static bool Choose(ClassData job, WeaponData weapon)
        {
            if (!InTown || !job || !Record.Hero(job.id).owned || Rules.For(job)==null || !Valid(job,weapon)) return false;
            Job = job;
            Weapon = weapon;
            Record.jobId = job.id;
            Record.weaponId = weapon.id;
            Notify();
            return true;
        }

        internal static void Flush()=>store?.Save(Record);

        static void Notify()
        {
            store?.Save(Record);
            Changed?.Invoke();
        }

        public static int Balance(CurrencyType currency) => currency==CurrencyType.ManaStone ? Record.mana :
            currency==CurrencyType.AwakeningStone ? Record.awakening : currency==CurrencyType.Diamond?Record.diamonds:currency==CurrencyType.Moonstone?Record.moonstones:0;

        // 지급과 소비는 요청 키로 멱등 처리한다. 잔액과 구매 결과를 함께 확정한 뒤 알린다.
        static bool Transact(CurrencyType currency,int delta,string key,Action commit)
        {
            long after = (long)Balance(currency)+delta;
            if (busy || delta==0 || after<0 || after>int.MaxValue || string.IsNullOrWhiteSpace(key) || Record.receipts.Contains(key) ||
                currency is not (CurrencyType.ManaStone or CurrencyType.AwakeningStone) ||
                !transactions.Add(key)) return false;
            busy = true;
            try
            {
                if (currency==CurrencyType.ManaStone) Record.mana=(int)after;
                else Record.awakening=(int)after;
                commit?.Invoke();
                Record.receipts.Add(key);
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
            return cost>0 && Transact(CurrencyType.ManaStone,-cost,"level/"+Job.id+"/"+expectedLevel,()=>Record.level++);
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

        public static bool Enter(LabyrinthKind kind,int tier=0)
        {
            if (tier<0 || tier>4 || tier>Record.Highest(kind)) return false;
            if (!InTown || !Valid(Job,Weapon) ||
                (kind!=LabyrinthKind.TrialLabyrinth && (kind!=LabyrinthKind.AwakeningLabyrinth || !Record.unlocked))) return false;
            Tier=tier;
            Destination=kind;
            runId=Guid.NewGuid().ToString("N");
            settled=false;
            Reward=0;
            Resuming=false;
            if(!Travel("LabyrinthTest",true)) return false;
            Record.run=new();
            return true;
        }

        internal static void Settle(LabyrinthRunState run)
        {
            if(!Running || settled || !run.Ended || run.Data.kind!=Destination || run.Tier!=Tier ||
                string.IsNullOrEmpty(runId) || Record.lastSettlement==runId) return;
            settled=true;
            Record.run=new();
            Record.lastSettlement=runId;
            run.Payout.Record(run,Record.History(Destination,Tier));
            bool trial=Destination==LabyrinthKind.TrialLabyrinth;
            if(run.Cleared && run.Final)
            {
                Report(Goal.Clear);
                Report(Goal.TierClear);
                int next=Math.Min(4,Tier+1);
                if(trial)
                {
                    Record.unlocked=true;
                    Record.trialTier=Math.Max(next,Record.trialTier);
                }
                else Record.awakeningTier=Math.Max(next,Record.awakeningTier);
            }
            // 해금, 기록, 최종 보상은 결과 창을 열기 전에 한 번만 저장한다.
            Reward=Math.Min(run.Payout.Amount,int.MaxValue-(trial?Record.mana:Record.awakening));
            if(trial) Record.mana+=Reward; else Record.awakening+=Reward;
            Notify();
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
