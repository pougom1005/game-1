using System;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(Health), typeof(EnemyAI), typeof(EnemyMovement))]
    public sealed class EnemyController : MonoBehaviour
    {
        [SerializeField] EnemyData data;
        [SerializeField, Min(.01f)] float fadeSeconds = .45f;
        EnemyAI ai;
        Collider2D[] colliders;
        float deathTime;
        public EnemyData Data => data;
        public Health Health { get; private set; }
        public float Size { get; private set; }=1;
        public float VisualScale { get; private set; }=1;
        internal float ReachBonus { get; private set; }
        public float Fade => Mathf.Clamp01(1 - (Time.time - deathTime) / fadeSeconds);
        public event Action<EnemyController> Killed;

        // 소환 중에는 움직임, 공격, 충돌, 피격이 모두 멈춘다. 생성기만 소환을 시작한다.
        float summonAt, summonSeconds;
        public bool Summoning { get; private set; }
        public float SummonProgress => Summoning ? Mathf.Clamp01((Time.time-summonAt)/summonSeconds) : 1;
        // 소환진이 밝아진 다음부터 서서히 나타난다.
        public float Opacity => Summoning ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,.82f,SummonProgress)) : 1;

        internal void Summon(float seconds)
        {
            Summoning = true;
            summonAt = Time.time;
            summonSeconds = Mathf.Max(.01f,seconds);
            Health.Untouchable = true;
            GetComponent<Rigidbody2D>().simulated = false;
            // 색을 갱신하기 전 첫 프레임에 완전한 모습이 비치지 않게 한다.
            GetComponentInChildren<SpriteRenderer>().color = Color.clear;
        }

        void Update()
        {
            if (!Summoning || Time.time < summonAt+summonSeconds) return;
            Summoning = false;
            Health.Untouchable = false;
            GetComponent<Rigidbody2D>().simulated = true;
            ai.Wake();
        }

        void Awake()
        {
            Health = GetComponent<Health>();
            Health.Team = Faction.Enemy;
            ai = GetComponent<EnemyAI>();
            colliders = GetComponentsInChildren<Collider2D>();
            if (!data)
            {
                Debug.LogError("EnemyData를 지정하세요.", this);
                ai.enabled = false;
                return;
            }
            ApplyData(data);
        }

        const float BossMass=1000;

        internal void ApplyData(EnemyData source)
        {
            data = source;
            Health.SetMaximum(data.maxHealth);
            Health.Defense = data.defense;
            Health.RestoreFull();
            var visual=GetComponentInChildren<SpriteRenderer>();
            visual.sprite=data.sprite;
            // 몬스터마다 그림 크기가 다르므로 충돌 범위와 피해 숫자 높이를 함께 맞춘다.
            // 등급 배율은 그림과 충돌체에만 적용한다. 루트의 배율은 1로 두어 자식 연출과 이동 계산이 바뀌지 않는다.
            Size=data.Size;
            VisualScale=data.VisualScale;
            ReachBonus=data.ReachBonus;
            Health.Girth=data.Girth;
            visual.transform.localScale=Vector3.one*VisualScale;
            if(TryGetComponent<CircleCollider2D>(out var circle)) circle.radius=data.Radius;
            var anchor=transform.Find("HealthAnchor");
            if(anchor && data.sprite) anchor.localPosition=new Vector3(0,visual.transform.localPosition.y+data.sprite.bounds.max.y*VisualScale+.2f,0);
            GetComponent<EnemyMovement>().Clearance=Mathf.Max(.4f,data.Radius+.04f);
            // 보스는 몸으로 부딪혀도 밀리지 않도록 무겁게 한다. 스스로 움직이는 속도는 그대로다.
            GetComponent<Rigidbody2D>().mass=data.Unmovable?BossMass:1;
            if(data.variant!=null && TryGetComponent<CombatFeedback>(out var feedback))
            {
                var room=GetComponentInParent<RoomController>();
                if(room) feedback.BaseTint=room.Owner.Run.Theme.lighting;
            }
            if((data.aura.a>0 || data.rageBelow>0) && !GetComponent<EnemyAura>()) gameObject.AddComponent<EnemyAura>();
            if(data.Element!=ElementTag.NonElemental && !GetComponent<EnemyElementFx>()) gameObject.AddComponent<EnemyElementFx>();
            if(!GetComponent<EnemyFlashFx>()) gameObject.AddComponent<EnemyFlashFx>();
            if(data.fenrir && !GetComponent<FenrirBoss>()) gameObject.AddComponent<FenrirBoss>();
            if(data.slimeKing && !GetComponent<SlimeKingBoss>()) gameObject.AddComponent<SlimeKingBoss>();
            if(data.goblinBoss && !GetComponent<GoblinBoss>()) gameObject.AddComponent<GoblinBoss>();
            if (data.variant?.animator)
            {
                if(!visual.TryGetComponent<Animator>(out var animator)) animator=visual.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController=data.variant.animator;
            }
        }

        void OnEnable() => Health.Died += Die;
        void OnDisable() => Health.Died -= Die;

        void Die()
        {
            // 충돌과 공격을 먼저 정리한 뒤 생성기 및 외부 구독자에게 알린다.
            deathTime = Time.time;
            ai.Die();
            foreach (var part in colliders) part.enabled = false;
            Destroy(gameObject, fadeSeconds);
            Killed?.Invoke(this);
        }
    }
}
