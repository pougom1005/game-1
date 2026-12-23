using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy.Data
{
    public enum Schedule { Achievement, Daily, Weekly, Monthly }
    public enum Goal { Normal, Elite, MiniBoss, Boss, FinalBoss, Clear, Relic, Chest, TierClear, Skill }
    [Serializable] public sealed class ObjectiveData
    {
        public string id,title;
        public Schedule schedule;
        public Goal goal;
        [Range(0,4)] public int tier;
        [Min(1)] public int target=1;
        [Min(0)] public int diamonds,passXP;
    }
}
namespace DarkFantasy
{
    public sealed partial class ProgressRecord
    {
        [Serializable] public sealed class ObjectiveState
        {
            public string id,period;
            public int count;
            public bool claimed;
        }
        public List<ObjectiveState> objectives=new();
        public ObjectiveState State(ObjectiveData data)
        {
            string period=data.schedule==Schedule.Achievement?"permanent":Campaign.PeriodKey(data.schedule);
            var result=objectives.Find(x=>x.id==data.id && x.period==period);
            if(result==null) {result=new(){id=data.id,period=period}; objectives.Add(result);}
            return result;
        }
    }
    public static partial class Campaign
    {
        public static string CatalogKey(UnityEngine.Object data)=>data switch
        {
            CommonSkillData skill=>"skill/"+skill.id, RelicData relic=>"relic/"+relic.id,
            EnemyData enemy=>"enemy/"+enemy.id, _=>null
        };

        internal static void Discover(UnityEngine.Object data)
        {
            if(!Running || !Rules) return;
            string key=CatalogKey(data);
            if(key==null || key.EndsWith("/")) return;
            var state=Record.discoveries.Find(x=>x.key==key);
            if(state==null) { state=new(){key=key}; Record.discoveries.Add(state); }
            if(state.count<int.MaxValue) state.count++;
            int due=Math.Min(10,state.count/100)-state.paidSteps;
            if(due>0 && Credit(new TrackReward{diamonds=due*100})) state.paidSteps+=due;
        }

        internal static void Acquired(ItemData item,ItemSource source)
        {
            // 장비 이동, 시작 장비 및 디버그 지급은 새 보상으로 세지 않는다.
            if(!Running || source==ItemSource.General || item is not SharedItemData) return;
            Discover(item);
            Report(item is RelicData?Goal.Relic:Goal.Skill);
        }

        internal static void Report(Goal goal)
        {
            if (!Running || !Rules) return;
            AdvanceGuild(goal);
            Quest(goal);
            foreach(var task in Rules.objectives)
            {
                if(task==null || task.schedule!=Schedule.Achievement || string.IsNullOrWhiteSpace(task.id) || task.goal!=goal ||
                    (goal==Goal.TierClear && task.tier!=Tier)) continue;
                var progress=Record.State(task);
                if(!progress.claimed && progress.count<task.target) progress.count++;
            }
        }
        public static bool ClaimGoal(ObjectiveData task)
        {
            if(!InTown || task==null || task.schedule!=Schedule.Achievement || string.IsNullOrWhiteSpace(task.id) || task.target<=0 ||
                Array.IndexOf(Rules.objectives,task)<0) return false;
            var state=Record.State(task);
            if(state.claimed || state.count<task.target || !Credit(new TrackReward{diamonds=task.diamonds})) return false;
            state.claimed=true;
            Notify();
            return true;
        }
        internal static void RoomCompleted()
        {
            if(!Running || !Rules) return;
            Notify();
        }
    }
}
