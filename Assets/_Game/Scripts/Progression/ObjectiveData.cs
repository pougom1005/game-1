using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy.Data
{
    public enum Schedule { Achievement, Daily, Weekly, Monthly }
    public enum Goal { Normal, Elite, MiniBoss, Boss, FinalBoss, Clear, Relic, Chest, TierClear }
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
        // 실제 갱신 시각이 정해질 때 기간 키 공급자를 연결한다.
        public static Func<Schedule,string> PeriodKey {get;set;}=_=>"preview";
        internal static void Report(Goal goal)
        {
            if (!Running || !Rules) return;
            var pass=ActivePass;
            if (pass && goal<=Goal.FinalBoss) EarnXP(pass.killXP);
            if (pass && goal==Goal.Clear) EarnXP(pass.clearXP);
            foreach(var task in Rules.objectives)
            {
                if(task==null || string.IsNullOrWhiteSpace(task.id) || task.goal!=goal ||
                    (goal==Goal.TierClear && task.tier!=Tier)) continue;
                var progress=Record.State(task);
                if(!progress.claimed && progress.count<task.target) progress.count++;
            }
        }
        public static bool ClaimGoal(ObjectiveData task)
        {
            if(!InTown || task==null || string.IsNullOrWhiteSpace(task.id) || task.target<=0 ||
                Array.IndexOf(Rules.objectives,task)<0) return false;
            var state=Record.State(task);
            if(state.claimed || state.count<task.target || !Credit(new TrackReward{diamonds=task.diamonds})) return false;
            state.claimed=true;
            EarnXP(task.passXP);
            Notify();
            return true;
        }
        internal static void RoomCompleted()
        {
            if(!Running || !Rules) return;
            if(ActivePass) EarnXP(ActivePass.roomXP);
            Notify();
        }
    }
}
