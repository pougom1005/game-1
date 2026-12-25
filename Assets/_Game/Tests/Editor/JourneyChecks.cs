using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using DarkFantasy.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace DarkFantasy.Tests
{
    // TownChecks의 격리 저장 프로필에서만 호출한다.
    internal static class JourneyChecks
    {
        static void Check(bool value,string name)
        {
            if(!value) throw new InvalidOperationException("Journey failed: "+name);
            Debug.Log("JOURNEY OK "+name);
        }

        static void Send(string method,object arg)=>
            typeof(Campaign).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new[]{arg});

        public static void AtTown(TownController town)
        {
            var dir=Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir,"journey-preview.json"),
                "{\"jobId\":\"warrior\",\"mana\":418,\"characters\":[{\"id\":\"warrior\",\"level\":8,\"owned\":true}],\"passes\":[{\"id\":\"preview\",\"level\":4}]}");
            var old=new LocalProgressStore(dir,true).Load();
            Check(old.mana==418 && old.level==8 && old.passes.Single().quests.Length==7 && old.discoveries!=null,"legacy save defaults");
            var r=Campaign.Record;
            var data=Campaign.Rules;
            Check(Campaign.InTown && r.level==1 && !r.unlocked && Campaign.Job.id=="warrior","initial warrior");
            Check(!Campaign.Enter(LabyrinthKind.AwakeningLabyrinth) && !Campaign.Enter(LabyrinthKind.TrialLabyrinth,1),"locked entrances");
            var original=Campaign.ActivePass;
            var second=Object.Instantiate(original);
            second.id="extra-test";
            var previous=data.passes;
            data.passes=new[]{original,second};
            r.Track(original).quests[0]=7;
            Check(Campaign.SelectPass(second) && r.Track(second).quests[0]==0 && Campaign.SelectPass(original) &&
                r.Track(original).quests[0]==7,"switch and restore pass");
            r.Track(original).quests[0]=0;
            data.passes=previous;
            Object.Destroy(second);
            var stamp=new DateTime(2026,5,31,21,0,0,DateTimeKind.Utc);
            foreach(var s in new[]{Schedule.Daily,Schedule.Weekly,Schedule.Monthly})
                Check(Campaign.PeriodAt(stamp,s)=="20260601" && Campaign.PeriodAt(stamp.AddSeconds(-1),s)!="20260601","KST 06 "+s);
            var daily=Campaign.Guild(Schedule.Daily);
            Check(daily.counts[0]==1 && Campaign.ClaimGuild(Schedule.Daily,daily.period,0) &&
                !Campaign.ClaimGuild(Schedule.Daily,daily.period,0) && r.mana==1000,"login claim once");
            Array.Copy(data.guild[0].targets,daily.counts,5);
            Check(Campaign.ClaimGuild(Schedule.Daily,daily.period) && r.mana==3000 && r.awakening==15000 && r.diamonds==50,"daily bulk");
            var weekly=Campaign.Guild(Schedule.Weekly);
            weekly.period="20000101";
            Array.Copy(data.guild[1].targets,weekly.counts,5);
            Campaign.RefreshGuild();
            Campaign.RefreshGuild();
            Check(r.mana==18000 && r.awakening==90000 && r.diamonds==300 && weekly.counts[0]==1 && weekly.claimedMask==0,"weekly rollover once");
            Check(Campaign.Grant(CurrencyType.ManaStone,82000,"growth") && !Campaign.Grant(CurrencyType.ManaStone,82000,"growth") &&
                Campaign.Grant(CurrencyType.AwakeningStone,910000,"ranks"),"currency dedup");
            Check(!Campaign.Buy(0,0),"level gate");
            int[] remain={98000,93000,83000,65000,40000,0};
            for(int i=1;i<30;i++)
            {
                if(!Campaign.LevelUp(i) || Campaign.LevelUp(i)) throw new Exception("step "+i);
                if((i+1)%5==0) Check(r.mana==remain[(i+1)/5-1],"growth "+(i+1));
            }
            Check(!Campaign.LevelUp(30) && town.player.Base.attackPower==78 && town.player.Base.defense==39 && town.player.Base.maxHealth==390,"level 30");
            for(int i=0;i<6;i++) for(int j=0;j<5;j++)
                if(!Campaign.Buy(i,j) || Campaign.Buy(i,j)) throw new Exception("rank "+i+" "+j);
            var stats=town.player.Final;
            Check(r.awakening==0 && !Campaign.Buy(0,5) && Mathf.Abs(stats.maxHealth-468)<.01f &&
                Mathf.Abs(stats.defense-48.75f)<.01f && Mathf.Abs(stats.criticalChance-.15f)<.001f,"all six passives");
            var hit=new DamageInfo(town.player.gameObject,null,Faction.Player,Campaign.Weapon.tags,100,1,0,1,item:Campaign.Weapon);
            Check(Mathf.Abs(DamageCalculator.Preview(hit)-203.125f)<.05f,"basic + melee, outgoing multiplier "+DamageCalculator.Preview(hit));
            var mock=new MockPurchaseService();
            Check(mock.Request("diamond/50000") && !mock.Request("moon/50000") && mock.Request("moon/20000") &&
                r.diamonds==10300 && r.moonstones==2000,"mock currency products");
            foreach(var skin in Campaign.Job.skins)
            {
                if(skin.grade==SkinGrade.Pass) {Check(!Campaign.BuySkin(skin),"pass skin locked");continue;}
                Check(Campaign.BuySkin(skin) && !Campaign.BuySkin(skin) && Campaign.Dress(skin),"skin "+skin.grade);
            }
            Check(r.diamonds==8800 && r.moonstones==500 && town.player.Final.maxHealth==stats.maxHealth,"cosmetics only");
            var pass=Campaign.ActivePass;
            Check(pass && !pass.ValidTotals() && pass.levels.Length==50 && r.Track(pass).xp==0,"unallocated pass and no guild XP");
        }

        static void Floor(LabyrinthRunState run,int floor,int stage)
        {
            typeof(LabyrinthRunState).GetProperty("Floor").SetValue(run,floor);
            typeof(LabyrinthRunState).GetProperty("StageNumber").SetValue(run,stage);
        }

        public static IEnumerator InDungeon()
        {
            for(int i=0;i<6;i++) yield return null;
            var m=Object.FindAnyObjectByType<LabyrinthManager>();
            var run=m.Run;
            bool entered=false;
            for(int i=0;i<600 && !(entered=m.Hall && m.EnterTheme(m.Hall.Doors[0]));i++) yield return null;
            Check(entered,"theme door");
            while(Campaign.Loading || !m.Current) yield return null;
            for(int i=0;i<30;i++) yield return null;
            var r=Campaign.Record;
            Check(run.Economy.Level==1 && r.level==30,"separate run level");
            var pass=Campaign.ActivePass;
            var track=r.Track(pass);
            var goals=new[]{Goal.Normal,Goal.Elite,Goal.MiniBoss,Goal.Chest,Goal.Skill,Goal.Relic,Goal.Clear};
            for(int i=0;i<7;i++)
            {
                int before=track.level*1000+track.xp;
                for(int j=0;j<pass.targets[i];j++) Send("Report",i==2?(Goal)(2+j%3):goals[i]);
                Check(track.quests[i]==0 && track.level*1000+track.xp-before==pass.experience[i],"pass quest "+i);
            }
            Check(Campaign.Guild(Schedule.Daily).counts[3]==3 && Campaign.Guild(Schedule.Weekly).counts[3]==10,"all bosses");
            int diamonds=r.diamonds;
            var item=UnityEditor.AssetDatabase.LoadAssetAtPath<CommonSkillData>("Assets/_Game/ScriptableObjects/Skills/SpinningSlash.asset");
            for(int i=0;i<1101;i++) Send("Discover",item);
            Check(r.diamonds-diamonds==1000 && r.discoveries.Single(x=>x.key==Campaign.CatalogKey(item)).count==1101,"catalog cap and overflow count");
            Send("EarnXP",60000);
            Send("Report",Goal.Elite);
            Check(track.level==50 && track.xp==0 && track.quests[1]==0,"pass cap");
            // 1층 테스트 방에서 실제 스포너 사망 신호와 동일 신호 재전송을 비교한다.
            var room=run.Stage.Rooms.FirstOrDefault(x=>x.Type==RoomType.Combat) ?? run.Stage.Guardian;
            if(room==null) room=run.Stage.Rooms.First(x=>x!=run.Stage.Entrance);
            typeof(RoomRuntimeData).GetProperty("Type").SetValue(room,RoomType.Combat);
            typeof(LabyrinthManager).GetMethod("Enter",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(m,new object[]{room,(Vector2)m.GetComponentsInChildren<RoomController>().Single(c=>c.Room==room).spawnPoint.position});
            for(int i=0;i<8;i++) yield return null;
            var unit=m.Current.GetComponentInChildren<EnemyController>();
            var key=Campaign.CatalogKey(unit.Data);
            unit.Health.TakeDamage(new DamageInfo(null,unit.Health,Faction.Player,new TagSet(),1000000,1,0,1));
            typeof(RoomController).GetMethod("OnDefeated",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(m.Current,new object[]{unit.Data});
            Check(run.Payout.TotalKills==1 && r.discoveries.Single(x=>x.key==key).count==1,"encounter replay excluded");
            Check(m.player.Equip(item,ItemSource.LevelUp)>=0 && r.discoveries.Single(x=>x.key==Campaign.CatalogKey(item)).count==1102,"skill pickup");
            var relic=UnityEditor.AssetDatabase.LoadAssetAtPath<RelicData>("Assets/_Game/ScriptableObjects/Relics/LifeSeed.asset");
            Check(m.player.Equip(relic,ItemSource.Chest)>=0 && r.discoveries.Single(x=>x.key==Campaign.CatalogKey(relic)).count==1,"relic pickup");
            run.Payout.AddKill(run,Goal.Elite);
            int mana=r.mana;
            m.Retire();
            Send("Settle",run);
            Check(run.Ended && run.Payout.Retired && r.mana==mana+110 && Campaign.Reward==110,"retire once");
            Check(Campaign.Return(),"return");
            while(Campaign.Loading) yield return null;
            yield return null;
            var mock=new MockPurchaseService();
            Check(Campaign.Claim(pass,49,false) && !Campaign.Claim(pass,49,false) && !Campaign.Claim(pass,49,true) &&
                mock.Request("pass/"+pass.id) && !mock.Request("pass/"+pass.id) &&
                Campaign.Claim(pass,49,true) && !Campaign.Claim(pass,49,true),"premium retroactive claim");
            Check(Campaign.Enter(LabyrinthKind.TrialLabyrinth),"reenter");
            while(Campaign.Loading) yield return null;
            yield return null;
            m=Object.FindAnyObjectByType<LabyrinthManager>();
            run=m.Run;
            run.Payout.AddKill(run,Goal.MiniBoss);
            mana=r.mana;
            m.Hero.TakeDamage(new DamageInfo(null,m.Hero,Faction.Enemy,new TagSet(),100000,1,0,1));
            Check(run.Ended && !run.Cleared && !run.Payout.Retired && r.mana==mana+300 && !r.unlocked,"death rewards");
            Check(Campaign.Return(),"death return");
            while(Campaign.Loading) yield return null;
            yield return null;
            Check(Campaign.Enter(LabyrinthKind.TrialLabyrinth),"trial replay");
            while(Campaign.Loading) yield return null;
            yield return null;
            m=Object.FindAnyObjectByType<LabyrinthManager>();
            run=m.Run;
            for(int i=1;i<=5;i++)
            {
                Floor(run,i,5);
                run.Payout.ClearFloor(run);
                run.Payout.ClearFloor(run);
            }
            run.Payout.AddKill(run,Goal.FinalBoss);
            typeof(LabyrinthManager).GetMethod("Finish",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(m,new object[]{true});
            Check(Campaign.Reward==17856 && r.unlocked && r.trialTier==1 && run.Payout.Floors==5,"five floors without fixed payout");
            var history=r.History(LabyrinthKind.TrialLabyrinth,0);
            Check(history.attempts==3 && history.clears==1 && history.kills==4 && history.highestReward==17856,"history");
            Check(Campaign.Return(),"clear return");
            while(Campaign.Loading) yield return null;
            yield return null;
            Check(Campaign.Enter(LabyrinthKind.AwakeningLabyrinth),"awakening access");
            while(Campaign.Loading) yield return null;
            for(int i=0;i<6;i++) yield return null;
            m=Object.FindAnyObjectByType<LabyrinthManager>();
            run=m.Run;
            Floor(run,2,5);
            run.Payout.ClearFloor(run);
            run.Payout.AddKill(run,Goal.Boss);
            m.Retire();
            Check(Campaign.Reward==13250 && r.awakening==13250,"awakening x5");
            var sample=new LabyrinthRunState();
            typeof(LabyrinthRunState).GetProperty("Data").SetValue(sample,m.trial);
            typeof(LabyrinthRunState).GetProperty("Balance").SetValue(sample,run.Balance);
            Floor(sample,3,5);
            int[] expected={3507,5260,7014,10521,14028};
            for(int t=0;t<5;t++)
            {
                typeof(LabyrinthRunState).GetProperty("Tier").SetValue(sample,t);
                var reward=new ExpeditionRewards();
                reward.AddKill(sample,Goal.MiniBoss);
                reward.ClearFloor(sample);
                Check(reward.Amount==expected[t],"combined payout tier "+t);
            }
            var store=new LocalProgressStore(Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N")),true);
            store.Save(r);
            var loaded=store.Load();
            Check(loaded.level==30 && loaded.Rank("warrior","warrior_test_5")==5 && loaded.awakening==13250 &&
                loaded.Track(pass).premium && loaded.Track(pass).claimed.Count==2 && loaded.skins.Count==5 &&
                loaded.discoveries.Count>0 && loaded.periods.Count==3 && loaded.expeditions.Count==2 &&
                loaded.receipts.Contains("grant/growth"),"persistent round trip");
        }
    }
}
