using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 몬스터 발밑의 소환진, 연기, 어둠의 기둥, 충격파를 그린다. 판정은 없다.
    // 시간은 몬스터의 소환 진행률을 그대로 읽으므로 행동이 풀리는 시점과 어긋나지 않는다.
    [DefaultExecutionOrder(50)]
    public sealed class SummonEffect : MonoBehaviour
    {
        const float WaveSeconds=.35f, PuffSeconds=.45f, Flat=.44f;
        [SerializeField] SpriteRenderer circle, glyph, glow, pillar, wave, puff;
        [SerializeField] Sprite[] smoke=System.Array.Empty<Sprite>();
        readonly List<SpriteRenderer> puffs=new();
        EnemyController unit;
        SummonGrade rule;
        SummonPool pool;
        Color element;
        float width, height, waveAt;
        bool done;
        public EnemyController Unit => unit;
        public SummonGrade Rule => rule;
        public bool CircleShown => circle.enabled && circle.color.a>0;
        public float Brightness => circle.enabled ? circle.color.a : 0;
        public Color CircleColor => circle.color;
        public Color GlyphColor => glyph.color;
        public float Width => width;
        public bool GlowShown => glow.enabled;
        public bool PillarShown => pillar.enabled;
        public bool WaveShown => wave.enabled;
        public int Smoke => puffs.FindAll(p=>p.enabled).Count;

        internal void Play(EnemyController owner,SummonGrade grade,SummonPool home)
        {
            unit=owner;
            rule=grade;
            pool=home;
            done=false;
            var body=owner.GetComponentInChildren<SpriteRenderer>();
            var data=owner.Data;
            var size=data.sprite?data.sprite.bounds.size*owner.VisualScale:Vector3.one;
            // 문양과 빛은 바닥 위에서 스스로 빛난다.
            glyph.sharedMaterial=glow.sharedMaterial=wave.sharedMaterial=EnemySparks.Glow;
            width=size.x*grade.circle;
            height=size.y;
            // 떠 있는 몬스터도 소환진은 그림 아래쪽 바닥에 놓는다.
            float feet=body.transform.localPosition.y+(data.sprite?data.sprite.bounds.min.y*owner.VisualScale:-.5f);
            transform.position=owner.transform.position+new Vector3(0,feet+width*Flat*.18f);
            // 속성 몬스터는 안쪽 문양이 속성 색을 띤다. 일반 등급은 바깥 원까지 속성 색을 쓰고, 상위 등급은 등급 색을 지킨다.
            bool elemental=data.Element!=ElementTag.NonElemental;
            element=elemental?ElementColors.Of(data.Element):grade.color;
            while(puffs.Count<grade.smoke) puffs.Add(Instantiate(puff,transform));
            gameObject.SetActive(true);
            LateUpdate();
        }

        void LateUpdate()
        {
            // 방이 사라지거나 몬스터가 없어지면 남기지 않고 바로 거둔다.
            if(!unit || !unit.isActiveAndEnabled || unit.Health.IsDead) { Release();return; }
            if(!done && !unit.Summoning)
            {
                done=true;
                waveAt=Time.time;
                Hide();
            }
            if(done) { Wave();return; }
            float t=unit.SummonProgress;
            // 소환진이 나타나 점점 밝아지고, 몬스터가 다 나타난 뒤 연기와 함께 사라진다.
            float leave=1-Mathf.InverseLerp(.82f,1,t);
            float power=Mathf.Lerp(.35f,1,Mathf.InverseLerp(.05f,.7f,t))*Mathf.InverseLerp(0,.08f,t)*leave;
            float grow=Mathf.Lerp(.7f,1,1-Mathf.Pow(1-Mathf.Clamp01(t/.25f),2));
            Disc(circle,rule.grade==EnemyGrade.Normal?element:rule.color,power,width*grow);
            Disc(glyph,element,power*Mathf.Lerp(.75f,1,Mathf.PingPong(t*rule.seconds*6,1)),width*grow);
            Disc(glow,rule.color,rule.glow*power,width*1.25f);
            Pillar(t);
            Rise(t*rule.seconds,Mathf.InverseLerp(.08f,.3f,t)*leave);
        }

        static void Disc(SpriteRenderer part,Color color,float alpha,float wide)
        {
            part.enabled=alpha>0;
            color.a=alpha;
            part.color=color;
            part.transform.localScale=Vector3.one*(wide/part.sprite.bounds.size.x);
        }

        void Pillar(float t)
        {
            float open=Mathf.InverseLerp(.12f,.4f,t),close=Mathf.InverseLerp(.72f,.97f,t);
            pillar.enabled=rule.pillar && open>0 && close<1;
            if(!pillar.enabled) return;
            var size=pillar.sprite.bounds.size;
            // 바닥에서 솟아오른 뒤 가늘어지며 사라진다.
            float tall=height*1.9f*(1-(1-open)*(1-open)),wide=width*.62f*(1-close*close);
            pillar.transform.localScale=new Vector3(wide/size.x,tall/size.y,1);
            pillar.transform.localPosition=new Vector3(0,tall*.5f);
            pillar.color=new Color(1,1,1,.85f*(1-close*.5f));
        }

        void Rise(float time,float strength)
        {
            for(int i=0;i<puffs.Count;i++)
            {
                var part=puffs[i];
                float age=time/PuffSeconds-i/(float)Mathf.Max(1,rule.smoke),t=Mathf.Repeat(age,1);
                part.enabled=i<rule.smoke && age>=0 && strength>0;
                if(!part.enabled) continue;
                float angle=i*2.4f+Mathf.Floor(age)*1.3f,y=Mathf.Sin(angle);
                bool front=y<0;
                // 앞쪽 연기는 발목까지만 올라와 몬스터를 가리지 않는다.
                float up=t*height*(front?.18f:.85f);
                var at=new Vector2(Mathf.Cos(angle)*width*(front?.46f:.4f),y*width*Flat*.42f+up);
                part.transform.localPosition=new Vector3(Mathf.Round(at.x*16)/16,Mathf.Round(at.y*16)/16);
                part.transform.localScale=Vector3.one*(rule.smokeSize*(front?.8f:1));
                part.sprite=smoke[Mathf.Min(smoke.Length-1,(int)(t*smoke.Length))];
                part.flipX=i%2==1;
                part.sortingOrder=front?5:3;
                var color=rule.smokeTint;
                color.a=strength*(front?.6f:.9f)*(1-t*t*.6f);
                part.color=color;
            }
        }

        // 소환이 끝난 순간 바닥을 따라 퍼지는 고리. 피해는 없다.
        void Wave()
        {
            float t=(Time.time-waveAt)/WaveSeconds;
            if(!rule.shockwave || t>=1) { Release();return; }
            Disc(wave,rule.color,1-t*t,width*Mathf.Lerp(.6f,2.1f,1-(1-t)*(1-t)));
        }

        void Hide()
        {
            circle.enabled=glyph.enabled=glow.enabled=pillar.enabled=wave.enabled=false;
            foreach(var part in puffs) part.enabled=false;
        }

        void Release()
        {
            Hide();
            unit=null;
            gameObject.SetActive(false);
            pool.Return(this);
        }
    }
}
