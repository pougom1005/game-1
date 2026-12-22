#if UNITY_EDITOR
using UnityEngine;
using Labyrinth.Synergy;

public partial class TideGarden
{
    public static void CheckBagSynergies(System.Action<bool,string> check)
    {
        var random=Random.state;
        var obj=new GameObject("Synergy fixture"){hideFlags=HideFlags.HideAndDontSave};
        obj.SetActive(false);
        try
        {
            var g=obj.AddComponent<TideGarden>();
            g.LoadRoster();
            g.tuning=Resources.Load<Labyrinth.Combat.CombatTuning>("Combat/PlayerCombat");
            g.actions=new Labyrinth.Combat.PlayerActions(g.tuning);
            g.StartPractice();
            g.reserve.Add(15);
            check(g.Synergies.TagCounts[Tag.Fire]==0,"exclude reserve");
            g.SelectSlot(12);
            g.SelectSlot(0);
            g.OpenBag(16);
            g.SelectSlot(1);
            check(g.Synergies.ActiveTier(Tag.Fire)==1 && !g.IsSkill(16),"equip wild");
            g.TickSkills(.01f);
            g.SelectSlot(1);
            g.StoreItem();
            check(g.Synergies.ActiveTier(Tag.Fire)==0,"store wild");
            g.OpenBag(1);
            g.SelectSlot(2);
            g.OpenBag(7);
            g.SelectSlot(3);
            check(g.shield==1 && g.Synergies.ActiveTier(Tag.Bleed)==1,"guard and bleed");
            g.shieldsUsed=1;
            g.Recount();
            check(g.shield==0,"no shield refill");
            var target=g.enemies[0];
            g.Damage(target,1,Vector2.right,0);
            int health=target.hp;
            g.TickBleeding(.51f);
            check(target.hp==health-1,"bleed tick");
        }
        finally
        {
            DestroyImmediate(obj);
            Random.state=random;
        }
    }
}
#endif
