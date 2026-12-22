using UnityEngine;

namespace DarkFantasy
{
    [System.Serializable]
    public sealed class HitStopController
    {
        public bool enabled = true;
        [Min(0)] public float normalSeconds = .04f, criticalSeconds = .07f;
        // 외부 일시정지(0)와 구별되는 정지에 가까운 값. 종료할 때 다른 시스템의 변경은 보존한다.
        const float HoldScale = .000001f;
        float previous;
        double start, end;
        public bool Active { get; private set; }

        public void Play(bool critical)
        {
            float duration = critical ? criticalSeconds : normalSeconds;
            if (!enabled || duration <= 0 || Time.timeScale <= 0) return;
            if (!Active)
            {
                previous = Time.timeScale;
                start = end = Time.unscaledTimeAsDouble;
                Time.timeScale = HoldScale;
                Active = true;
            }
            // 같은 휘두르기의 적중 수와 무관하게 가장 긴 한 건만 유지한다.
            end = System.Math.Max(end, start + duration);
        }

        public void Tick()
        {
            if (Active && (!enabled || Time.timeScale != HoldScale || Time.unscaledTimeAsDouble >= end)) Stop();
        }

        public void Stop()
        {
            if (Active && Time.timeScale == HoldScale) Time.timeScale = previous;
            Active = false;
        }
    }
}
