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
        public float Fade => Mathf.Clamp01(1 - (Time.time - deathTime) / fadeSeconds);
        public event Action<EnemyController> Killed;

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

        internal void ApplyData(EnemyData source)
        {
            data = source;
            Health.SetMaximum(data.maxHealth);
            Health.Defense = data.defense;
            Health.RestoreFull();
            GetComponentInChildren<SpriteRenderer>().sprite = data.sprite;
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
