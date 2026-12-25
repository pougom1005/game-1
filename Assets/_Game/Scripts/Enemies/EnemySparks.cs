using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 몬스터 효과가 함께 쓰는 빛 재질과 입자. 몬스터가 사라진 뒤에도 튄 불티는 끝까지 날아간다.
    // 판정에는 관여하지 않는다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemySparks
    {
        enum Kind { Streak, Glow, Star, Haze }
        static readonly Dictionary<(Kind,int),ParticleSystem> systems=new();
        static Material glow,slash;
        static Sprite soft,star,quad;

        public static Material Glow => glow?glow:glow=Load("EnemyGlow");
        public static Material Slash => slash?slash:slash=Load("EnemySlash");
        // 가장자리가 원판처럼 끊겨 보이지 않게 바깥으로 갈수록 완만하게 사라진다.
        public static Sprite Soft => soft?soft:soft=Draw(64,(x,y)=>{ float r=Mathf.Clamp01(1-Mathf.Sqrt(x*x+y*y));return r*r*(.35f+.65f*r); });
        // 네 갈래로 뻗는 섬광
        public static Sprite Star => star?star:star=Draw(32,(x,y)=>
        {
            float a=Mathf.Abs(x),b=Mathf.Abs(y),ray=Mathf.Max(Mathf.Clamp01(1-a)*Mathf.Clamp01(1-b/(.16f*(1-a)+.01f)),Mathf.Clamp01(1-b)*Mathf.Clamp01(1-a/(.16f*(1-b)+.01f)));
            return Mathf.Clamp01(ray*1.6f+Mathf.Clamp01(1-Mathf.Sqrt(x*x+y*y)*3.2f));
        });
        // 한 변이 1유닛인 사각형. 모양은 Slash 재질이 그린다.
        public static Sprite Quad => quad?quad:quad=Draw(4,(_,_)=>1);

        static Material Load(string name)
        {
            var shader=Resources.Load<Shader>("Shaders/"+name);
            return new Material(shader){name=name,hideFlags=HideFlags.HideAndDontSave};
        }

        static Sprite Draw(int size,System.Func<float,float,float> alpha)
        {
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            for (int y=0;y<size;y++) for (int x=0;x<size;x++)
                texture.SetPixel(x,y,new Color(1,1,1,alpha((x+.5f)/size*2-1,(y+.5f)/size*2-1)));
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.HideAndDontSave;
            return sprite;
        }

        static ParticleSystem System(Kind kind,int lift,SpriteRenderer body)
        {
            if (systems.TryGetValue((kind,lift),out var found) && found) return found;
            var host=new GameObject("Enemy "+kind);
            host.SetActive(false);
            var made=host.AddComponent<ParticleSystem>();
            var main=made.main;
            main.loop=main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=600;
            // 보상 창이 게임을 멈춰도 허공에 굳어 있지 않게 한다.
            main.useUnscaledTime=true;
            var emission=made.emission;
            emission.enabled=false;
            var shape=made.shape;
            shape.enabled=false;
            var fade=made.colorOverLifetime;
            fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(kind==Kind.Streak?.85f:.45f,.5f),new GradientAlphaKey(0,1)});
            // 안개는 갑자기 나타나지 않고 서서히 짙어졌다가 옅어진다.
            if (kind==Kind.Haze) gradient.SetKeys(gradient.colorKeys,new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.35f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            var size=made.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,kind==Kind.Streak?AnimationCurve.Linear(0,1,1,.25f):
                kind!=Kind.Star?AnimationCurve.EaseInOut(0,.6f,1,1):new AnimationCurve(new Keyframe(0,.3f),new Keyframe(.25f,1),new Keyframe(1,.1f)));
            if (kind==Kind.Streak)
            {
                var drag=made.limitVelocityOverLifetime;
                drag.enabled=true;
                drag.limit=.4f;
                drag.dampen=.12f;
            }
            var view=host.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial=new Material(Glow){mainTexture=(kind switch{Kind.Streak=>Quad,Kind.Star=>Star,_=>Soft}).texture};
            view.sortingLayerID=body.sortingLayerID;
            view.sortingOrder=(kind is Kind.Glow or Kind.Haze?6:7)+lift;
            if (kind==Kind.Streak)
            {
                view.renderMode=ParticleSystemRenderMode.Stretch;
                view.velocityScale=.05f;
                view.lengthScale=1;
            }
            host.SetActive(true);
            made.Play();
            systems[(kind,lift)]=made;
            return made;
        }

        static void Emit(Kind kind,SpriteRenderer body,int lift,Vector2 at,Vector2 speed,Color color,float size,float seconds,float turn=0)
        {
            System(kind,lift,body).Emit(new ParticleSystem.EmitParams
            { position=at,velocity=speed,startColor=color,startSize=size,startLifetime=seconds,rotation=turn },1);
        }

        // 방향을 따라 부채꼴로 튀는 불티. spread가 360이면 사방으로 튄다.
        public static void Spray(SpriteRenderer body,int lift,Vector2 at,Vector2 way,float spread,int count,float speed,Color color,float size=.07f)
        {
            for (int i=0;i<count;i++)
            {
                var go=EnemyStrike.Turned(way,Random.Range(-.5f,.5f)*spread)*(speed*Random.Range(.35f,1));
                Emit(Kind.Streak,body,lift,at,go,Color.Lerp(color,Color.white,Random.value*.6f),size*Random.Range(.7f,1.3f),Random.Range(.2f,.5f));
            }
        }

        // 정해진 시간에 목적지에 닿도록 곧게 날아가는 빛
        public static void Pull(SpriteRenderer body,int lift,Vector2 at,Vector2 speed,Color color,float seconds) =>
            Emit(Kind.Glow,body,lift,at,speed,color,.16f,seconds);

        // 움직이며 부드럽게 사라지는 빛 덩어리
        public static void Drift(SpriteRenderer body,int lift,Vector2 at,Vector2 speed,Color color,float size,float seconds) =>
            Emit(Kind.Haze,body,lift,at,speed,color,size,seconds);

        public static void Flash(SpriteRenderer body,int lift,Vector2 at,float size,Color color,float seconds=.18f) =>
            Emit(Kind.Glow,body,lift,at,default,color,size,seconds);

        public static void Glint(SpriteRenderer body,int lift,Vector2 at,float size,Color color,float seconds=.2f,float turn=0) =>
            Emit(Kind.Star,body,lift,at,default,Color.Lerp(color,Color.white,.6f),size,seconds,turn);

        // 한 점에서 터지는 섬광, 별빛, 불티
        public static void Burst(SpriteRenderer body,int lift,Vector2 at,float size,Color color,int count)
        {
            var light=color;
            light.a=.6f;
            Flash(body,lift,at,size*1.6f,light);
            Glint(body,lift,at,size*1.3f,color,.2f,Random.Range(-20f,20f));
            Spray(body,lift,at,Vector2.up,360,count,3+size*2.4f,color);
        }
    }
}
