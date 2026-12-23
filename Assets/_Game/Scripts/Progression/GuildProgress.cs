using System;
using DarkFantasy.Data;

namespace DarkFantasy.Data
{
    [Serializable] public sealed class GuildTable
    {
        public int[] targets;
        public int[] rewards;
        public GuildTable(int[] goals,int[] amounts) {targets=goals;rewards=amounts;}
        public int Points(ProgressRecord.GuildPeriod period)
        {
            int points=0;
            for(int i=0;i<5;i++) if(period.counts[i]>=targets[i]) points+=20;
            return points;
        }
    }
}

namespace DarkFantasy
{
    public static partial class Campaign
    {
        // 한국 표준시 06시를 기준으로 날짜를 이동한 뒤 월요일과 매월 1일을 계산한다.
        public static string PeriodAt(DateTime utc,Schedule schedule)
        {
            var day=utc.AddHours(9).AddHours(-6).Date;
            if(schedule==Schedule.Weekly) day=day.AddDays(-(((int)day.DayOfWeek+6)%7));
            if(schedule==Schedule.Monthly) day=day.AddDays(1-day.Day);
            return day.ToString("yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture);
        }
        public static Func<Schedule,string> PeriodKey {get;set;}=s=>PeriodAt(DateTime.UtcNow,s);

        public static ProgressRecord.GuildPeriod Guild(Schedule schedule)=>
            Record.periods.Find(p=>p.schedule==schedule);

        static bool Pay(ProgressRecord.GuildPeriod period,int index)
        {
            var data=Rules.guild[(int)period.schedule-1];
            if(index<0 || index>=5 || (period.claimedMask & (1<<index))!=0 || data.Points(period)<20*(index+1)) return false;
            int amount=data.rewards[index];
            var reward=index switch
            {
                0 or 2=>new TrackReward{mana=amount},
                1 or 3=>new TrackReward{awakening=amount},
                _=>new TrackReward{diamonds=amount}
            };
            if(!Credit(reward)) return false;
            period.claimedMask|=1<<index;
            return true;
        }

        public static void RefreshGuild(bool save=true)
        {
            if(!Rules) return;
            bool changed=false;
            string today=PeriodKey(Schedule.Daily);
            for(int i=1;i<=3;i++)
            {
                var schedule=(Schedule)i;
                string key=PeriodKey(schedule);
                var state=Guild(schedule);
                if(state==null)
                {
                    state=new(){schedule=schedule,period=key};
                    Record.periods.Add(state);
                }
                if(string.CompareOrdinal(key,state.period)<0) continue;
                if(state.period!=key)
                {
                    for(int j=0;j<5;j++) Pay(state,j);
                    state.period=key;
                    state.claimedMask=0;
                    Array.Clear(state.counts,0,5);
                    state.lastLogin=null;
                    changed=true;
                }
                if(string.CompareOrdinal(today,state.lastLogin)>0)
                {
                    state.lastLogin=today;
                    state.counts[0]++;
                    changed=true;
                }
            }
            if(changed && save) Notify();
        }

        internal static int KillGroup(Goal goal)=>goal switch
        {
            Goal.Normal=>0, Goal.Elite=>1, Goal.MiniBoss or Goal.Boss or Goal.FinalBoss=>2, _=>-1
        };
        static void AdvanceGuild(Goal goal)
        {
            int index=goal==Goal.Clear?4:KillGroup(goal)+1;
            if(index==0) return;
            RefreshGuild(false);
            foreach(var state in Record.periods)
            {
                int cap=Rules.guild[(int)state.schedule-1].targets[index];
                if(state.counts[index]<cap) state.counts[index]++;
            }
        }

        public static bool ClaimGuild(Schedule schedule,string expectedPeriod,int index=-1)
        {
            if(!InTown || schedule==Schedule.Achievement) return false;
            RefreshGuild();
            var period=Guild(schedule);
            if(period==null || period.period!=expectedPeriod) return false;
            bool changed=false;
            for(int i=0;i<5;i++) if(index==-1 || i==index) changed|=Pay(period,i);
            if(changed) Notify();
            return changed;
        }
    }
}
