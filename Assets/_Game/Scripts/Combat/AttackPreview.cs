using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [RequireComponent(typeof(LineRenderer), typeof(WeaponController))]
    public sealed class AttackPreview : MonoBehaviour
    {
        [SerializeField] bool showInGame = true;
        WeaponController controller;
        LineRenderer line;
        float hideAt;
        const int Segments = 32;

        void Awake()
        {
            controller = GetComponent<WeaponController>();
            line = GetComponent<LineRenderer>();
            line.enabled = false;
        }

        void OnEnable() => controller.Attacked += Show;
        void OnDisable()
        {
            controller.Attacked -= Show;
            line.enabled = false;
        }

        void Show(Vector2 direction)
        {
            if (!showInGame) return;
            var weapon = controller.Equipped;
            line.enabled = true;
            line.positionCount = Segments + 3;
            line.SetPosition(0, transform.position);
            for (int i = 0; i <= Segments; i++)
                line.SetPosition(i + 1, Point(weapon, direction, i));
            line.SetPosition(Segments + 2, transform.position);
            hideAt = Time.time + 0.16f;
        }

        void Update()
        {
            if (line.enabled && (!showInGame || Time.time >= hideAt)) line.enabled = false;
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
