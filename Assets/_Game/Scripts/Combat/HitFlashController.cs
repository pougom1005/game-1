using UnityEngine;

namespace DarkFantasy
{
    [System.Serializable]
    public sealed class HitFlashController
    {
        [Min(0)] public float duration = .08f;
        public Color normal = new(1,.32f,.23f);
        public Color critical = new(1,.86f,.28f);
        float until;
        Color tint;

        public void Play(bool crit)
        {
            float now = Time.unscaledTime;
            if (!crit && now < until) return;
            until = now + duration;
            tint = crit ? critical : normal;
        }

        public Color Resolve(Color original) => Time.unscaledTime < until ? tint : original;
        public void Clear() => until = 0;
    }
}
