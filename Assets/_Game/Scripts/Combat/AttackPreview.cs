using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DefaultExecutionOrder(130), RequireComponent(typeof(WeaponController))]
    public sealed class AttackPreview : MonoBehaviour
    {
        [SerializeField] bool showInGame = true;
        WeaponController controller;
        [Tooltip("초승달 궤적의 가장 두꺼운 곳. 무기 사거리에 대한 비율이다."), Range(.05f,.8f)] public float slashWidth = .34f;
        [Min(.01f)] public float fadeSeconds = .11f;
        // 몸 그림과 같은 굵기의 픽셀(화면 2픽셀)로 그린다.
        const float Density = PixelScreen.PixelsPerUnit*.5f;
        static readonly Color32 edge = new(244,240,255,255), blade = new(162,156,208,255), tail = new(56,64,140,255);
        SpriteRenderer slash;
        Texture2D canvas;
        Color32[] pixels;
        float fadeAt;
        bool fading;
        const int Segments = 32;

        void Awake()
        {
            controller = GetComponent<WeaponController>();
            if (TryGetComponent(out LineRenderer line)) line.enabled = false;
        }

        void OnDisable() { if (slash) slash.enabled = false; }

        void OnDestroy() => Release();

        void Release()
        {
            if (slash && slash.sprite) Destroy(slash.sprite);
            if (canvas) Destroy(canvas);
        }

        // 궤적은 시각 효과 전용이며 실제 부채꼴 판정은 SectorAttack에서만 처리한다.
        void LateUpdate()
        {
            float t = controller.Sweep;
            if (t < 1) fading = false;
            else if (!fading) { fadeAt = Time.time; fading = true; }
            float left = fading ? Mathf.Clamp01(1-(Time.time-fadeAt)/fadeSeconds) : 1;
            bool show = showInGame && t > 0 && left>0 && controller.Equipped && controller.Blade;
            if (slash) slash.enabled = show;
            if (show) Draw(controller.Equipped.Reach,Mathf.Clamp01(controller.Curve.Evaluate(t)),left);
        }

        // 무기를 바꾸면 궤적의 크기도 그 무기의 사거리를 따른다.
        void Prepare(int size)
        {
            if (!slash)
            {
                slash = new GameObject("Slash").AddComponent<SpriteRenderer>();
                slash.transform.SetParent(transform,false);
                slash.sharedMaterial = controller.Blade.sharedMaterial;
                slash.sortingLayerID = controller.Blade.sortingLayerID;
                slash.sortingOrder = controller.Blade.sortingOrder-1;
            }
            if (canvas && canvas.width==size) return;
            Release();
            canvas = new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            pixels = new Color32[size*size];
            slash.sprite = Sprite.Create(canvas,new Rect(0,0,size,size),new Vector2(.5f,.5f),Density,0,SpriteMeshType.FullRect);
        }

        // 휘두른 만큼 자라는 초승달. 바깥 날은 희고 안쪽과 꼬리는 푸르다. 끝나면 얇아지며 사라진다.
        void Draw(float range,float progress,float left)
        {
            int size = Mathf.CeilToInt(range*Density)*2+2;
            Prepare(size);
            float arc = controller.Arc*controller.Facing, span = Mathf.Max(1,Mathf.Abs(arc)*2*progress);
            float start = Mathf.Atan2(controller.Heading.y,controller.Heading.x)*Mathf.Rad2Deg+arc, turn = arc>0 ? -1 : 1;
            float outer = range*Density, thick = outer*slashWidth*left;
            for (int y=0;y<size;y++) for (int x=0;x<size;x++)
            {
                pixels[y*size+x] = default;
                float dx = x+.5f-size*.5f, dy = y+.5f-size*.5f, depth = outer-Mathf.Sqrt(dx*dx+dy*dy);
                if (depth<0 || depth>thick) continue;
                float along = Mathf.Repeat((Mathf.Atan2(dy,dx)*Mathf.Rad2Deg-start)*turn,360)/span;
                if (along>1) continue;
                float width = thick*Mathf.Pow(along,.7f)*Mathf.Sqrt(Mathf.Clamp01((1-along)/.22f));
                if (depth>width) continue;
                float inner = depth/width;
                pixels[y*size+x] = along>.42f && inner<.62f ? edge : along>.26f && inner<.82f ? blade : tail;
            }
            canvas.SetPixels32(pixels);
            canvas.Apply(false);
            slash.transform.rotation = Quaternion.identity;
            slash.transform.position = new Vector3(PixelScreen.Snap(transform.position.x),PixelScreen.Snap(transform.position.y),transform.position.z);
        }

        Vector3 Point(WeaponData weapon, Vector2 direction, int i)
        {
            float angle = weapon.angle * (i / (float)Segments - 0.5f);
            return transform.position + Quaternion.Euler(0, 0, angle) * (Vector3)direction * weapon.Reach;
        }

        void OnDrawGizmosSelected()
        {
            var previewWeapon = GetComponent<WeaponController>().PreviewWeapon;
            if (!previewWeapon) return;
            Vector2 direction = Application.isPlaying ? GetComponent<PlayerAim>().Direction : Vector2.right;
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, direction * previewWeapon.Reach);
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
