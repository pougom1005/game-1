using Labyrinth.Combat;
using UnityEngine;

public partial class TideGarden
{
    struct Mark { public Vector2 pos; public float life; public int amount; }
    readonly Mark[] sparks=new Mark[36], trail=new Mark[12];
    int sparkCount,trailCount;
    float shake;
    Vector2 impactOffset;

    void AddTrail(Vector2 pos)
    {
        if(trailCount==trail.Length) return;
        trail[trailCount++]=new Mark{pos=pos,life=.115f};
    }

    void AddSpark(Vector2 pos,int amount)
    {
        if(sparkCount==sparks.Length) return;
        sparks[sparkCount++]=new Mark{pos=pos,life=.32f,amount=amount};
    }

    static void Fade(Mark[] marks,ref int count,float dt)
    {
        for(int i=count-1;i>=0;i--)
        {
            marks[i].life-=dt;
            if(marks[i].life<=0) marks[i]=marks[--count];
        }
    }

    void TickFeedback(float dt)
    {
        Fade(trail,ref trailCount,dt);
        Fade(sparks,ref sparkCount,dt);
        shake=Mathf.MoveTowards(shake,0,dt*43);
        impactOffset=new Vector2(Mathf.Sin(Time.time*132),Mathf.Cos(Time.time*173))*shake;
    }

    void DrawFeedback()
    {
        for(int i=0;i<sparkCount;i++)
        {
            Mark p=sparks[i];
            float age=.32f-p.life;
            Color c=p.amount>=8?gold:paper;
            if(age<.15f)
                for(int j=0;j<6;j++)
                {
                    Vector2 q=p.pos+Rotate(Vector2.right,60*j+17)*(age*160+5);
                    Jewel(q.x,q.y,c,age<.09f?3:1);
                }
            c.a=Mathf.Clamp01(p.life*8);
            Label(p.pos.x-26,p.pos.y-38-age*90,52,p.amount.ToString(),16,c);
        }
    }

    void DrawAfterimages()
    {
        if(signature.Active)
        {
            Color tint=Selected.technique==Technique.BattleFervor ? colors[3] : colors[0];
            Glow(player,72,tint,.52f);
            for(int i=0;i<8;i++)
            {
                float age=Mathf.Repeat(Time.time*1.6f+i*.125f,1);
                Vector2 p=player+new Vector2(Mathf.Sin(i*17+age)*23,22-age*52);
                Jewel(p.x,p.y,tint,age<.7f?2:1);
            }
        }
        for(int i=0;i<trailCount;i++)
        {
            GUI.color=new Color(.48f,1,1,trail[i].life*3);
            Icon(HeroIcon,trail[i].pos,43);
        }
        GUI.color=Color.white;
    }

    void DrawWeapon()
    {
        if(actions.State==ActionState.Dash || actions.State==ActionState.Hurt) return;
        if(actions.State==ActionState.Slash)
        {
            Strike s=Selected.GetStrike(tuning,actions.Combo);
            float time=actions.Elapsed;
            int sign=actions.Combo==2 ? -1 : 1;
            float fraction=Mathf.Clamp01((time-s.windup)/.12f);
            float angle=sign*s.arc*(fraction-.5f);
            Color glow=signature.Active ? colors[3] : actions.Combo==3 ? gold : colors[0];
            if(time>=s.windup)
            {
                glow.a=Mathf.Clamp01(1.3f-fraction*1.3f);
                for(int i=0;i<=36;i++)
                {
                    Vector2 ray=Rotate(aim,sign*s.arc*(i/36f-.5f));
                    Vector2 p=player+ray*s.reach;
                    Box(p.x-3,p.y-3,7,7,glow);
                    p-=ray*7;
                    Box(p.x-2,p.y-2,5,5,new Color(1,1,1,glow.a*.75f));
                }
            }
            Vector2 blade=Rotate(aim,angle);
            for(int i=15;i<s.reach;i+=4)
            {
                Vector2 p=player+blade*i;
                Box(p.x-3,p.y-3,7,7,i<27?gold:paper);
            }
        }
        else if(actions.State==ActionState.Shoot)
        {
            float recoil=Mathf.Clamp01(1-actions.Elapsed*13);
            Vector2 grip=player+aim*(20-recoil*5);
            for(int j=-5;j<=5;j++)
            {
                var p=grip+Rotate(aim,j*14)*14;
                Box(p.x-2,p.y-2,4,4,gold);
            }
            Glow(grip+aim*16,35,gold,recoil);
        }
        else Icon(4,player+aim*27,12);
    }
}
