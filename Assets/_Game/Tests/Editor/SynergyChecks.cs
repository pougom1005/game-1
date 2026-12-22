using System;
using Labyrinth.Synergy;
using UnityEngine;
using UnityEditor;

public static class SynergyChecks
{
    static void Check(bool value,string test)
    {
        if(!value) throw new InvalidOperationException(test);
    }

    [MenuItem("Labyrinth/Run synergy checks")]
    public static void Run()
    {
        var catalog=Resources.Load<SynergyCatalog>("Synergy/BagSynergies");
        Check(catalog && catalog.items.Length==17 && catalog.definitions.Length==5,"catalog");
        var slots=new int[12];
        Array.Fill(slots,-1);
        slots[0]=0;
        slots[1]=15;
        slots[2]=16;
        var result=SynergyResolver.Resolve(slots,catalog);
        Check(result.TagCounts[Tag.Fire]==3 && result.ActiveTier(Tag.Fire)==1,"skill + relic + wild");
        Check(result.Progress[Tag.Fire].Display=="3/4" && result.Progress[Tag.Fire].IsClose,"near next");
        Check(result.TagCounts[Tag.Guard]==1 && result.TagCounts[Tag.MultiHit]==2,"wild coverage");

        var test=ScriptableObject.CreateInstance<SynergyCatalog>();
        try
        {
            test.definitions=catalog.definitions;
            test.items=new[] {
                new ItemTags { tags=new[]{Tag.Fire,Tag.Fire} },
                new ItemTags { tags=new[]{Tag.Wild,Tag.Wild,Tag.Fire,Tag.Guard} }
            };
            Array.Fill(slots,-1);
            for(int count=0;count<=12;count++)
            {
                if(count>0) slots[count-1]=count==1 ? 1 : 0;
                int tier=Math.Min(3,count/2);
                var high=SynergyResolver.Resolve(slots,test,TierMode.HighestOnly);
                var sum=SynergyResolver.Resolve(slots,test,TierMode.Cumulative);
                var p=high.Progress[Tag.Fire];
                Check(p.Current==count && p.ActiveTier==tier,"slot deduplication");
                Check(p.NextTarget==(count>=6?(int?)null:(tier+1)*2),"next target");
                Check(high.Bonus(EffectKind.BonusDamage)==tier,"highest tier");
                Check(sum.Bonus(EffectKind.BonusDamage)==tier*(tier+1)/2,"cumulative tiers");
                Check(sum.TagCounts[Tag.Guard]==Math.Min(1,count),"overlapping wildcard");
            }
            Array.Fill(slots,-1);
            Check(SynergyResolver.Resolve(slots,test).ActiveTier(Tag.Fire)==0,"unequip");
        }
        finally { UnityEngine.Object.DestroyImmediate(test); }
        TideGarden.CheckBagSynergies(Check);
        Debug.Log("Synergy checks passed");
    }
}
