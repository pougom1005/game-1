using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 플레이어 스킬의 은은한 빛, 투사체의 꼬리, 부딪힌 자리의 충격파.
    // 번쩍이거나 깜박이지 않도록 모든 밝기는 부드럽게 오르내리기만 한다. 판정에는 관여하지 않는다.
    [DefaultExecutionOrder(150),RequireComponent(typeof(SkillEffect))]
    public sealed class SkillGlow : MonoBehaviour
    {
        const float PuffStep=.05f;
        SkillEffect effect;
        SpriteRenderer halo,sprite;
        Renderer lead;
        TrailRenderer wide,core;
        float puff;
        bool landed;

        // 이펙트를 다시 쓸 때마다 SkillEffect가 자리를 잡은 뒤에 부른다.
        internal static void Begin(SkillEffect effect)
        {
            if (!effect.TryGetComponent(out SkillGlow glow)) glow=effect.gameObject.AddComponent<SkillGlow>();
            glow.Restart();
        }

        CommonSkillData Data => effect.Source.Data;
        bool Flying => Data.execution==SkillExecution.Projectile;

        void Restart()
        {
            if (!effect) Build();
            landed=false;
            puff=0;
            halo.enabled=false;
            if (wide)
            {
                // 지난번에 끝난 자리에서 새 자리까지 꼬리가 이어지지 않게 한다.
                wide.Clear();
                core.Clear();
                wide.emitting=core.emitting=true;
            }
            if (Data.execution==SkillExecution.Melee)
                SkillWave.Show(lead,transform.position,Data.radius*effect.Size,Data.tint,.45f,true,effect.Direction);
            LateUpdate();
        }

        void Build()
        {
            effect=GetComponent<SkillEffect>();
            sprite=GetComponent<SpriteRenderer>();
            lead=GetComponent<Renderer>();
            halo=new GameObject("Skill halo").AddComponent<SpriteRenderer>();
            halo.transform.SetParent(transform,false);
            halo.sprite=EnemySparks.Soft;
            halo.sharedMaterial=EnemySparks.Glow;
            if (lead)
            {
                halo.sortingLayerID=lead.sortingLayerID;
                halo.sortingOrder=lead.sortingOrder-1;
            }
            if (!Flying) return;
            float thick=Mathf.Max(.16f,Data.projectileRadius*1.5f);
            wide=Tail("Skill tail",thick,.26f,.4f);
            core=Tail("Skill tail core",thick*.4f,.16f,.6f);
        }

        TrailRenderer Tail(string title,float width,float seconds,float alpha)
        {
            var tail=new GameObject(title).AddComponent<TrailRenderer>();
            tail.transform.SetParent(transform,false);
            tail.sharedMaterial=EnemySparks.Glow;
            tail.sortingLayerID=halo.sortingLayerID;
            tail.sortingOrder=halo.sortingOrder;
            tail.time=seconds;
            tail.minVertexDistance=.05f;
            tail.widthCurve=AnimationCurve.EaseInOut(0,1,1,0);
            tail.widthMultiplier=width;
            var tint=Data.tint;
            tail.startColor=new Color(tint.r,tint.g,tint.b,alpha);
            tail.endColor=new Color(tint.r,tint.g,tint.b,0);
            return tail;
        }

        // 적이나 벽에 닿은 자리에서 한 번 퍼지는 작은 물결
        internal static void Impact(SkillEffect effect,Vector2 point) =>
            SkillWave.Show(effect.GetComponent<Renderer>(),point,Mathf.Max(.55f,effect.Source.Data.projectileRadius*2.4f)*effect.Size,effect.Source.Data.tint,.32f);

        void LateUpdate()
        {
            if (!effect || effect.Source==null || !effect.Source.Owner) return;
            var d=Data;
            if (effect.Landed && !landed)
            {
                landed=true;
                float reach=Flying?d.blastRadius:d.waveSpeed>0 || d.execution==SkillExecution.Melee?0:d.radius;
                if (reach>0) SkillWave.Show(lead,transform.position,reach*effect.Size,d.tint,Mathf.Max(.45f,Flying?d.blastTime:d.duration));
                if (wide) wide.emitting=core.emitting=false;
            }
            float alpha=0,size=1;
            Vector2 at=default;
            if (Flying)
            {
                if (!landed) { alpha=.55f;size=(sprite && sprite.sprite?Mathf.Max(sprite.sprite.bounds.size.x,sprite.sprite.bounds.size.y):.8f)*2.1f; }
            }
            else if (d.execution==SkillExecution.PersistentArea)
            {
                alpha=.2f*Mathf.Clamp01(Mathf.Min(effect.Age,effect.Left)/.35f);
                // 앞으로 뿜는 스킬은 뿜는 쪽을, 둘레의 스킬은 전체를 물들인다.
                bool ahead=d.beamWidth>0 || d.angle<360;
                size=d.beamWidth>0?3:d.radius*(ahead?1.5f:2.3f);
                if (ahead) at=effect.Direction*(d.beamWidth>0?.6f:d.radius*.5f);
            }
            else if (d.execution==SkillExecution.OwnerState)
            {
                alpha=(d.Spins?.13f:.26f)*Mathf.Clamp01(Mathf.Min(effect.Age,effect.Left)/.35f);
                size=d.Spins?d.radius*2.2f:2.6f;
            }
            else if (d.waveSpeed>0)
            {
                alpha=.32f*Mathf.Clamp01(effect.Front*2)*(1-.8f*effect.Front/Mathf.Max(.01f,d.radius));
                size=effect.Front*2.3f;
            }
            else if (d.impactDelay>0 && !landed)
            {
                // 떨어지기 전까지 바닥이 서서히 달아오른다.
                float t=Mathf.Clamp01(effect.Age/d.impactDelay);
                alpha=.4f*t*t;
                size=d.radius*2.1f;
            }
            halo.enabled=alpha>.005f;
            if (halo.enabled)
            {
                var color=d.tint;
                color.a=alpha;
                halo.color=color;
                halo.transform.localPosition=at;
                halo.transform.localScale=Vector3.one*size;
            }
            if (d.execution==SkillExecution.PersistentArea && !effect.Source.Owner.InTown) Drift(d);
        }

        // 지속 스킬에서 천천히 피어오르거나 앞으로 흘러가는 부드러운 빛 덩어리
        void Drift(CommonSkillData d)
        {
            puff+=Time.deltaTime;
            if (puff<PuffStep || effect.Left<.25f) return;
            puff=0;
            int lift=(lead?lead.sortingOrder:8)-6;
            var color=d.tint;
            float reach=d.radius*effect.Size;
            Vector2 center=transform.position;
            if (d.beamWidth>0 || d.angle<360)
            {
                bool beam=d.beamWidth>0;
                color.a=.3f;
                var way=beam?effect.Direction:EnemyStrike.Turned(effect.Direction,Random.Range(-.4f,.4f)*d.angle);
                float seconds=beam?.4f:.5f,wide=beam?d.beamWidth*effect.Size*1.3f:reach*.4f;
                EnemySparks.Drift(halo,lift,center+way*.3f,way*(Mathf.Max(.1f,reach-wide*.5f-.3f)/seconds),color,wide,seconds);
                return;
            }
            color.a=.22f;
            var spot=Random.insideUnitCircle*(reach*.75f);
            EnemySparks.Drift(halo,lift,center+spot,new Vector2(0,.35f),color,reach*.55f,.9f);
        }
    }

    // 한 번 퍼지고 사라지는 물결이나 둥근 검광. 투사체가 꺼진 뒤에도 끝까지 보이도록 따로 둔다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SkillWave : MonoBehaviour
    {
        static readonly Stack<SkillWave> idle=new();
        static readonly int slashId=Shader.PropertyToID("_Slash"),gridId=Shader.PropertyToID("_Grid"),calmId=Shader.PropertyToID("_Calm");
        static MaterialPropertyBlock block;
        SpriteRenderer view;
        float age,seconds,side,noise;
        bool sweep;

        internal static void Show(Renderer near,Vector2 at,float radius,Color color,float seconds,bool sweep=false,Vector2 way=default)
        {
            SkillWave wave=null;
            // 장면이 바뀌면 사라진 것이 남아 있으므로 건너뛴다.
            while (!wave && idle.Count>0) wave=idle.Pop();
            if (!wave)
            {
                wave=new GameObject("Skill wave").AddComponent<SkillWave>();
                wave.view=wave.gameObject.AddComponent<SpriteRenderer>();
                wave.view.sprite=EnemySparks.Quad;
                wave.view.sharedMaterial=EnemySparks.Slash;
            }
            wave.transform.SetPositionAndRotation(at,sweep?Quaternion.FromToRotation(Vector3.right,way):Quaternion.identity);
            wave.transform.localScale=new Vector3(radius*2,radius*2,1);
            if (near) { wave.view.sortingLayerID=near.sortingLayerID;wave.view.sortingOrder=near.sortingOrder; }
            color.a=.85f;
            wave.view.color=color;
            wave.age=0;
            wave.seconds=seconds;
            wave.sweep=sweep;
            wave.side=way.x<0?-1:1;
            wave.noise=Random.value*10;
            wave.gameObject.SetActive(true);
            wave.Draw(radius);
        }

        void Update()
        {
            age+=Time.deltaTime;
            if (age>=seconds) { gameObject.SetActive(false);idle.Push(this);return; }
            Draw(transform.localScale.x*.5f);
        }

        void Draw(float radius)
        {
            block??=new MaterialPropertyBlock();
            view.GetPropertyBlock(block);
            float grid=Mathf.Round(radius*2*PixelScreen.PixelsPerUnit);
            block.SetVector(slashId,new Vector4(sweep?0:2,Mathf.PI,side,age/seconds));
            block.SetVector(gridId,new Vector4(grid,grid,1,noise));
            block.SetFloat(calmId,1);
            view.SetPropertyBlock(block);
        }
    }

    // 시전자에서 적까지 이어지는 번개 한 줄기. 다시 꺾이거나 깜박이지 않고 서서히 사라진다.
    public sealed class SkillBolt : MonoBehaviour
    {
        const float Seconds=.35f;
        LineRenderer wide,core;
        float age;
        Color tint;

        internal static void Show(Renderer near,Vector2 from,Vector2 to,Color tint)
        {
            var bolt=new GameObject("Skill bolt").AddComponent<SkillBolt>();
            bolt.tint=tint;
            int count=Mathf.Clamp(Mathf.CeilToInt((to-from).magnitude*3),3,30);
            var side=Vector2.Perpendicular((to-from).normalized);
            var points=new Vector3[count+1];
            for (int i=0;i<=count;i++)
                points[i]=Vector2.Lerp(from,to,i/(float)count)+(i==0 || i==count?Vector2.zero:side*Random.Range(-.22f,.22f));
            bolt.wide=bolt.Line(near,points);
            bolt.core=bolt.Line(near,points);
            bolt.Draw();
        }

        LineRenderer Line(Renderer near,Vector3[] points)
        {
            var line=new GameObject("Line").AddComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.sharedMaterial=EnemySparks.Glow;
            if (near) line.sortingLayerID=near.sortingLayerID;
            line.sortingOrder=11;
            line.useWorldSpace=true;
            line.positionCount=points.Length;
            line.SetPositions(points);
            return line;
        }

        void Update()
        {
            age+=Time.deltaTime;
            if (age>=Seconds) Destroy(gameObject);
            else Draw();
        }

        void Draw()
        {
            float left=1-age/Seconds;
            Paint(wide,.36f*left,tint,.35f*left);
            Paint(core,.09f*left+.02f,Color.Lerp(tint,Color.white,.4f),.9f*left);
        }

        static void Paint(LineRenderer line,float width,Color color,float alpha)
        {
            color.a=alpha;
            line.widthMultiplier=width;
            line.startColor=line.endColor=color;
        }
    }
}
