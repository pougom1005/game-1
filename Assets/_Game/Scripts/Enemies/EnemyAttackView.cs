using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 공격의 예고 범위, 몸과 무기의 동작, 휘두른 궤적을 그린다.
    // 시간은 모두 EnemyAI의 상태와 진행률을 읽으므로 판정 시점과 어긋나지 않는다. 충돌체와 실제 위치는 바꾸지 않는다.
    [DefaultExecutionOrder(40), RequireComponent(typeof(EnemyAI), typeof(EnemyController))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EnemyAttackView : MonoBehaviour
    {
        // push 공격 방향으로 내민 거리, hop 떠오른 높이, squash 눌린 정도, tilt 몸 기울기, angle 조준 기준 무기 각도, reach 무기까지의 거리
        readonly struct Pose
        {
            public readonly float push,hop,squash,tilt,angle,reach;
            public Pose(float push,float hop,float squash,float tilt,float angle,float reach)
            { this.push=push;this.hop=hop;this.squash=squash;this.tilt=tilt;this.angle=angle;this.reach=reach; }
            public static Pose Mix(Pose a,Pose b,float t)=>new(Mathf.Lerp(a.push,b.push,t),Mathf.Lerp(a.hop,b.hop,t),
                Mathf.Lerp(a.squash,b.squash,t),Mathf.Lerp(a.tilt,b.tilt,t),Mathf.Lerp(a.angle,b.angle,t),Mathf.Lerp(a.reach,b.reach,t));
        }

        // 몸짓별 준비 자세와 타격 자세
        static (Pose ready,Pose hit) Poses(AttackMotion motion)=>motion switch
        {
            AttackMotion.Slash =>(new(-.12f,0,.06f,-10,110,.3f),   new(.3f,0,0,14,-70,.45f)),
            AttackMotion.Chop  =>(new(-.1f,.14f,-.12f,-18,150,.25f),new(.28f,0,.16f,20,-15,.45f)),
            AttackMotion.Slam  =>(new(0,.34f,-.18f,-8,120,.3f),    new(.12f,0,.3f,6,0,.45f)),
            AttackMotion.Thrust=>(new(-.28f,0,.08f,-6,0,0),        new(.45f,0,-.06f,10,0,.6f)),
            AttackMotion.Claw  =>(new(-.16f,.05f,.1f,-14,80,.3f),  new(.4f,0,-.05f,16,-50,.4f)),
            AttackMotion.Leap  =>(new(-.05f,0,.34f,0,0,0),         new(.6f,0,-.16f,0,0,0)),
            AttackMotion.Reap  =>(new(-.08f,.1f,-.06f,-12,165,.35f),new(.18f,.1f,0,12,-140,.5f)),
            AttackMotion.Shoot =>(new(-.06f,0,.04f,-4,0,.3f),      new(-.16f,0,.06f,-10,0,.22f)),
            _                  =>(new(0,0,.12f,-16,120,.4f),       new(0,.06f,-.06f,12,-300,.5f)),
        };

        const int Unit=16;
        const float SwingSeconds=.18f;
        EnemyAI ai;
        EnemyController owner;
        SpriteRenderer body,weapon,shot,area,fill,swing;
        Vector3 rest;
        bool posed;
        float swingAt=-10;
        EnemyStrike shown;
        public bool Telegraphing => area && area.enabled;
        public bool Posed => posed;

        void Awake()
        {
            ai=GetComponent<EnemyAI>();
            owner=GetComponent<EnemyController>();
            body=GetComponentInChildren<SpriteRenderer>();
            rest=body.transform.localPosition;
        }

        SpriteRenderer Part(string title,int order)
        {
            var part=new GameObject(title).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.sharedMaterial=body.sharedMaterial;
            part.sortingLayerID=body.sortingLayerID;
            part.sortingOrder=order;
            part.enabled=false;
            return part;
        }

        void OnDisable() => Clear();

        void Clear()
        {
            foreach (var part in new[]{weapon,shot,area,fill,swing}) if (part) part.enabled=false;
            shown=null;
            if (!posed) return;
            posed=false;
            body.transform.localPosition=rest;
            body.transform.localRotation=Quaternion.identity;
            body.transform.localScale=Vector3.one;
            if (owner.Data) body.sprite=owner.Data.sprite;
        }

        void LateUpdate()
        {
            var strike=ai.Strike;
            if (strike==null || ai.State==EnemyState.Dead)
            {
                if (posed || shown!=null) Clear();
                return;
            }
            if (!area)
            {
                area=Part("Attack area",-1);
                fill=Part("Attack progress",-1);
                swing=Part("Attack swing",5);
                shot=Part("Attack shot",5);
                weapon=Part("Attack weapon",5);
            }
            if (shown!=strike)
            {
                shown=strike;
                area.sprite=fill.sprite=Shapes.Area(strike);
                swing.sprite=Shapes.Swing(strike);
                weapon.sprite=owner.Data.weapon;
                shot.sprite=owner.Data.projectile;
                swingAt=-10;
            }
            Telegraph(strike);
            Move(strike);
            Swing(strike);
        }

        // 옅은 전체 범위 위로 채워지는 영역이 가장자리에 닿으면 공격이 시작된다. 타격 순간까지 표시한다.
        void Telegraph(EnemyStrike strike)
        {
            bool show=ai.State==EnemyState.Windup || (ai.State==EnemyState.Attack && !ai.Struck);
            area.enabled=fill.enabled=show;
            if (!show) return;
            float t=ai.State==EnemyState.Windup?ai.Progress:1;
            var rank=owner.Data.rank;
            var color=rank switch { EnemyRank.Boss=>new Color(1,.15f,.08f,.62f), EnemyRank.Elite=>new Color(1,.34f,.1f,.55f), _=>new Color(1,.62f,.2f,.42f) };
            area.color=color;
            // 타격 직전에는 밝게 바뀐다.
            fill.color=Color.Lerp(color,new Color(1,.95f,.75f,color.a+.2f),Mathf.InverseLerp(.8f,1,t));
            bool ground=strike.shape==StrikeShape.Ground;
            foreach (var part in new[]{area,fill})
            {
                part.transform.position=ai.Origin;
                part.transform.right=ground?Vector2.right:ai.Aim;
            }
            fill.transform.localScale=strike.shape==StrikeShape.Line?new Vector3(t,1,1):new Vector3(t,t,1);
        }

        void Move(EnemyStrike strike)
        {
            posed=true;
            var data=owner.Data;
            var (ready,hit)=Poses(strike.motion);
            float t=ai.Progress;
            // 빠르게 들어 올려 잠시 멈추고, 타격 시점에 끝까지 휘두른 다음 천천히 돌아온다.
            float land=Mathf.Max(.05f,strike.hitPoint);
            float blow=Mathf.Clamp01(t/land);
            var pose=ai.State switch
            {
                EnemyState.Windup=>Pose.Mix(default,ready,1-Mathf.Pow(1-Mathf.Clamp01(t/.7f),2)),
                EnemyState.Attack=>Pose.Mix(ready,hit,blow*blow),
                _=>Pose.Mix(hit,default,Mathf.SmoothStep(0,1,t))
            };
            float strength=data.rank switch { EnemyRank.Boss=>1.6f, EnemyRank.Elite=>1.35f, _=>1 };
            float side=ai.Aim.x<0?-1:1;
            // 도약은 타격 직전까지 포물선을 그린다.
            float leap=strike.motion==AttackMotion.Leap && ai.State==EnemyState.Attack?Mathf.Sin(Mathf.PI*blow)*.45f:0;
            // 충돌체는 그대로 두고 그림만 픽셀 단위로 움직인다.
            Vector2 shift=ai.Aim*(pose.push*strength)+Vector2.up*(pose.hop*strength+leap);
            if (ai.State==EnemyState.Windup && t>.7f) shift.x+=Mathf.Sin(Time.time*70)*.03f*strength;
            body.transform.localPosition=rest+new Vector3(Snap(shift.x),Snap(shift.y));
            body.transform.localRotation=Quaternion.Euler(0,0,-pose.tilt*side*Mathf.Min(1.2f,strength));
            float squash=Mathf.Clamp(pose.squash*strength,-.4f,.45f);
            body.transform.localScale=new Vector3(1+squash*.7f,1-squash,1);

            var sprite=ai.State==EnemyState.Windup && t>.2f?data.windupPose:
                ai.State==EnemyState.Attack || ai.State==EnemyState.Recovery && t<.45f?data.strikePose:null;
            body.sprite=sprite?sprite:data.sprite;

            // 무기는 준비 자세에서 꺼내고 후딜레이가 끝나 갈 때 거둔다.
            weapon.enabled=weapon.sprite && !(ai.State==EnemyState.Windup && t<.12f) && !(ai.State==EnemyState.Recovery && t>.75f);
            if (weapon.enabled)
            {
                float aim=Mathf.Atan2(ai.Aim.y,ai.Aim.x)*Mathf.Rad2Deg;
                // 15도 단위로 끊어 프레임 애니메이션처럼 보이게 한다.
                float angle=(aim+Mathf.Round(pose.angle/15)*15*side)*Mathf.Deg2Rad;
                var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float size=data.rank==EnemyRank.Normal?1:data.rank==EnemyRank.Elite?1.1f:1.2f;
                float half=weapon.sprite.bounds.extents.x*size;
                // 무기 끝이 판정 범위보다 멀리 나가 보이지 않도록 손잡이 쪽으로 당긴다.
                float limit=strike.range+.15f-half-Mathf.Max(0,Vector2.Dot(shift,direction));
                weapon.transform.localPosition=body.transform.localPosition+(Vector3)(direction*Mathf.Min(pose.reach+half,limit));
                weapon.transform.right=direction;
                weapon.transform.localScale=Vector3.one*size;
                weapon.flipY=side<0;

            }

            // 화살은 발사 순간부터 타격 시점까지 경로를 날아가 판정과 함께 도착한다.
            shot.enabled=shot.sprite && strike.motion==AttackMotion.Shoot && ai.State==EnemyState.Attack && !ai.Struck;
            if (shot.enabled)
            {
                float far=EnemyAttack.Reach(transform.position,ai.Aim,strike.range);
                shot.transform.localPosition=ai.Aim*Mathf.Lerp(.4f,far,blow);
                shot.transform.right=ai.Aim;
            }
        }

        void Swing(EnemyStrike strike)
        {
            if (ai.Struck && swingAt<0) swingAt=Time.time;
            float t=(Time.time-swingAt)/SwingSeconds;
            swing.enabled=ai.Struck && t<1;
            if (!swing.enabled) return;
            swing.transform.position=ai.Origin;
            bool ground=strike.shape==StrikeShape.Ground;
            swing.transform.right=ground?Vector2.right:ai.Aim;
            swing.transform.localScale=strike.shape==StrikeShape.Line?new Vector3(1,1-t*.6f,1):Vector3.one*Mathf.Lerp(.8f,1.02f,t);
            var color=owner.Data.swing;
            color.a=1-t*t;
            swing.color=color;
        }

        static float Snap(float value)=>Mathf.Round(value*Unit)/Unit;

        // 예고와 궤적 그림을 판정 범위와 같은 크기의 16픽셀 격자로 만든다. 모양이 같은 공격은 그림을 공유한다.
        static class Shapes
        {
            static readonly Dictionary<(StrikeShape,int,int,bool),Sprite> cache=new();

            public static Sprite Area(EnemyStrike strike)=>Get(strike,false);
            public static Sprite Swing(EnemyStrike strike)=>Get(strike,true);

            static Sprite Get(EnemyStrike strike,bool trail)
            {
                int range=Mathf.Max(4,Mathf.RoundToInt(strike.range*Unit));
                bool line=strike.shape==StrikeShape.Line;
                int size=line?Mathf.Max(4,Mathf.RoundToInt(strike.size*Unit)):strike.shape==StrikeShape.Arc?Mathf.RoundToInt(Mathf.Min(360,strike.size)):360;
                var key=(strike.shape,range,size,trail);
                if (cache.TryGetValue(key,out var sprite) && sprite) return sprite;
                int w=line?range:range*2,h=line?size:range*2;
                var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                var pixels=new Color32[w*h];
                for (int y=0;y<h;y++) for (int x=0;x<w;x++)
                    pixels[y*w+x]=new Color32(255,255,255,(byte)(255*(trail?Trail(strike.shape,x,y,w,h,size):Fill(strike.shape,x,y,w,h,size))));
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                sprite=Sprite.Create(texture,new Rect(0,0,w,h),line?new Vector2(0,.5f):Vector2.one*.5f,Unit,0,SpriteMeshType.FullRect);
                sprite.hideFlags=HideFlags.HideAndDontSave;
                cache[key]=sprite;
                return sprite;
            }

            static bool Inside(StrikeShape shape,int x,int y,int w,int h,int size)
            {
                if (x<0 || y<0 || x>=w || y>=h) return false;
                if (shape is StrikeShape.Line or StrikeShape.Ground) return true;
                float dx=x+.5f-w*.5f,dy=y+.5f-h*.5f;
                return dx*dx+dy*dy<=w*w*.25f && (size>=360 || Mathf.Abs(Mathf.Atan2(dy,dx))*Mathf.Rad2Deg<=size*.5f);
            }

            static float Fill(StrikeShape shape,int x,int y,int w,int h,int size)
            {
                if (!Inside(shape,x,y,w,h,size)) return 0;
                bool edge=!Inside(shape,x-1,y,w,h,size) || !Inside(shape,x+1,y,w,h,size) || !Inside(shape,x,y-1,w,h,size) || !Inside(shape,x,y+1,w,h,size);
                return edge?1:(x+y)%4==0?.5f:.34f;
            }

            static float Trail(StrikeShape shape,int x,int y,int w,int h,int size)
            {
                float dx=x+.5f-w*.5f,dy=y+.5f-h*.5f;
                switch (shape)
                {
                    case StrikeShape.Line:
                        // 끝으로 갈수록 두꺼워지는 찌르기 궤적
                        float u=(x+.5f)/w,half=h*.5f*.42f*Mathf.Sin(Mathf.PI*Mathf.Min(1,u*.9f+.05f));
                        return Mathf.Abs(dy)<=half?(Mathf.Abs(dy)<half*.45f?1:.6f):0;
                    case StrikeShape.Ground:
                        // 바닥에서 퍼지는 충격 자국
                        float box=Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy))/(w*.5f);
                        return box>.84f?1:(x*7+y*5)%9==0 && box>.35f?.8f:0;
                    default:
                        // 바깥은 두껍고 양 끝은 뾰족한 초승달. 원형 공격은 고리 모양이 된다.
                        float radius=Mathf.Sqrt(dx*dx+dy*dy)/(w*.5f),angle=Mathf.Abs(Mathf.Atan2(dy,dx))*Mathf.Rad2Deg/(size*.5f);
                        if (radius>1 || angle>1) return 0;
                        float thick=.36f*(size>=360?.8f:Mathf.Sqrt(1-angle*angle));
                        return radius<1-thick?0:radius>1-thick*.45f?1:.55f;
                }
            }
        }
    }
}
