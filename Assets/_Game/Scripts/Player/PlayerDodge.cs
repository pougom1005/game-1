using System;
using UnityEngine;

namespace DarkFantasy
{
    public sealed class PlayerDodge : MonoBehaviour
    {
        [SerializeField, Min(0f)] float distance = 3f;
        [SerializeField, Min(0.001f)] float duration = 0.2f;
        [SerializeField, Min(0f)] float cooldown = 1f;
        [Tooltip("0이면 거리 / 지속 시간으로 자동 계산합니다. 양수이면 지정 속도로 거리 또는 시간 한도까지 이동합니다.")]
        [SerializeField, Min(0f)] float speedLimit;

        Vector2 direction;
        float timeLeft;
        float distanceLeft;
        float speed;
        CharacterStats stats;

        void Awake() => stats = GetComponent<CharacterStats>();
        public bool IsDodging { get; private set; }
        public float CooldownRemaining { get; private set; }
        public event Action Started;
        public event Action Ended;
        public event Action Completed;

        public void TryStart(Vector2 heading)
        {
            if (Time.timeScale <= 0f || IsDodging || CooldownRemaining > 0f || heading.sqrMagnitude == 0f) return;
            direction = heading.normalized;
            timeLeft = duration;
            distanceLeft = distance;
            speed = speedLimit > 0f ? speedLimit : distance / duration;
            IsDodging = true;
            Started?.Invoke();
        }

        public bool Step(float dt, out Vector2 velocity)
        {
            velocity = Vector2.zero;
            if (!IsDodging)
            {
                CooldownRemaining = CooldownRemaining <= dt + 0.00001f ? 0f : CooldownRemaining - dt;
                return false;
            }

            // 마지막 물리 스텝까지 끝난 뒤 쿨다운을 시작한다.
            if (timeLeft <= 0.00001f || distanceLeft <= 0.00001f)
            {
                CooldownRemaining = cooldown * (1f - (stats ? stats.Final.cooldownReduction : 0f));
                IsDodging = false;
                Ended?.Invoke();
                Completed?.Invoke();
                return false;
            }

            // 벽에 막힌 거리도 소모한다. 남은 거리를 나중에 순간 이동으로 보정하지 않는다.
            float step = Mathf.Min(distanceLeft, speed * Mathf.Min(dt, timeLeft));
            timeLeft -= dt;
            distanceLeft -= step;
            velocity = direction * (step / dt);
            return true;
        }

        public void ResetDodge()
        {
            CooldownRemaining = 0f;
            if (!IsDodging) return;
            IsDodging = false;
            Ended?.Invoke();
        }
    }
}
