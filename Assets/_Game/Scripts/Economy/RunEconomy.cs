using System;
using System.Linq;
using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;
using Random = System.Random;

namespace DarkFantasy
{
    public sealed class RewardOffer
    {
        public readonly ItemSource Source;
        public readonly OfferRules Rules;
        public readonly int Count;
        public readonly string Title;
        public readonly int Level;
        public bool Merchant=>Source==ItemSource.SkillMerchant;
        public bool IsShop => Source==ItemSource.Shop;
        public bool IsLevel => Source==ItemSource.LevelUp;
        public bool Opened { get; internal set; }
        public bool Claiming { get; internal set; }
        public bool Complete { get; internal set; }
        public int Refreshes { get; internal set; }
        public int Requested { get; internal set; }
        public int Missing => Requested-Items.Count;
        public IReadOnlyList<SharedItemData> Items { get; internal set; }=Array.Empty<SharedItemData>();
        internal readonly HashSet<int> sold=new();
        public bool Sold(int i) => sold.Contains(i);
        public int Remaining => Items.Count-sold.Count;

        internal RewardOffer(ItemSource source,OfferRules rules,string title,int level=0)
        {
            Source=source;
            Rules=rules;
            Title=title;
            Level=level;
            Count=source==ItemSource.Shop ? 6 : 3;
        }
    }

    // 미궁 도전 한 번에 한 인스턴스만 존재한다. 실제 소유권은 SharedSlots에만 있다.
    public sealed class RunEconomy
    {
        readonly LabyrinthRunState run;
        readonly SkillController player;
        readonly Random rng;
        readonly Queue<int> levels=new();
        readonly List<RewardOffer> outstanding=new();
        bool busy;
        public RunEconomyData Data { get; }
        public int Level { get; private set; }=1;
        public long Experience { get; private set; }
        public long Required => Data.Required(Level);
        public int Waiting => levels.Count;
        public RewardOffer Choice { get; private set; }
        public RewardOffer Pending => outstanding.Count==0 ? null : outstanding[0];
        public event Action ProgressChanged;
        // 후속 대체 보상 정책의 연결 지점. 지금은 부족분만 기록한다.
        public event Action<RewardOffer,int> Shortage;

        internal RunEconomy(LabyrinthRunState run,SkillController player,RunEconomyData data)
        {
            this.run=run;
            this.player=player;
            Data=data;
            rng=new Random(run.Seed);
        }

        internal void Defeat(EnemyData enemy)
        {
            if (run.Ended || !enemy) return;
            run.Gold=(int)Math.Min(int.MaxValue,(long)run.Gold+Data.Scale(enemy.baseGold,run.Floor));
            Experience+=Data.Scale(enemy.baseExperience,run.Floor);
            while (Experience>=Required)
            {
                Experience-=Required;
                levels.Enqueue(++Level);
            }
            ProgressChanged?.Invoke();
        }

        internal void Reset()
        {
            levels.Clear();
            Choice=null;
            outstanding.Clear();
            Level=1;
            Experience=0;
            run.Gold=0;
            ProgressChanged?.Invoke();
        }

        internal void CheckChest(RoomRuntimeData room)
        {
            if (room.chestChecked || !room.Cleared || run.Ended) return;
            room.chestChecked=true;
            var rule=Data.Chest(room.Type);
            if (rule==null || (run.Final && room.Type==RoomType.Boss) || !rule.Appears(rng)) return;
            string title=room.Type switch
            {
                RoomType.Elite=>"정예 상자", RoomType.MiniBoss=>"중간보스 상자",
                RoomType.Boss=>"보스 상자", _=>"일반 상자"
            };
            room.Chest=new RewardOffer(ItemSource.Chest,rule,title);
        }

        internal RewardOffer NextLevel()
        {
            if (Choice!=null) return Choice;
            while (levels.Count>0)
            {
                var offer=new RewardOffer(ItemSource.LevelUp,null,"LEVEL UP",levels.Peek());
                Open(offer);
                if (offer.Items.Count>0) return Choice=offer;
                Debug.LogWarning($"미궁 레벨 {levels.Dequeue()}에 선택 가능한 공용 스킬이 없습니다.");
            }
            return null;
        }

        // 획득을 포기해도 레벨은 유지한다. 도감과 과제의 획득 수에는 반영하지 않는다.
        internal bool Decline(RewardOffer offer)
        {
            if (busy || run.Ended || offer==null || !offer.IsLevel || offer.Complete || offer!=Choice || levels.Count==0) return false;
            levels.Dequeue();
            Choice=null;
            offer.Complete=true;
            return true;
        }

        // 다음 스테이지로 넘어가면 이전 스테이지에서 받지 않은 상자 보상과 유물 예약을 함께 소멸시킨다.
        internal void LeaveStage()
        {
            foreach (var offer in outstanding) offer.Complete=true;
            outstanding.Clear();
        }

        internal RewardOffer Shop(RoomRuntimeData room)
        {
            room.Shop ??= new RewardOffer(ItemSource.Shop,Data.shop,"일반 상점");
            Open(room.Shop);
            return room.Shop;
        }

        internal void Open(RewardOffer offer)
        {
            if (run.Ended || offer==null || offer.Opened || offer.Merchant) return;
            offer.Opened=true;
            if (offer.Source==ItemSource.Chest) Campaign.Report(Goal.Chest);
            offer.Requested=offer.IsShop || offer.IsLevel ? offer.Count : offer.Rules.DrawCount(rng);
            offer.Items=Generate(offer);
            if (offer.Source==ItemSource.Chest && offer.Items.Count>0) outstanding.Add(offer);
            Report(offer);
        }

        void Report(RewardOffer offer)
        {
            if (offer.Missing<=0) return;
            Debug.Log($"[미궁] {offer.Title} 후보 부족 {offer.Missing}개 ({offer.Items.Count}/{offer.Requested})");
            Shortage?.Invoke(offer,offer.Missing);
        }

        bool Reserved(RelicData relic,RewardOffer except)
        {
            foreach (var other in outstanding)
            {
                if (other==except) continue;
                for (int i=0;i<other.Items.Count;i++)
                    if (!other.Sold(i) && other.Items[i].id==relic.id) return true;
            }
            return false;
        }

        public float SkillWeight(CommonSkillData skill) => Data.skills.Weight(skill,player.Slots)*run.Theme.Weight(skill.tags);
        public float RelicWeight(RelicData item) => run.Theme.Weight(item.tags);
        T Weighted<T>(List<T> list,Func<T,float> weight) where T : SharedItemData
        {
            double total=0;
            foreach (var item in list) total+=weight(item);
            if (total<=0) return null;
            double roll=rng.NextDouble()*total;
            foreach (var item in list)
            {
                roll-=weight(item);
                if (roll<0) return item;
            }
            return list[list.Count-1];
        }

        static RelicRarity Lower(RelicRarity grade) => grade switch
        {
            RelicRarity.Legendary=>RelicRarity.Epic, RelicRarity.Epic=>RelicRarity.Rare, _=>RelicRarity.Normal
        };

        // 등급을 먼저 결정하고 같은 등급 안에서만 지역 가중치를 사용한다.
        List<SharedItemData> Generate(RewardOffer offer)
        {
            var result=new List<SharedItemData>();
            var slots=player.Slots;
            if (offer.IsLevel || offer.IsShop)
            {
                var skills=Data.skills.Candidates(player.Stats.Class).GroupBy(x=>x.id).Select(g=>g.First()).ToList();
                while (result.Count<3 && skills.Count>0)
                {
                    var item=Weighted(skills,SkillWeight);
                    if (!item) break;
                    result.Add(item);
                    skills.Remove(item);
                }
            }
            if (offer.IsLevel) return result;
            var pool=Data.relics.Candidates(slots,offer.Source);
            pool.RemoveAll(x=>Reserved(x,offer));
            var prior=new HashSet<string>(offer.Items.OfType<RelicData>().Select(x=>x.id));
            int count=offer.IsShop ? 3 : offer.Requested;
            for (int i=0;i<count && pool.Count>0;i++)
            {
                var rolled=offer.Rules.Roll(rng);
                RelicData pick=null;
                // 직전 목록을 먼저 제외하고, 가능한 하위 등급도 없을 때만 제한을 푼다.
                for (int pass=0;pass<2 && !pick;pass++)
                {
                    for (var grade=rolled;;grade=Lower(grade))
                    {
                        var options=pool.FindAll(x=>x.rarity==grade && (pass==1 || !prior.Contains(x.id)));
                        pick=Weighted(options,RelicWeight);
                        if (pick || grade==RelicRarity.Normal) break;
                    }
                }
                if (!pick) continue;
                result.Add(pick);
                pool.Remove(pick);
            }
            return result;
        }

        internal bool Exchange(RoomRuntimeData room,List<SharedSlots.Entry> chosen)
        {
            if (busy || run.Ended || !room.SkillMerchant || room.MerchantUsed || chosen.Count==0 ||
                chosen.Distinct().Count()!=chosen.Count) return false;
            var skills=Data.skills.Candidates(player.Stats.Class);
            var next=new List<CommonSkillData>();
            foreach(var old in chosen)
            {
                if(old?.Skill==null || player.Slots[old.Slot]!=old) return false;
                var candidate=Weighted(skills,SkillWeight);
                if(!candidate || !player.CanAcquire(candidate,ItemSource.SkillMerchant)) return false;
                next.Add(candidate);
            }
            busy=true;
            try
            {
                if(!player.Slots.ExchangeSkills(player,chosen,next)) return false;
                room.MerchantUsed=true;
                return true;
            }
            finally {busy=false;}
        }

        public bool CanRefresh(RewardOffer offer) => !busy && !run.Ended && offer!=null && offer.Opened &&
            !offer.IsLevel && !offer.Claiming && !offer.Complete &&
            offer.Refreshes<Data.maxRefreshes && run.Gold>=offer.Rules.refreshCost &&
            (offer.IsShop || Data.relics.Candidates(player.Slots,offer.Source).Any(x=>
                !Reserved(x,offer) && !offer.Items.Any(item=>item.id==x.id)));

        internal bool Refresh(RewardOffer offer)
        {
            if (!CanRefresh(offer)) return false;
            var next=Generate(offer);
            if (next.Count==0 || (!offer.IsShop && next.Count<offer.Items.Count) ||
                (offer.sold.Count==0 && next.Count==offer.Items.Count && next.All(x=>offer.Items.Contains(x)))) return false;
            busy=true;
            try
            {
                offer.Items=next;
                offer.sold.Clear();
                offer.Refreshes++;
                if (offer.Source==ItemSource.Chest && !outstanding.Contains(offer)) outstanding.Add(offer);
                run.Gold-=offer.Rules.refreshCost;
                Report(offer);
                return true;
            }
            finally { busy=false; }
        }

        public bool Available(RewardOffer offer,int index)
        {
            if (busy || run.Ended || offer==null || offer.Complete || index<0 || index>=offer.Items.Count || offer.Sold(index)) return false;
            var item=offer.Items[index];
            return (!offer.IsLevel || Choice==offer) && player.CanAcquire(item,offer.Source) &&
                (item is not RelicData relic || !Reserved(relic,offer));
        }

        public bool CanReceive(RewardOffer offer,int index) => Available(offer,index) &&
            (!offer.IsShop || run.Gold>=Data.Price(offer.Items[index]));

        // 교체가 필요한 경우에도 실제 확정 버튼을 누른 시점에 다시 검사한다.
        // discard가 참이면 고른 아이템을 먼저 버린 뒤, 장착 칸을 우선하는 빈 슬롯에 배치한다.
        internal bool Receive(RewardOffer offer,int index,int replace=-1,bool discard=false)
        {
            if (!CanReceive(offer,index) || (offer.Source==ItemSource.Chest && !offer.Claiming)) return false;
            var item=offer.Items[index];
            int cost=offer.IsShop ? Data.Price(item) : 0;
            busy=true;
            try
            {
                if (discard)
                {
                    if (!player.Slots.CanReplace(replace,item,offer.Source) || !player.Unequip(replace) ||
                        player.Equip(item,offer.Source)<0) return false;
                }
                else if (replace<0 ? player.Equip(item,offer.Source)<0 : !player.TryReplace(replace,item,out _,offer.Source)) return false;
                offer.sold.Add(index);
                if (offer.IsLevel)
                {
                    levels.Dequeue();
                    Choice=null;
                    offer.Complete=true;
                }
                else if (!offer.IsShop && offer.Remaining==0)
                {
                    offer.Complete=true;
                    outstanding.Remove(offer);
                }
                if (cost>0) run.Gold-=cost;
                return true;
            }
            finally { busy=false; }
        }
    }
}
