using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 레벨 선택, 상자, 상점 중 하나만 열고 처리가 끝날 때까지 기존 정지 상태를 소유한다.
    // 빈 장착 칸이 있으면 장착하고, 없으면 빈 보관 칸에 넣는다. 둘 다 찼을 때만 가방을 열고, 남은 상자 유물을 모두 대기 목록에 올린다.
    public sealed class RewardController : IDisposable
    {
        readonly LabyrinthManager manager;
        readonly InventoryDebugPanel bag;
        readonly WeaponController weapon;
        TownView view;
        internal RunEconomy Economy => manager.Run.Economy;
        public RewardOffer Current { get; private set; }
        public bool Active => Current!=null;
        public int Selected { get; private set; }=-1;
        // 가방의 획득 대기 목록이 열려 있는지
        internal bool Waiting { get; private set; }
        // 대기 목록에서 고른 보상의 번호. 없으면 -1이다. 레벨업은 획득하려고 고른 스킬로 고정한다.
        internal int Pending { get; private set; }=-1;
        internal string Notice { get; private set; }="";
        float scale;
        // collecting은 전부 수령을 진행하는 동안만 켠다.
        bool replacing, replaced, collecting;
        int lastAction=-1;
        internal RewardController(LabyrinthManager owner,InventoryDebugPanel inventory)
        {
            manager=owner;
            bag=inventory;
            weapon=owner.player.GetComponent<WeaponController>();
        }

        internal bool Tick()
        {
            if (!Active && bag.Hidden && Economy.Waiting>0) Show(Economy.NextLevel());
            if (!Active) return false;
            if (Waiting)
            {
                // 가방이 강제로 닫혀도 보상은 목록에 그대로 남는다.
                if (bag.Rewards!=this) Back();
                return true;
            }
            if (replacing)
            {
                if (bag.Comparing) return true;
                replacing=false;
                bag.Close();
                if (replaced) AfterReceive();
                else Draw();
                return true;
            }
            if (lastAction!=Time.frameCount && Keyboard.current?.escapeKey.wasPressedThisFrame==true) Close();
            return true;
        }

        internal readonly System.Collections.Generic.List<SharedSlots.Entry> chosen=new();
        internal void VisitMerchant()
        {
            if(Active || !manager.Current || !manager.Current.NearMerchant) return;
            chosen.Clear();
            Show(new RewardOffer(ItemSource.SkillMerchant,null,"스킬 교환 상인"));
        }
        internal void Toggle(SharedSlots.Entry entry)
        {
            if(Current?.Merchant!=true || entry?.Skill==null) return;
            if(!chosen.Remove(entry)) chosen.Add(entry);
            Draw();
        }

        internal void Show(RewardOffer offer)
        {
            if (offer==null || offer.Complete || Active || !bag.Hidden || manager.Run.Ended) return;
            Economy.Open(offer);
            weapon.hitStop.Stop();
            scale=Time.timeScale;
            Time.timeScale=0;
            Current=offer;
            bag.RewardOpen=true;
            Selected=-1;
            view ??=new TownView(manager.transform,true);
            Draw();
        }

        void Draw(string notice="")
        {
            if (!Active || replacing) return;
            Notice=notice;
            if (Waiting) bag.Refresh();
            else view.ShowRewards(this,manager,notice);
        }

        public void Select(int index)
        {
            if (!Active || replacing || Waiting || index<0 || index>=Current.Items.Count) return;
            Selected=index;
            Draw();
        }

        bool Process()
        {
            if (!Active || replacing || Waiting || lastAction==Time.frameCount || manager.Run.Ended) return false;
            lastAction=Time.frameCount;
            return true;
        }

        public void Refresh()
        {
            if (!Process() || Current.IsLevel) return;
            if (!Economy.Refresh(Current)) { Draw("새 목록을 만들 수 없습니다. 골드는 유지됩니다."); return; }
            Selected=-1;
            Draw();
        }

        public void Confirm()
        {
            if (!Process()) return;
            if(Current.Merchant)
            {
                if(Economy.Exchange(manager.Current.Room,chosen)) Release();
                else Draw("교환 가능한 스킬을 확인하세요.");
                return;
            }
            if (Current.Source==ItemSource.Chest) Collect();
            else if (Receive(Selected)) AfterReceive();
        }

        // 상자에서 유물 하나만 받는다. 나머지는 상자에 남고 창도 닫히지 않는다.
        public void Claim(int index)
        {
            if (!Process() || Current.Source!=ItemSource.Chest || index<0 || index>=Current.Items.Count || Current.Sold(index)) return;
            Selected=index;
            if (Receive(index)) AfterReceive();
        }

        // 빈 칸이 있어도 플레이어가 원하면 가방을 열어 기존 아이템과 바꾼다.
        public void Exchange()
        {
            if (!Process() || !Current.IsLevel) return;
            if (!Economy.CanReceive(Current,Selected)) { Draw("획득할 스킬을 먼저 선택하세요."); return; }
            OpenPending(Selected);
        }

        public void Decline()
        {
            if (!Process() || !Economy.Decline(Current)) return;
            AfterReceive();
        }

        // 처리하지 않은 유물만 순서대로 받고, 유물마다 빈 장착 칸과 보관 칸을 새로 확인한다.
        // 빈 칸이 없으면 대기 목록에서 멈추고, 그 유물을 처리하면 이어서 부른다.
        void Collect()
        {
            var offer=Current;
            if (offer.Items.Count==0) offer.Complete=true;
            collecting=true;
            for (int i=0;i<offer.Items.Count;i++)
            {
                if (offer.Sold(i) || !Economy.CanReceive(offer,i)) continue;
                int slot=manager.player.Slots.FirstEmpty();
                if (slot>=0) { Economy.Receive(offer,i,slot); continue; }
                if (!Waiting) { OpenPending(i); return; }
                Pending=i;
                Draw();
                return;
            }
            collecting=false;
            if (offer.Complete) { AfterReceive(); return; }
            if (Waiting) Pending=-1;
            Draw("이미 보유했거나 받을 수 없는 유물이 남아 있습니다.");
        }

        bool Receive(int index)
        {
            var offer=Current;
            if (!Economy.CanReceive(offer,index)) { Draw("보유 골드 또는 획득 조건을 확인하세요."); return false; }
            int slot=manager.player.Slots.FirstEmpty();
            if (slot>=0) return Economy.Receive(offer,index,slot);
            if (offer.OnBag) OpenPending(index);
            else OpenTrade(index);
            return false;
        }

        void OpenPending(int index)
        {
            view.Hide();
            Notice="";
            Pending=index;
            Waiting=true;
            bag.BeginRewards(this);
            if (bag.Rewards==this) return;
            Waiting=collecting=false;
            Pending=-1;
            Draw("가방을 열 수 없습니다.");
        }

        void ClosePending()
        {
            Waiting=false;
            Pending=-1;
            bag.EndRewards();
            lastAction=Time.frameCount;
        }

        // 대기 목록에 올릴 보상인지. 레벨업은 고른 스킬 하나, 상자는 처리한 유물까지 모두 보여 준다.
        internal bool Listed(int index) => Waiting && index>=0 && index<Current.Items.Count && (!Current.IsLevel || index==Pending);

        internal void Pick(int index)
        {
            if (!Listed(index) || Current.IsLevel || Current.Sold(index) || Pending==index) return;
            Pending=index;
            Draw();
        }

        // 대기 목록의 수령 버튼. 그사이 빈 칸이 생겼으면 바로 넣고, 없으면 바꿀 칸을 고르게 한다.
        internal void ClaimWaiting(int index)
        {
            if (!Holding(Current,index)) return;
            int slot=manager.player.Slots.FirstEmpty();
            if (slot>=0) { Take(Current,index,slot,null); return; }
            Pick(index);
            Draw(Economy.CanReceive(Current,index) ? "빈 칸이 없습니다. 바꿀 아이템을 클릭하거나 그 위로 끌어 놓으세요." : "획득할 수 없는 보상입니다.");
        }

        internal void ClaimAllWaiting()
        {
            if (Waiting && Active && !Current.IsLevel && !manager.Run.Ended) Collect();
        }

        // 끌어 온 보상을 칸에 놓는다. expected는 확인 창을 띄울 때 그 칸에 있던 아이템이며 빈 칸이면 null이다.
        // 그사이 보상이나 칸이 달라졌으면 아무것도 바꾸지 않는다.
        internal bool Take(RewardOffer offer,int index,int slot,SharedSlots.Entry expected)
        {
            if (!Holding(offer,index) || slot<0 || slot>=manager.player.Slots.Capacity ||
                manager.player.Slots[slot]!=expected) return false;
            if (!Economy.Receive(offer,index,slot)) { Draw("획득할 수 없는 보상입니다."); return false; }
            AfterReceive();
            return true;
        }

        // 대기 중인 보상만 버린다. 상자의 다른 유물은 이어서 처리한다.
        internal bool GiveUp(RewardOffer offer,int index)
        {
            if (!Holding(offer,index) || (offer.IsLevel ? !Economy.Decline(offer) : !Economy.Discard(offer,index))) return false;
            AfterReceive();
            return true;
        }

        bool Holding(RewardOffer offer,int index) => Active && Current==offer && Listed(index) && !offer.Sold(index) && !manager.Run.Ended;

        // 아무것도 바꾸지 않고 보상 목록으로 돌아간다.
        internal void Back()
        {
            if (!Waiting) return;
            collecting=false;
            ClosePending();
            Draw();
        }

        void OpenTrade(int index)
        {
            var offer=Current;
            if (!bag.BeginReplacement(offer.Items[index],offer.Source)) { Draw("가방을 열 수 없습니다."); return; }
            view.Hide();
            replacing=true;
            replaced=false;
            bag.ConfirmTrade=slot=>
            {
                if (Current!=offer || replaced || !replacing) return false;
                replaced=Economy.Receive(offer,index,slot);
                return replaced;
            };
        }

        void AfterReceive()
        {
            if (Current.Source!=ItemSource.Chest) Selected=-1;
            if (Current.Complete)
            {
                collecting=false;
                Selected=-1;
                if (Waiting) ClosePending();
                if (manager.Current) manager.Current.RetireChest();
                if (Current.IsLevel && Economy.Waiting>0)
                {
                    var next=Economy.NextLevel();
                    if (next!=null) { Current=next; Draw(); return; }
                }
                Release();
                return;
            }
            // 상자에 유물이 남았으면 창이나 대기 목록을 그대로 두고 이어서 고르게 한다.
            if (collecting) { Collect(); return; }
            if (Waiting) Pending=-1;
            Draw();
        }

        public void Close()
        {
            if (!Active || replacing || Waiting || Current.IsLevel) return;
            Release();
        }

        void Release()
        {
            if (!Active) return;
            if (replacing) bag.Close();
            replacing=Waiting=collecting=false;
            Pending=-1;
            bag.EndRewards();
            bag.RewardOpen=false;
            if (weapon) weapon.SuppressUiClick();
            Current=null;
            view.Hide();
            if (Time.timeScale==0 && !Campaign.Loading) Time.timeScale=scale;
        }

        public void Dispose()
        {
            Release();
            view?.ReleaseRewards();
            view=null;
        }
    }
}
