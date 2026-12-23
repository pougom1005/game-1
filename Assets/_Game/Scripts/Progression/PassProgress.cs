using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [Serializable] public sealed class PassProgressData
    {
        public string id;
        public int level,xp;
        public bool premium,complete;
        public List<int> claimed=new();
        public int[] quests=new int[7];
        public bool CanClaim(PassData data,int index,bool paid)
        {
            if (!data || data.id!=id || index<0 || index>=level || index>=data.levels.Length ||
                (paid && !premium) || claimed.Contains(index+(paid?50:0))) return false;
            var row=data.levels[index];
            var reward=paid?row.premium:row.free;
            return reward.Valid && reward.Present;
        }
        internal void Evaluate(PassData data)
        {
            complete=false;
            if(level<50 || data.levels.Length!=50) return;
            for(int i=0;i<50;i++)
                if(CanClaim(data,i,false) || CanClaim(data,i,true)) return;
            // 미완성 보상표는 이후 보상 추가 시 다시 검사할 수 있다.
            complete=true;
        }
    }
    public sealed partial class ProgressRecord
    {
        public string activePass;
        public List<PassProgressData> passes=new();
        public PassProgressData Track(PassData data)
        {
            var progress=passes.Find(x=>x.id==data.id);
            if (progress==null) {progress=new(){id=data.id};passes.Add(progress);}
            return progress;
        }
    }
    public static partial class Campaign
    {
        public static PassData ActivePass=>Rules ? Array.Find(Rules.passes,x=>x && x.id==Record.activePass) : null;
        public static bool SelectPass(PassData data)
        {
            if (!InTown || !data || string.IsNullOrWhiteSpace(data.id) || data.levels.Length!=50 ||
                Array.IndexOf(Rules.passes,data)<0) return false;
            Record.activePass=data.id;
            Record.Track(data).Evaluate(data);
            Notify();
            return true;
        }
        internal static void Quest(Goal goal)
        {
            var pass=ActivePass;
            if(!pass) return;
            var track=Record.Track(pass);
            if(track.level>=50) return;
            int i=goal switch
            {
                Goal.Chest=>3, Goal.Skill=>4, Goal.Relic=>5, Goal.Clear=>6,
                _=>KillGroup(goal)
            };
            if(i<0 || pass.targets[i]<1 || ++track.quests[i]<pass.targets[i]) return;
            track.quests[i]=0;
            EarnXP(pass.experience[i]);
        }

        internal static void EarnXP(int amount)
        {
            var data=ActivePass;
            if(amount<=0 || !data || data.levels.Length!=50) return;
            var record=Record.Track(data);
            if(record.complete || record.level>=50) return;
            long sum=(long)record.xp+amount;
            while(record.level<50 && sum>=data.Required(record.level))
            {
                sum-=data.Required(record.level);
                record.level++;
            }
            record.xp=record.level==50?0:(int)sum;
            record.Evaluate(data);
        }
        public static bool Claim(PassData data,int index,bool paid)
        {
            if (!InTown || !data || Array.IndexOf(Rules.passes,data)<0 || data.levels.Length!=50) return false;
            var record=Record.Track(data);
            if(!record.CanClaim(data,index,paid)) return false;
            var row=data.levels[index];
            var reward=paid?row.premium:row.free;
            if(!Credit(reward)) return false;
            record.claimed.Add(index+(paid?50:0));
            record.Evaluate(data);
            Notify();
            return true;
        }
        static bool Credit(TrackReward reward)
        {
            if(!reward.Valid || (long)Record.diamonds+reward.diamonds>int.MaxValue ||
                (long)Record.mana+reward.mana>int.MaxValue || (long)Record.awakening+reward.awakening>int.MaxValue ||
                (long)Record.rareTickets+reward.tickets>int.MaxValue) return false;
            Record.diamonds+=reward.diamonds;
            Record.mana+=reward.mana;
            Record.awakening+=reward.awakening;
            Record.rareTickets+=reward.tickets;
            if(reward.skin && !Record.skins.Contains(reward.skin.id)) Record.skins.Add(reward.skin.id);
            return true;
        }
    }
}
