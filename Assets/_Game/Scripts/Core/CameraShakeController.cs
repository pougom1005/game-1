using UnityEngine;

namespace DarkFantasy
{
    [System.Serializable]
    public sealed class CameraShakeController
    {
        public bool enabled = true;
        [Min(0)] public float duration = .10f, strength = .08f;
        [Min(1)] public float criticalScale = 1.6f;
        [Range(0,1)] public float skillScale = .25f;
        [Min(0)] public float skillInterval = .22f;
        float amplitude, started, nextSkill;
        Vector3 offset, appliedPosition;

        public void Play(bool critical, bool skill)
        {
            if (!enabled || duration<=0 || Time.timeScale<=0) return;
            float now = Time.unscaledTime;
            if (skill && now < nextSkill) return;
            float force = strength * (critical ? criticalScale : 1) * (skill ? skillScale : 1);
            if (now-started < duration && force <= amplitude) return;
            if (force <= 0) return;
            nextSkill = now + skillInterval;
            started = now;
            amplitude = force;
        }

        // 이전 진동분을 추적 계산에서 제외한다. 방 이동으로 카메라가 재배치되면 차감하지 않는다.
        public void Remove(Transform camera)
        {
            if (camera.position == appliedPosition) camera.position -= offset;
            offset = Vector3.zero;
        }

        public void Apply(Transform camera)
        {
            float age = Time.unscaledTime-started;
            if (!enabled || age >= duration || Time.timeScale<=0) { amplitude = 0; return; }
            float t = age/duration;
            offset = new Vector3(Mathf.Cos(t*24),Mathf.Sin(t*33),0).normalized * (amplitude*(1-t));
            appliedPosition = camera.position + offset;
            camera.position = appliedPosition;
        }
    }
}
