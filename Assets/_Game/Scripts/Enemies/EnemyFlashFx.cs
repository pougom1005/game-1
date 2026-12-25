using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 공격을 준비하며 모이는 빛, 때리기 직전의 번쩍임, 타격 섬광, 투사체의 꼬리, 쓰러질 때의 폭발.
    // 시간은 EnemyAI의 상태를 읽기만 하고 판정에는 관여하지 않는다. 위험 범위는 그대로 빨간 예고가 알려 준다.
    [DefaultExecutionOrder(47),RequireComponent(typeof(EnemyAI),typeof(EnemyController),typeof(EnemyAttackView))]
    public sealed class EnemyFlashFx : MonoBehaviour
    {
        // 조준이 고정된 뒤 이 지점에서 한 번 번쩍여 피할 때를 알린다.
        const float Cue=.72f,HitSeconds=.22f,TrailStep=.018f;
        EnemyController owner;
        EnemyAI ai;
        EnemyAttackView view;
        SpriteRenderer body,flare,halo;
        bool cued;
        float cueAt=-10,hitAt=-10,gather,ember,trail;

        void Awake()
        {
            owner=GetComponent<EnemyController>();
            ai=GetComponent<EnemyAI>();
            view=GetComponent<EnemyAttackView>();
            body=GetComponentInChildren<SpriteRenderer>();
            flare=Part("Body flare",body.sortingOrder);
            halo=Part("Body halo",body.sortingOrder-1);
            halo.sprite=EnemySparks.Soft;
            ai.Landed+=Land;
            owner.Killed+=Die;
        }

        void OnDestroy()
        {
            ai.Landed-=Land;
            owner.Killed-=Die;
        }

        void OnDisable() => flare.enabled=halo.enabled=false;

        SpriteRenderer Part(string title,int order)
        {
            var part=new GameObject(title).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.sharedMaterial=EnemySparks.Glow;
            part.sortingLayerID=body.sortingLayerID;
            part.sortingOrder=order;
            part.enabled=false;
            return part;
        }

        float Bulk => owner.Size*owner.Data.Body;

        void Land(EnemyStrike strike)
        {
            hitAt=Time.time;
            var color=owner.Data.swing;
            if (strike.Harmless)
            {
                EnemySparks.Burst(body,view.Lift,body.transform.position,Bulk*1.6f,color,14);
                return;
            }
            // 갈래가 많은 공격은 갈래마다의 입자를 줄인다.
            int count=Mathf.Max(5,(owner.Data.rank==EnemyRank.Normal?14:24)/strike.Spread);
            for (int i=0;i<strike.Spread;i++)
            {
                var center=strike.Center(ai.Origin,i);
                var way=strike.Heading(ai.Aim,i);
                float speed=3+strike.range*1.4f;
                switch (strike.shape)
                {
                    case StrikeShape.Line:
                        float far=EnemyAttack.Reach(center,way,strike.range);
                        EnemySparks.Burst(body,view.Lift,center+way*far,Mathf.Clamp(strike.size,.7f,1.6f),color,count);
                        // 땅을 가르는 공격은 길을 따라서도 튄다.
                        for (float at=1;at<far-.5f;at+=1.2f) EnemySparks.Spray(body,view.Lift,center+way*at,Vector2.up,150,3,3.5f,color);
                        break;
                    case StrikeShape.Arc:
                        EnemySparks.Burst(body,view.Lift,center+way*(strike.range*.62f),Mathf.Clamp(strike.range*.5f,.6f,1.6f),color,count/2);
                        EnemySparks.Spray(body,view.Lift,center+way*(strike.range*.5f),way,strike.size*.8f,count,speed,color);
                        break;
                    default:
                        EnemySparks.Burst(body,view.Lift,center,Mathf.Clamp(strike.range*.8f,.7f,2.6f),color,count);
                        break;
                }
            }
        }

        void Die(EnemyController unit)
        {
            flare.enabled=halo.enabled=false;
            // 방이 꺼지며 함께 정리되는 몬스터는 터지지 않는다.
            if (!isActiveAndEnabled) return;
            bool boss=owner.Data.rank==EnemyRank.Boss;
            var color=owner.Data.Element!=ElementTag.NonElemental?ElementColors.Of(owner.Data.Element):owner.Data.swing;
            EnemySparks.Burst(body,view.Lift,body.transform.position,Mathf.Min(3,Bulk*1.3f),color,boss?60:20);
            if (boss) EnemySparks.Flash(body,view.Lift,body.transform.position,Bulk*4,color,.45f);
        }

        void LateUpdate()
        {
            var data=owner.Data;
            if (!data || ai.State==EnemyState.Dead || owner.Summoning || !body.enabled)
            {
                flare.enabled=halo.enabled=false;
                cued=false;
                return;
            }
            var strike=ai.Strike;
            var color=data.swing;
            bool winding=strike!=null && ai.State==EnemyState.Windup;
            float t=winding?ai.Progress:0;
            if (!winding || t<Cue) cued=false;
            else if (!cued)
            {
                cued=true;
                cueAt=Time.time;
                if (!strike.Harmless) EnemySparks.Glint(body,view.Lift,view.Tip,Mathf.Clamp(Bulk*1.5f,.9f,2.4f),color,.24f);
            }

            float cue=winding?Mathf.Clamp01(1-(Time.time-cueAt)/.16f):0,hit=Mathf.Clamp01(1-(Time.time-hitAt)/HitSeconds);
            // 몸: 준비할수록 달아오르고, 신호와 타격 순간에 하얗게 번쩍인다.
            // 큰 몸은 같은 밝기라도 화면을 덮으므로 약하게 빛나 예고와 플레이어를 가리지 않는다.
            float wide=body.sprite?Mathf.Max(body.sprite.bounds.size.x,body.sprite.bounds.size.y)*owner.VisualScale:1,soft=Mathf.Clamp(1.6f/wide,.3f,1);
            float heat=Mathf.Max(t*t*.25f,Mathf.Max(cue*.6f,hit*.4f))*Mathf.Lerp(.35f,1,soft);
            flare.enabled=heat>.01f;
            if (flare.enabled)
            {
                flare.sprite=body.sprite;
                flare.flipX=body.flipX;
                flare.transform.localPosition=body.transform.localPosition+Vector3.back*.04f;
                flare.transform.localRotation=body.transform.localRotation;
                flare.transform.localScale=body.transform.localScale;
                var hot=Color.Lerp(color,Color.white,Mathf.Max(cue,hit)*.6f);
                hot.a=heat;
                flare.color=hot;
            }

            // 등 뒤의 빛무리: 속성 몬스터와 정예는 평소에도 은은하게 빛난다.
            bool elemental=data.Element!=ElementTag.NonElemental,charged=elemental || data.aura.a>0 || ai.Raged;
            float calm=charged?.2f+.06f*Mathf.Sin(Time.time*3):0;
            float shine=Mathf.Max(calm,Mathf.Max(t*.5f,Mathf.Max(cue*.9f,hit*.8f)))*soft;
            halo.enabled=shine>.01f;
            if (halo.enabled)
            {
                var light=strike==null && !elemental && data.aura.a>0?data.aura:strike==null && elemental?ElementColors.Of(data.Element):color;
                light.a=shine;
                halo.color=light;
                halo.transform.localPosition=body.transform.localPosition;
                halo.transform.localScale=Vector3.one*(wide*Mathf.Lerp(1.3f,2,soft)*(1+hit*.3f-t*.15f));
            }

            float step=Time.deltaTime;
            if (winding && t<.8f) Gather(step,t,color);
            if (charged) Smoulder(step,elemental?ElementColors.Of(data.Element):data.aura.a>0?data.aura:color);
            Trail(step,color);
        }

        // 사방의 빛이 몸으로 빨려 든다.
        void Gather(float step,float t,Color color)
        {
            gather+=step*Mathf.Lerp(14,34,t);
            for (;gather>=1;gather--)
            {
                var way=EnemyStrike.Turned(Vector2.up,Random.value*360);
                float far=Bulk*Random.Range(.8f,1.3f);
                EnemySparks.Pull(body,view.Lift,(Vector2)body.transform.position+way*far,-way*(far/.26f),color,.26f);
            }
        }

        // 몸에서 피어오르는 빛 알갱이
        void Smoulder(float step,Color color)
        {
            ember+=step*(owner.Data.rank==EnemyRank.Normal?4:9);
            for (;ember>=1;ember--)
            {
                color.a=.7f;
                var at=(Vector2)body.transform.position+Random.insideUnitCircle*(Bulk*.45f);
                EnemySparks.Flash(body,0,at,Random.Range(.12f,.26f),color,.4f);
            }
        }

        void Trail(float step,Color color)
        {
            trail+=step;
            if (trail<TrailStep) return;
            trail=0;
            foreach (var shot in view.Shots)
            {
                Vector2 at=shot.transform.position,way=shot.transform.right;
                var light=color;
                light.a=.5f;
                EnemySparks.Flash(body,view.Lift,at,.75f*shot.transform.localScale.x,light,.2f);
                EnemySparks.Spray(body,view.Lift,at,-way,70,2,2.5f,color,.06f);
            }
        }
    }
}
