using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DefaultExecutionOrder(130), RequireComponent(typeof(LineRenderer), typeof(WeaponController))]
    public sealed class AttackPreview : MonoBehaviour
    {
        [SerializeField] bool showInGame = true;
        WeaponController controller;
        LineRenderer line;
        [Min(.01f)] public float trailWidth = .22f;
        [Min(.01f)] public float fadeSeconds = .11f;
        [Range(0,1)] public float ghostOpacity = .45f;
        readonly SpriteRenderer[] ghosts = new SpriteRenderer[3];
        float fadeAt;
        bool fading;
        const int Segments = 32;

        void Awake()
        {
            controller = GetComponent<WeaponController>();
            line = GetComponent<LineRenderer>();
            line.enabled = false;
        }

        void Start()
        {
            line.useWorldSpace = false;
            line.positionCount = Segments+1;
            line.widthCurve = new AnimationCurve(new Keyframe(0,0),new Keyframe(.64f,1),new Keyframe(1,0));
            if (!controller.Blade) return;
            for (int i=0;i<ghosts.Length;i++)
            {
                var ghost = ghosts[i] = new GameObject("Blade Echo").AddComponent<SpriteRenderer>();
                ghost.transform.SetParent(transform,false);
                ghost.sprite = controller.Blade.sprite;
                ghost.sharedMaterial = controller.Blade.sharedMaterial;
                ghost.sortingOrder = controller.Blade.sortingOrder-1;
                ghost.enabled = false;
            }
        }

        void OnDisable()
        {
            line.enabled = false;
            foreach (var ghost in ghosts) if (ghost) ghost.enabled = false;
        }

        // 잔상과 원호는 시각 효과 전용이며 실제 부채꼴 판정은 SectorAttack에서만 처리한다.
        void LateUpdate()
        {
            float t = controller.Sweep;
            if (t < 1) fading = false;
            else if (!fading) { fadeAt = Time.time; fading = true; }
            float alpha = fading ? Mathf.Clamp01(1-(Time.time-fadeAt)/fadeSeconds) : 1;
            line.enabled = showInGame && t > 0 && alpha>0 && controller.Equipped;
            foreach (var ghost in ghosts) if (ghost) ghost.enabled = line.enabled;
            if (!line.enabled) return;
            float arc = controller.Arc*controller.Facing;
            Vector3 Ray(float u) => Quaternion.Euler(0,0,arc*(1-2*u))*(Vector3)controller.Heading;
            float progress = Mathf.Clamp01(controller.Curve.Evaluate(t));
            float radius = controller.Equipped.range;
            // 무기를 바꾸면 궤적 두께와 잔상도 그 무기를 따른다.
            line.widthMultiplier = trailWidth*alpha*radius*.5f;
            line.startColor = new Color(.98f,.36f,.07f,.15f*alpha);
            line.endColor = new Color(1,.96f,.73f,alpha);
            for (int i=0;i<=Segments;i++)
                line.SetPosition(i,Ray(progress*i/Segments)*radius);
            for (int i=0;i<ghosts.Length;i++)
            {
                var ghost = ghosts[i];
                if (!ghost || !controller.Blade) continue;
                ghost.sprite = controller.Blade.sprite;
                Vector3 ray = Ray(Mathf.Max(0,progress-.11f*(i+1)));
                ghost.transform.right = ray;
                ghost.transform.localPosition = ray*Vector3.Distance(controller.Blade.transform.position,transform.position);
                ghost.color = new Color(1,.73f,.36f,ghostOpacity*alpha*(1-i*.29f));
            }
        }

        Vector3 Point(WeaponData weapon, Vector2 direction, int i)
        {
            float angle = weapon.angle * (i / (float)Segments - 0.5f);
            return transform.position + Quaternion.Euler(0, 0, angle) * (Vector3)direction * weapon.range;
        }

        void OnDrawGizmosSelected()
        {
            var previewWeapon = GetComponent<WeaponController>().PreviewWeapon;
            if (!previewWeapon) return;
            Vector2 direction = Application.isPlaying ? GetComponent<PlayerAim>().Direction : Vector2.right;
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, direction * previewWeapon.range);
            Vector3 previous = transform.position;
            for (int i = 0; i <= Segments; i++)
            {
                Vector3 next = Point(previewWeapon, direction, i);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
            Gizmos.DrawLine(previous, transform.position);
        }
    }
}
