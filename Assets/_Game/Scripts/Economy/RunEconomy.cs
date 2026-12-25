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
        public bool IsImp => Source==ItemSource.ImpMerchant;
        // 골드로 사는 목록. 임프 상인은 스페셜 유물만 팔고 리롤이 없다.
        public bool IsShop => Source==ItemSource.Shop || IsImp;
        public bool IsLevel => Source==ItemSource.LevelUp;
        // 장착과 보관 칸이 모두 찼을 때 가방의 획득 대기 영역에서 끌어 놓기로 처리하는 보상
        public bool OnBag => IsLevel || Source==ItemSource.Chest;
        public bool Opened { get; internal set; }

        public bool Complete { get; internal set; }
        public int Refreshes { get; internal set; }
        public int Requested { get; internal set; }
        public int Missing => Requested-Items.Count;
        public IReadOnlyList<SharedItemData> Items { get; internal set; }=Array.Empty<SharedItemData>();
        internal readonly HashSet<int> sold=new();
        // 버린 보상. sold에도 함께 들어 있어 다시 받을 수 없고, 화면에서만 수령과 구분한다.
        internal readonly HashSet<int> waived=new();
        public bool Sold(int i) => sold.Contains(i);
        public bool Waived(int i) => waived.Contains(i);
        public int Remaining => Items.Count-sold.Count;

        internal RewardOffer(ItemSource source,OfferRules rules,string title,int level=0,int count=0)
        {
            Source=source;
            Rules=rules;
            Title=title;
            Level=level;
            Count=count>0 ? count : source==ItemSource.Shop ? 6 : 3;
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

        internal RunEconomy(LabyrinthRunState run,SkillController player,RunEconomyData data,int seed)
        {
            this.run=run;
            this.player=player;
            Data=data;
            rng=new Random(seed);
        }

        internal void Restore(int level,long experience,int gold)
        {
            Level=Math.Max(1,level);
            Experience=Math.Max(0,experience);
            run.Gold=gold;
            ProgressChanged?.Invoke();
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

        // 상자 추첨과 섞이지 않게 방의 시드로 따로 정한다. 팔 유물이 하나도 없으면 나타나지 않는다.
        internal void CheckImp(RoomRuntimeData room,int seed)
        {
            if (room.Type!=RoomType.Elite || !room.Cleared || room.Imp!=null || run.Ended || !Data.ImpAppears(seed) || Specials().Count==0) return;
            room.Imp=new RewardOffer(ItemSource.ImpMerchant,null,"임프 상인",0,Data.impStock);
        }

        List<RelicData> Specials() => Data.relics.Candidates(player.Slots,ItemSource.ImpMerchant).FindAll(x=>x.rarity==RelicRarity.Special);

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

        // 상자의 유물 하나를 버린다. 받은 것과 똑같이 처리 완료로 남아 다시 얻거나 새 목록으로 바꿀 수 없다.
        internal bool Discard(RewardOffer offer,int index)
        {
            if (busy || run.Ended || offer==null || offer.Source!=ItemSource.Chest || !offer.Opened || offer.Complete ||
                index<0 || index>=offer.Items.Count || offer.Sold(index)) return false;
            offer.waived.Add(index);
            Settle(offer,index);
            return true;
        }

        void Settle(RewardOffer offer,int index)
        {
            offer.sold.Add(index);
            if (offer.IsShop || offer.Remaining>0) return;
            offer.Complete=true;
            outstanding.Remove(offer);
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
            // 있는 스페셜 유물만 파는 것이 정상이므로 부족분으로 알리지 않는다.
            if (offer.IsImp) offer.Requested=offer.Items.Count;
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

        public float SkillWeight(CommonSkillData skill) => Data.skills.Weight(skill,player.Slots);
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

        // 등급을 먼저 결정하고 같은 등급 안에서는 모두 같은 확률로 뽑는다.
        List<SharedItemData> Generate(RewardOffer offer)
        {
            var result=new List<SharedItemData>();
            var slots=player.Slots;
            if (offer.IsImp)
            {
                var stock=Specials();
                while (result.Count<offer.Count && Weighted(stock,_=>1) is { } special)
                {
                    result.Add(special);
                    stock.Remove(special);
                }
                return result;
            }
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
            // 상자는 처리하지 않은 자리만 새로 뽑고, 이미 받거나 버린 유물은 그 뒤에 잃었더라도 다시 넣지 않는다.
            int settled=offer.IsShop ? 0 : offer.sold.Count;
            if (settled>0) pool.RemoveAll(x=>offer.sold.Any(i=>offer.Items[i].id==x.id));
            var prior=new HashSet<string>(offer.Items.OfType<RelicData>().Select(x=>x.id));
            int count=offer.IsShop ? 3 : offer.Requested-settled;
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
                        pick=Weighted(options,_=>1);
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
            !offer.IsLevel && !offer.IsImp && !offer.Complete &&
            offer.Refreshes<Data.maxRefreshes && run.Gold>=offer.Rules.refreshCost &&
            (offer.IsShop || Data.relics.Candidates(player.Slots,offer.Source).Any(x=>
                !Reserved(x,offer) && !offer.Items.Any(item=>item.id==x.id)));

        internal bool Refresh(RewardOffer offer)
        {
            if (!CanRefresh(offer)) return false;
            var next=Generate(offer);
            if (next.Count==0 || (!offer.IsShop && next.Count<offer.Remaining) ||
                (offer.sold.Count==0 && next.Count==offer.Items.Count && next.All(x=>offer.Items.Contains(x)))) return false;
            busy=true;
            try
            {
                if (offer.IsShop) offer.sold.Clear();
                else if (offer.sold.Count>0)
                {
                    // 처리한 유물은 같은 번호에 그대로 두고 나머지 자리만 바꾼다.
                    var fresh=new Queue<SharedItemData>(next);
                    next=offer.Items.Select((old,i)=>offer.Sold(i) ? old : fresh.Dequeue()).ToList();
                    next.AddRange(fresh);
                }
                offer.Items=next;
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

        // 교체가 필요한 경우에도 실제로 확정한 시점에 다시 검사한다.
        internal bool Receive(RewardOffer offer,int index,int replace=-1)
        {
            if (!CanReceive(offer,index)) return false;
            var item=offer.Items[index];
            int cost=offer.IsShop ? Data.Price(item) : 0;
            busy=true;
            try
            {
                // 고른 칸이 비어 있으면 그 자리에 넣고, 차 있으면 기존 아이템과 바꾼다.
                if (replace<0 ? player.Equip(item,offer.Source)<0 : player.Slots[replace]==null ?
                    player.AcquireAt(replace,item,offer.Source)<0 : !player.TryReplace(replace,item,out _,offer.Source)) return false;
                if (offer.IsLevel)
                {
                    offer.sold.Add(index);
                    levels.Dequeue();
                    Choice=null;
                    offer.Complete=true;
                }
                else Settle(offer,index);
                if (cost>0) run.Gold-=cost;
                return true;
            }
            finally { busy=false; }
        }
    }
}
