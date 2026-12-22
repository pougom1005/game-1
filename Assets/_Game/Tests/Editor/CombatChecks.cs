using System;
using Labyrinth.Combat;
using UnityEditor;
using UnityEngine;

public static class CombatChecks
{
    static void Require(bool ok,string label)
    {
        if(!ok) throw new InvalidOperationException(label);
    }

    [MenuItem("Labyrinth/Run combat checks")]
    public static void Run()
    {
        var t=Resources.Load<CombatTuning>("Combat/PlayerCombat");
        Require(t!=null,"PlayerCombat asset");
        var p=new PlayerActions(t);
        void Step(bool slash=false,bool ranged=false,bool dash=false) =>
            p.Step(.01f,Vector2.right,Vector2.right,slash,ranged,dash,210,t.dashCooldown,t.fireInterval);

        for(int stage=1;stage<=3;stage++)
        {
            int hits=0;
            Step(slash:true);
            Require(p.Combo==stage,"combo order");
            for(int frame=0;frame<100;frame++)
            {
                if(p.HitFrame) hits++;
                if(p.State!=ActionState.Slash) break;
                Step();
            }
            Require(hits==1,"single contact per swing");
        }
        for(int i=0;i<80;i++) Step();
        Step(slash:true);
        Require(p.Combo==1,"combo timeout");
        Step(dash:true);
        Require(p.DashStarted && p.Combo==0 && !p.HitFrame,"dash cancels windup");
        float distance=p.Displacement.x;
        while(p.State==ActionState.Dash)
        {
            Require(!p.TryHurt(Vector2.left,0),"dash immunity");
            Step();
            distance+=p.Displacement.x;
        }
        Require(Mathf.Abs(distance-t.dashDistance)<.1f,"dash distance");
        Step(dash:true);
        Require(!p.DashStarted,"cooldown");
        for(int i=0;i<10;i++) Step();
        Require(p.TryHurt(Vector2.left,0) && !p.TryHurt(Vector2.left,0),"damage immunity");
        p.Reset();
        Step(ranged:true);
        Require(p.Fired,"ranged");
        for(int i=0;i<8;i++) Step();
        Step(slash:true);
        for(int i=0;i<10;i++) Step();
        Require(p.State==ActionState.Slash,"queued attack");
        p.StopOnHit(.04f);
        float before=p.Elapsed;
        Step();
        Require(before==p.Elapsed,"hit stop");
        Require(t.first.Contains(Vector2.right*50,12,Vector2.right) &&
            !t.first.Contains(Vector2.left*50,12,Vector2.right) &&
            !t.first.Contains(Vector2.right*200,12,Vector2.right),"attack arc");
        TideGarden.CheckCombatIntegration(t,Require);
        Debug.Log("Combat checks passed");
    }
}
