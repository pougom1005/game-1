using Labyrinth.Synergy;
using UnityEngine;

public partial class TideGarden
{
    void Fire(Vector2 origin, Vector2 dir, bool hostile)
    {
        shots.Add(new Shot { pos = origin, hostile = hostile,
            velocity = dir * (hostile ? 139 + wave * 9 : Has(6) ? 780 : 600),
            power = 2 + (claimed[2]?1:0) + Synergies.Bonus(EffectKind.BonusDamage) + (Has(0) ? 1 : 0) + (Has(6) ? 1 : 0) });
    }

    void Burst(Vector2 origin, int count, bool hostile)
    {
        for (int i = 0; i < count; i++) Fire(origin, Rotate(aim, i * 360f / count), hostile);
    }

    void TickBleeding(float dt)
    {
        int amount=Synergies.Bonus(EffectKind.BleedDamage);
        for(int i=enemies.Count-1;i>=0;i--)
        {
            var enemy=enemies[i];
            if(enemy.bleedTicks<=0) continue;
            if(amount==0) { enemy.bleedTicks=0; continue; }
            enemy.bleedTimer-=dt;
            if(enemy.bleedTimer>0) continue;
            enemy.bleedTimer+=.5f;
            enemy.bleedTicks--;
            enemy.hp-=amount;
            AddSpark(enemy.pos,amount);
            if(enemy.hp<=0) enemies.RemoveAt(i);
        }
    }

    void AdvanceCombat(float dt)
    {
        TickBleeding(dt);
        foreach (var e in enemies)
        {
            e.flash -= dt;
            Vector2 delta = player - e.pos;
            float distance = delta.magnitude;
            Vector2 dir = distance < .001f ? Vector2.right : delta.normalized;
            float speed = e.kind switch {
                Breed.Goblin => 78 + wave*9,
                Breed.Guardian => 47,
                Breed.Orc => 43,
                _ => Mathf.Clamp(distance-215,-55,65)
            };
            bool visible=ClearPath(e.pos,player);
            Vector2 velocity=Pursue(e.pos,e.Radius)*speed;
            if(e.kind==Breed.Kobold)
                velocity=visible ? dir*speed : Pursue(e.pos,e.Radius)*82;
            if(e.kind==Breed.Orc)
            {
                if(e.charge>0)
                {
                    velocity=e.chargeDir*410;
                    e.charge-=dt;
                }
                else if(!visible) e.timer=Mathf.Max(e.timer,.72f);
                else if(e.timer<=.65f)
                {
                    velocity=Vector2.zero;
                    if(e.timer<=0) { e.charge=.48f; e.timer=3.4f; }
                }
                else e.chargeDir=dir;
            }
            foreach (var other in enemies)
            {
                if (other == e) continue;
                Vector2 away = e.pos - other.pos;
                velocity += away.normalized * (Mathf.Max(0, other.Radius + e.Radius + 4 - away.magnitude) * 6);
            }
            if(e.impulse.sqrMagnitude>1)
            {
                velocity=velocity*.25f+e.impulse;
                e.impulse*=Mathf.Exp(-9*dt);
            }
            e.pos=Slide(e.pos,e.pos+velocity*dt,e.Radius);
            // Allow a dash to pass through, but keep ordinary contact readable.
            Vector2 separation=e.pos-player;
            float minimum=e.Radius+PlayerRadius;
            if(actions.State!=Labyrinth.Combat.ActionState.Dash &&
                separation.sqrMagnitude<=minimum*minimum && ClearPath(e.pos,player))
            {
                Vector2 outward=separation.sqrMagnitude>.001f ? separation.normalized : -dir;
                Hurt(-outward);
                e.pos=Slide(e.pos,player+outward*minimum,e.Radius);
            }
            e.timer -= dt;
            if ((e.kind==Breed.Kobold || e.kind==Breed.Guardian) && e.timer<=0)
            {
                Fire(e.pos, dir, true);
                if (e.kind == Breed.Guardian) Burst(e.pos, 14, true);
                e.timer = e.kind == Breed.Guardian ? 1.25f : 2.1f;
            }
        }
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i];
            Vector2 previous=s.pos;
            s.pos += s.velocity * dt;
            if(!Inside(s.pos) || !ClearPath(previous,s.pos)) { shots.RemoveAt(i); continue; }
            bool remove = false;
            if (s.hostile)
            {
                if (Crosses(previous,s.pos,player,16)) { Hurt(s.velocity); remove = true; }
            }
            else for (int j = enemies.Count - 1; j >= 0; j--)
            {
                var e = enemies[j];
                if (!Crosses(previous,s.pos,e.pos,e.Radius+5)) continue;
                if (s.fireball)
                {
                    foreach (var victim in enemies)
                    {
                        if (Vector2.Distance(victim.pos,e.pos)>90 || !ClearPath(e.pos,victim.pos)) continue;
                        Damage(victim,s.power,victim.pos-s.pos,155);
                    }
                    enemies.RemoveAll(v => v.hp<=0);
                    remove = true;
                    break;
                }
                Damage(e,s.power,s.velocity,68);
                if (e.hp <= 0) enemies.RemoveAt(j);
                remove = true;
                break;
            }
            if (remove) shots.RemoveAt(i);
        }
        if (hp <= 0) phase = Phase.Lost;
        else if (enemies.Count == 0)
        {
            if(training) phase=Phase.Won;
            else Reward();
        }
    }
}
