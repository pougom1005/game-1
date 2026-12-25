using System;
using System.Collections.Generic;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed partial class ProgressRecord
    {
        [Serializable] public sealed class Discovery
        {
            public string key;
            public int count,paidSteps;
        }
        [Serializable] public sealed class Expedition
        {
            public LabyrinthKind kind;
            public int tier,floor,stage,attempts,clears,highestReward;
            public long kills;
            public double fastest,seconds;
        }
        [Serializable] public sealed class GuildPeriod
        {
            public Schedule schedule;
            public string period,lastLogin;
            public int claimedMask;
            public int[] counts=new int[5];
        }
        public List<Discovery> discoveries=new();
        public List<Expedition> expeditions=new();
        public List<GuildPeriod> periods=new();
        public List<string> receipts=new();
        public string lastSettlement;

        // 이전 버전 JSON에는 새 필드가 없으므로 기존 식별자와 구매 기록을 유지한 채 보완한다.
        public void Upgrade()
        {
            discoveries??=new();
            expeditions??=new();
            periods??=new();
            receipts??=new();
            characters??=new();
            purchases??=new();
            skins??=new();
            pets??=new();
            petId??="";
            run??=new();
            passes??=new();
            objectives??=new();
            foreach(var pass in passes)
            {
                if(pass==null) continue;
                pass.claimed??=new();
                Array.Resize(ref pass.quests,7);
            }
            foreach(var p in periods) if(p!=null) Array.Resize(ref p.counts,5);
        }
        public Expedition History(LabyrinthKind kind,int tier)
        {
            var entry=expeditions.Find(x=>x.kind==kind && x.tier==tier);
            if(entry==null) {entry=new(){kind=kind,tier=tier};expeditions.Add(entry);}
            return entry;
        }
    }
}
