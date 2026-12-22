using UnityEngine;

namespace DarkFantasy
{
    [System.Serializable]
    public sealed class ImpactEffectController
    {
        [Min(0)] public float duration = .14f, radius = .68f;
        [Min(1)] public float criticalScale = 1.45f;
        [Range(3,16)] public int rays = 7;
        float start = -10;
        bool critical;
        Vector3 point;

        public void Play(Vector3 position, bool crit)
        {
            if (!crit && Time.unscaledTime-start < duration*.5f) return;
            start = Time.unscaledTime;
            critical = crit;
            point = position;
        }

        public void Clear() => start = -10;

        // 한 대상당 한 번의 불꽃만 유지한다. 난수와 추가 GameObject를 사용하지 않는다.
        public void Draw(Camera view)
        {
            float age = Time.unscaledTime-start;
            if (duration <= 0 || age>=duration) return;
            float t = age/duration;
            var p = view.WorldToScreenPoint(point);
            float size = view.pixelHeight/(2*view.orthographicSize) * (critical ? criticalScale : 1);
            float pixel = Mathf.Max(2,Mathf.Round(size/16));
            var old = GUI.color;
            int count = critical ? rays+3 : rays;
            for (int i=0;i<count;i++)
            {
                float angle = i*2*Mathf.PI/count+.4f;
                float length = size*radius*(i%2==0 ? 1 : .68f);
                for (int j=0;j<3;j++)
                {
                    float r = length*(.1f + (2-t)*t) - j*pixel;
                    GUI.color = j==0 ? new Color(1,1,.82f,1-t) : new Color(1,critical ? .32f : .64f,.08f,1-t);
                    GUI.DrawTexture(new Rect(Mathf.Round(p.x+Mathf.Cos(angle)*r),
                        Mathf.Round(Screen.height-p.y+Mathf.Sin(angle)*r),pixel,pixel),Texture2D.whiteTexture);
                }
            }
            GUI.color = old;
        }
    }
}
