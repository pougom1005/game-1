using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public enum EnemyState { Idle, Chase, Windup, Attack, Recovery, Dead, Frozen }

    [RequireComponent(typeof(EnemyAttack))]
    public sealed class EnemyAI : MonoBehaviour
    {
        EnemyMovement movement;
        EnemyAttack attack;
        EnemyData data;
        Health target;
        Health self;
        float remaining;
        public EnemyState State { get; private set; }

        void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            self = GetComponent<Health>();
            attack = GetComponent<EnemyAttack>();
            data = GetComponent<EnemyController>().Data;
        }

        public void SetTarget(Health player)
        {
            data = GetComponent<EnemyController>().Data;
            target = player;
        }

        void Start()
        {
            // 직접 배치한 적만 한 번 검색한다. 생성기는 플레이어 참조를 주입한다.
            if (!target) target = FindAnyObjectByType<CharacterStats>()?.Health;
        }

        void OnDisable()
        {
            if (movement) movement.Stop();
            if (State != EnemyState.Dead) State = EnemyState.Idle;
        }

        public void Die()
        {
            State = EnemyState.Dead;
            target = null;
            enabled = false;
        }

        void Enter(EnemyState next, float seconds = 0)
        {
            if (State == EnemyState.Dead) return;
            movement.Stop();
            State = next;
            remaining = seconds / Mathf.Max(.01f, data.attackSpeed);
        }

        void FixedUpdate()
        {
            // 준비 중이던 공격을 버리고 해동 후 다시 감지한다.
            if (self.Effects.Frozen)
            {
                Enter(EnemyState.Frozen);
                return;
            }
            if (State == EnemyState.Frozen) Enter(EnemyState.Idle);
            if (!target || !target.isActiveAndEnabled || target.IsDead || target.Team != Faction.Player)
            {
                if (State != EnemyState.Idle) Enter(EnemyState.Idle);
                return;
            }

            Vector2 offset = target.transform.position - transform.position;
            float distance = offset.sqrMagnitude;
            switch (State)
            {
                case EnemyState.Idle:
                case EnemyState.Chase:
                    if (distance > data.detectionRange * data.detectionRange)
                    {
                        if (State != EnemyState.Idle) Enter(EnemyState.Idle);
                        return;
                    }
                    if (distance <= data.attackRange * data.attackRange)
                    {
                        movement.Face(offset);
                        attack.Aim(offset);
                        Enter(EnemyState.Windup, data.windup);
                    }
                    else
                    {
                        if (State != EnemyState.Chase) Enter(EnemyState.Chase);
                        movement.Chase(offset, data.moveSpeed, data.attackRange);
                    }
                    break;
                case EnemyState.Windup:
                    movement.Stop();
                    remaining -= Time.fixedDeltaTime;
                    if (remaining > .00001f) return;
                    // 준비 중 이탈한 대상은 실행부에서 다시 검사한다. 판정은 진입 시 한 번뿐이다.
                    Enter(EnemyState.Attack);
                    attack.Execute(target, data);
                    break;
                case EnemyState.Attack:
                    Enter(EnemyState.Recovery, data.recovery);
                    remaining -= Time.fixedDeltaTime;
                    break;
                case EnemyState.Recovery:
                    movement.Stop();
                    remaining -= Time.fixedDeltaTime;
                    if (remaining <= .00001f) Enter(EnemyState.Chase);
                    break;
            }
        }

        void OnDrawGizmosSelected()
        {
            var owner = GetComponent<EnemyController>();
            if (!owner || !owner.Data) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, owner.Data.detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, owner.Data.attackRange);
        }
    }
}
