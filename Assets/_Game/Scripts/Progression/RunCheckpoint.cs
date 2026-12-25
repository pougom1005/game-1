using System;
using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    public sealed partial class ProgressRecord
    {
        [Serializable] public sealed class SavedItem
        {
            public int slot;
            public string id;
            public bool relic;
        }
        // 진행 중인 미궁 도전. 테마 선택 방이나 스테이지에 들어선 순간의 상태만 담으며, 도전이 끝나면 비운다.
        [Serializable] public sealed class SavedRun
        {
            public bool active;
            public string id,job,weapon;
            public LabyrinthKind kind;
            public int tier,seed,floor,stage;
            // 테마 선택 방에 있었는지와 층마다 고른 테마의 ID
            public bool choosing;
            public string[] themes=new string[5];
            public int gold,level;
            public long experience;
            public float health;
            public List<SavedItem> items=new();
            public bool[] paidFloors=new bool[5];
            public int[] kills=new int[5];
            public double floorReward,killReward,seconds;
        }
        public SavedRun run=new();
    }

    public static partial class Campaign
    {
        // 저장된 도전을 이어서 시작하는 중인지. 미궁 씬이 한 번 읽고 지운다.
        internal static bool Resuming { get; set; }

        public static ProgressRecord.SavedRun Saved
        {
            get
            {
                var run=Record.run;
                return run!=null && run.active && !string.IsNullOrEmpty(run.id) && run.floor is >=1 and <=5 && run.stage is >=1 and <=5 &&
                    run.tier is >=0 and <=4 && run.themes?.Length==5 && run.paidFloors?.Length==5 && run.kills?.Length==5 && run.items!=null?run:null;
            }
        }

        // 저장 당시의 직업과 무기로 바꾼 뒤 같은 도전을 계속한다.
        public static bool Continue()
        {
            var saved=Saved;
            if(!InTown || saved==null) return false;
            var job=Array.Find(Rules.classes,x=>x.job.id==saved.job && Record.Hero(x.job.id).owned)?.job;
            if(!job) return false;
            var gear=Array.Find(job.exclusiveWeapons,x=>x && x.id==saved.weapon && Valid(job,x));
            if(!gear) gear=Array.Find(job.exclusiveWeapons,x=>Valid(job,x));
            if(!gear || (job!=Job || gear!=Weapon) && !Choose(job,gear)) return false;
            Tier=saved.tier;
            Destination=saved.kind;
            runId=saved.id;
            settled=false;
            Reward=0;
            return Resuming=Travel("LabyrinthTest",true);
        }

        internal static void Checkpoint(LabyrinthRunState run,bool choosing,SkillController player)
        {
            if(!Running || settled || run==null || run.Ended || string.IsNullOrEmpty(runId)) return;
            var save=new ProgressRecord.SavedRun
            {
                active=true, id=runId, job=Job.id, weapon=Weapon?Weapon.id:"", kind=run.Data.kind, tier=run.Tier, seed=run.Seed,
                floor=run.Floor, stage=run.StageNumber, choosing=choosing, themes=(string[])run.Themes.Clone(),
                gold=run.Gold, level=run.Economy.Level, experience=run.Economy.Experience, health=player.Stats.Health.Current
            };
            foreach(var entry in player.Slots.Items())
                save.items.Add(new(){slot=entry.Slot,id=entry.Item.id,relic=entry.Relic!=null});
            run.Payout.Write(save);
            Record.run=save;
            Flush();
        }
    }
}
