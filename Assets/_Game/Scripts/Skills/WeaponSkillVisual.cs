using System.Collections.Generic;
using UnityEngine;

namespace DarkFantasy
{
    // 무기 고유 스킬이 이어지는 동안 플레이어 둘레에 그리는 효과. 능력치와 판정은 SkillEffect가 처리한다.
    // 데이터에 따라 회전 참격, 보호막, 바람 고리 중 하나를 그린다.
    [DefaultExecutionOrder(140), RequireComponent(typeof(SkillEffect), typeof(LineRenderer))]
    public sealed class WeaponSkillVisual : MonoBehaviour
    {
        const int Segments = 40;
        [Min(.1f)] public float shieldRadius = .95f, windRadius = .72f;
        [Tooltip("끝나기 전에 서서히 옅어지는 시간")]
        [Min(0)] public float warning = .6f;
        SkillEffect effect;
        WeaponController weapon;
        LineRenderer source;
        Material plain;
        readonly List<LineRenderer> lines = new();
        AnimationCurve taper, trail, flat, disc;
        int used, order;

        void Start()
        {
            effect = GetComponent<SkillEffect>();
            weapon = effect.Source.Owner.GetComponent<WeaponController>();
            source = GetComponent<LineRenderer>();
            source.useWorldSpace = false;
            plain = source.sharedMaterial;
            order = source.sortingOrder;
            lines.Add(source);
            flat = AnimationCurve.Constant(0,1,1);
            // 가로선 하나의 폭을 반원 모양으로 바꿔 빈틈 없는 원판을 만든다.
            disc = new AnimationCurve();
            for (int i=0;i<=24;i++)
            {
                float u = (1-Mathf.Cos(Mathf.PI*i/24))*.5f;
                disc.AddKey(u,2*Mathf.Sqrt(u*(1-u)));
            }
            taper = new AnimationCurve();
            for (int i=0;i<=8;i++) taper.AddKey(i/8f,Mathf.Sin(Mathf.PI*i/8f));
            // 칼날 쪽이 두껍고 지나온 쪽으로 갈수록 사라진다.
            trail = new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.08f,1),new Keyframe(1,0));
            Draw();
        }

        void LateUpdate()
        {
            if (source) Draw();
        }

        LineRenderer Next()
        {
            if (used == lines.Count)
            {
                var line = new GameObject("Band").AddComponent<LineRenderer>();
                line.transform.SetParent(transform,false);
                line.useWorldSpace = false;
                line.sharedMaterial = source.sharedMaterial;
                line.sortingLayerID = source.sortingLayerID;
                lines.Add(line);
            }
            var next = lines[used];
            next.sortingOrder = order+used;
            used++;
            return next;
        }

        void Arc(float radius,float from,float sweep,float width,Color color,AnimationCurve shape=null,float squash=1,float height=0,bool glow=false)
        {
            var line = Next();
            line.sharedMaterial = glow ? EnemySparks.Glow : plain;
            line.positionCount = Segments+1;
            line.widthCurve = shape ?? flat;
            line.widthMultiplier = width*transform.lossyScale.x;
            line.startColor = line.endColor = color;
            for (int i=0;i<=Segments;i++)
            {
                float angle = (from+sweep*i/Segments)*Mathf.Deg2Rad;
                line.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*squash+height));
            }
        }

        void Disc(float radius,Color color)
        {
            var line = Next();
            line.sharedMaterial = plain;
            line.positionCount = Segments+1;
            line.widthCurve = disc;
            line.widthMultiplier = radius*2*transform.lossyScale.x;
            line.startColor = line.endColor = color;
            for (int i=0;i<=Segments;i++) line.SetPosition(i,new Vector3(-Mathf.Cos(Mathf.PI*i/Segments)*radius,0));
        }

        static Color Fade(Color color,float alpha) { color.a *= alpha; return color; }

        void Draw()
        {
            var data = effect.Source.Data;
            used = 0;
            // 마을에서는 건물과 앞뒤가 맞도록 시전자의 현재 위치를 따른다.
            if (effect.Source.Owner.InTown) order = TownController.Depth(transform.position.y)+40;
            float age = effect.Age, left = effect.Left;
            float alpha = Mathf.Clamp01(age/.08f);
            if (left < warning) alpha *= Mathf.Lerp(.25f,1,left/warning);
            if (data.Spins) Blade(data,alpha);
            else if (data.damageTakenScale < 1) Shield(data,age,alpha);
            else Wind(data,age,alpha);
        }

        void Blade(Data.CommonSkillData data,float alpha)
        {
            float back = weapon && weapon.Facing < 0 ? -1 : 1, head = weapon ? weapon.SpinAngle : effect.Age*-1080;
            Color ember = new(.42f,.07f,.09f,.6f), edge = new(.97f,.38f,.1f,.95f), core = new(1,.94f,.74f,1);
            // 실제 판정 반경
            Arc(data.radius,0,360,.035f,Fade(edge,.35f*alpha));
            // 칼날을 감싸고 길게 따라오는 빛
            Arc(data.radius*.80f,head,back*300,data.radius*.5f,Fade(edge,.22f*alpha),trail,glow:true);
            Arc(data.radius*.80f,head,back*250,data.radius*.36f,Fade(ember,alpha),trail);
            Arc(data.radius*.84f,head,back*200,data.radius*.24f,Fade(edge,alpha),trail);
            Arc(data.radius*.88f,head,back*150,data.radius*.10f,Fade(core,alpha),trail);
            Arc(data.radius*.52f,head+150,back*140,data.radius*.09f,Fade(edge,.55f*alpha),trail);
            Arc(data.radius*.84f,head+180,back*150,data.radius*.18f,Fade(edge,.35f*alpha),trail,glow:true);
        }

        void Shield(Data.CommonSkillData data,float age,float alpha)
        {
            float pulse = 1+.03f*Mathf.Sin(age*7), radius = shieldRadius*pulse;
            var tint = data.tint;
            // 반투명 원판 위에 테두리와 흐르는 빛을 얹는다.
            Disc(radius,Fade(tint,.06f*alpha));
            Arc(radius,0,360,.32f,Fade(tint,.22f*alpha),glow:true);
            Arc(radius,0,360,.09f,Fade(tint,.85f*alpha));
            Arc(radius*.93f,age*140,110,.07f,Fade(Color.white,.8f*alpha),taper);
            Arc(radius*.93f,age*140+180,80,.05f,Fade(Color.white,.6f*alpha),taper);
            Burst(age,radius,tint);
        }

        void Wind(Data.CommonSkillData data,float age,float alpha)
        {
            var tint = data.tint;
            for (int i=0;i<3;i++)
            {
                float height = -.38f+i*.3f, radius = windRadius*(1-.14f*i);
                Arc(radius,-age*620+i*130,190,.26f,Fade(tint,.28f*alpha),taper,.38f,height,true);
                Arc(radius,-age*620+i*130,150,.085f,Fade(tint,.9f*alpha),taper,.38f,height);
                Arc(radius,-age*620+i*130+180,110,.05f,Fade(Color.white,.75f*alpha),taper,.38f,height);
            }
            Burst(age,windRadius,tint);
        }

        // 발동 순간 한 번 퍼지는 고리
        void Burst(float age,float radius,Color tint)
        {
            float t = Mathf.Clamp01(age/.3f);
            Arc(radius*(1+1.1f*t),0,360,.12f*(1-t),Fade(tint,1-t));
        }
    }
}
