using Labyrinth.Synergy;
using Labyrinth.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class TideGarden
{
    CombatTuning tuning;
    PlayerActions actions;
    bool training;
    float DashDelay => tuning.dashCooldown*(Has(5) ? .65f : 1f);
    Vector2 ViewOffset => cameraOffset+impactOffset;

    void ResetFighter(float grace=0)
    {
        actions.Reset(grace);
        impactOffset=Vector2.zero;
        shake=0;
        trailCount=0;
        sparkCount=0;
    }

    void StartPractice()
    {
        training=true;
        viewingMap=false;
        Begin();
        System.Array.Fill(bag,-1);
        reserve.Clear();
        Recount();
        NextWave();
        enemies.Clear();
        enemies.Add(new Monster{kind=Breed.Goblin,pos=Center+new Vector2(82,0),hp=18});
        enemies.Add(new Monster{kind=Breed.Orc,pos=Center+new Vector2(-175,-30),hp=36,timer=3});
        enemies.Add(new Monster{kind=Breed.Kobold,pos=Center+new Vector2(145,110),hp=16,timer=2});
    }

    Vector2 TargetDirection(bool manual,Vector2 move)
    {
        if(manual)
        {
            Vector2 pointer=Pointer+ViewOffset-player;
            return pointer.sqrMagnitude>1 ? pointer.normalized : aim;
        }
        float best=float.MaxValue;
        Vector2 result=move.sqrMagnitude>0 ? move : aim;
        foreach(var enemy in enemies)
        {
            Vector2 delta=enemy.pos-player;
            if(delta.sqrMagnitude>=best || !ClearPath(player,enemy.pos)) continue;
            best=delta.sqrMagnitude;
            if(best>0) result=delta.normalized;
        }
        return result;
    }

    float AttackRate => Selected.attackRate*(signature.Active && Selected.technique==Technique.BattleFervor
        ? 1+Selected.bonus : 1);

    void ActivateSignature(Vector2 direction)
    {
        if(phase!=Phase.Fight || !signature.Activate(Selected)) return;
        if(Selected.technique==Technique.Volley)
            for(int i=-3;i<=3;i++) Fire(player,Rotate(direction,i*7),false);
        lastCast=Selected.skillName;
        castFlash=.7f;
    }

    void PlayFrame(Keyboard k,Mouse m,float dt)
    {
        bool fighting=phase==Phase.Fight;
        bool manual=m!=null && (m.leftButton.isPressed || m.rightButton.isPressed);
        bool attack=fighting && (manual || (k!=null && (k.jKey.isPressed || k.kKey.isPressed)));
        bool dash=k!=null && k.spaceKey.wasPressedThisFrame;
        Vector2 move=WalkInput(k);
        Vector2 facing=fighting ? TargetDirection(manual,move) :
            move==Vector2.zero ? heading : move;
        if(k!=null && k.qKey.wasPressedThisFrame) ActivateSignature(facing);
        SimulateFrame(dt,move,facing,attack,dash,k);
    }

    void SimulateFrame(float dt,Vector2 move,Vector2 facing,bool attack,bool dash,Keyboard k)
    {
        bool fighting=phase==Phase.Fight;
        bool ranged=Selected.weapon==Weapon.Bow;
        float speed=SpeedFactor*(Has(2)?252:210);
        if(signature.Active && Selected.technique==Technique.WindStep) speed*=1+Selected.bonus;
        float delay=tuning.fireInterval*(Has(3) ? .75f : 1);
        if(!actions.Step(dt,move,facing,attack && !ranged,attack && ranged,dash,speed,DashDelay,delay,AttackRate)) return;
        signature.Advance(dt);
        TickFeedback(dt);
        aim=actions.Facing;
        if(actions.State==ActionState.Dash || actions.DashEnded)
        {
            heading=aim;
            AddTrail(player);
        }
        else if(move!=Vector2.zero) heading=move;

        if(fighting && actions.DashStarted && Has(8)) Burst(player,12,false);
        player=Slide(player,player+actions.Displacement,PlayerRadius);
        FollowCamera();
        if(!fighting)
        {
            castFlash-=dt;
            CheckLoot(k);
            CheckExit(actions.Displacement);
            return;
        }
        if(actions.DashEnded) Burst(player,Synergies.Bonus(EffectKind.DashShots),false);
        if(actions.HitFrame) StrikeEnemies();
        if(actions.Fired)
        {
            int extra=Synergies.Bonus(EffectKind.ExtraHits);
            for(int i=0;i<=extra;i++) Fire(player,Rotate(aim,(i-extra*.5f)*6),false);
        }
        TickSkills(dt);
        AdvanceCombat(dt);
    }

    void StrikeEnemies()
    {
        Strike strike=Selected.GetStrike(tuning,actions.Combo);
        bool landed=false;
        for(int i=enemies.Count-1;i>=0;i--)
        {
            var enemy=enemies[i];
            Vector2 delta=enemy.pos-player;
            if(!strike.Contains(delta,enemy.Radius,aim) || !ClearPath(player,enemy.pos)) continue;
            Damage(enemy,strike.damage+Synergies.Bonus(EffectKind.BonusDamage)+(claimed[2]?1:0),delta,strike.knockback);
            if(enemy.hp<=0) enemies.RemoveAt(i);
            landed=true;
        }
        if(landed)
        {
            // A melee combo gets a short fan of follow-up projectiles on contact.
            int extra=Synergies.Bonus(EffectKind.ExtraHits);
            for(int i=0;i<extra;i++) Fire(player,Rotate(aim,(i-(extra-1)*.5f)*7),false);
            actions.StopOnHit(strike.hitStop/AttackRate);
            shake=Mathf.Max(shake,actions.Combo==3 ? 6 : 3);
        }
    }

    void Damage(Monster enemy,int amount,Vector2 direction,float force)
    {
        enemy.hp-=amount;
        if(Synergies.Bonus(EffectKind.BleedDamage)>0)
        {
            if(enemy.bleedTicks==0) enemy.bleedTimer=.5f;
            enemy.bleedTicks=3;
        }
        enemy.flash=.105f;
        enemy.impulse=direction.normalized*force*(enemy.kind==Breed.Guardian ? .15f : 1);
        AddSpark(enemy.pos,amount);
    }

    void Hurt(Vector2 away)
    {
        if(!actions.TryHurt(away,Has(4) ? .5f : 0)) return;
        if(shield>0) { shield--; shieldsUsed++; }
        else hp--;
        shake=5;
    }

    static bool Crosses(Vector2 start,Vector2 end,Vector2 target,float radius)
    {
        Vector2 path=end-start;
        float t=Mathf.Clamp01(Vector2.Dot(target-start,path)/Mathf.Max(.0001f,path.sqrMagnitude));
        return (target-start-path*t).sqrMagnitude<=radius*radius;
    }
}
