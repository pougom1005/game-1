using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 레벨 선택, 상자, 상점 중 하나만 열고 가방 교체가 끝날 때까지 기존 정지 상태를 소유한다.
    public sealed class RewardController : IDisposable
    {
        readonly LabyrinthManager manager;
        readonly InventoryDebugPanel bag;
        readonly WeaponController weapon;
        TownView view;
        RunEconomy Economy => manager.Run.Economy;
        public RewardOffer Current { get; private set; }
        public bool Active => Current!=null;
        public int Selected { get; private set; }=-1;
        float scale;
        bool replacing, replaced;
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
            if (replacing)
            {
                if (bag.Comparing) return true;
                replacing=false;
                bag.Close();
                if (replaced) AfterReceive();
                else Draw();
                return true;
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame==true) Close();
            return true;
        }

        internal readonly System.Collections.Generic.List<SharedSlots.Entry> chosen=new();
        internal void VisitMerchant()
        {
            if(Active || !manager.Current.NearMerchant) return;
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
            if (Active && !replacing) view.ShowRewards(this,manager,notice);
        }

        public void Select(int index)
        {
            if (!Active || replacing || index<0 || index>=Current.Items.Count) return;
            Selected=index;
            Draw();
        }

        bool Process()
        {
            if (!Active || replacing || lastAction==Time.frameCount || manager.Run.Ended) return false;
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
            if (Current.Source==ItemSource.Chest)
            {
                Current.Claiming=true;
                Collect();
            }
            // 레벨업은 가방이 가득 차도 교환을 강제하지 않고 선택지를 남겨 둔다.
            else if (Current.IsLevel && manager.player.Slots.Free==0) Draw("빈 슬롯이 없습니다. 교환, 버리고 획득, 획득 포기 중에서 선택하세요.");
            else if (Receive(Selected)) AfterReceive();
        }

        // 레벨업 스킬을 기존 아이템 자리에 넣거나, 기존 아이템을 버린 뒤 획득한다.
        public void Trade(bool discard)
        {
            if (!Process() || !Current.IsLevel) return;
            if (!Economy.CanReceive(Current,Selected)) { Draw("획득할 스킬을 먼저 선택하세요."); return; }
            OpenTrade(Selected,discard);
        }

        public void Decline()
        {
            if (!Process() || !Economy.Decline(Current)) return;
            AfterReceive();
        }

        void Collect()
        {
            if (Current.Items.Count==0) Current.Complete=true;
            for (int i=0;i<Current.Items.Count;i++)
                if (!Current.Sold(i) && !Receive(i)) return;
            AfterReceive();
        }

        bool Receive(int index)
        {
            var offer=Current;
            if (!Economy.CanReceive(offer,index)) { Draw("보유 골드 또는 획득 조건을 확인하세요."); return false; }
            if (manager.player.Slots.Free>0) return Economy.Receive(offer,index);
            OpenTrade(index,false);
            return false;
        }

        void OpenTrade(int index,bool discard)
        {
            var offer=Current;
            if (!bag.BeginReplacement(offer.Items[index],offer.Source,discard)) { Draw("가방을 열 수 없습니다."); return; }
            view.Hide();
            replacing=true;
            replaced=false;
            bag.ConfirmTrade=slot=>
            {
                if (Current!=offer || replaced || !replacing) return false;
                replaced=Economy.Receive(offer,index,slot,discard);
                return replaced;
            };
        }

        void AfterReceive()
        {
            Selected=-1;
            if (Current.Complete)
            {
                manager.Current.RetireChest();
                if (Current.IsLevel && Economy.Waiting>0)
                {
                    var next=Economy.NextLevel();
                    if (next!=null) { Current=next; Draw(); return; }
                }
                Release();
                return;
            }
            if (Current.Claiming) Collect();
            else Draw();
        }

        public void Close()
        {
            if (!Active || replacing || Current.IsLevel) return;
            Release();
        }

        void Release()
        {
            if (!Active) return;
            if (replacing) bag.Close();
            replacing=false;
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
