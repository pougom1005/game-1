using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 보스가 부른 어둠. 지형과 몬스터 위를 덮고 플레이어 주위에만 작은 빛을 남긴다.
    // 이 게임의 그림은 조명을 받지 않는 재질이라 Light2D 대신 화면을 덮는 그림을 쓴다.
    // 보스와 따로 존재하므로 보스가 사라진 뒤에도 서서히 밝아지고, 방이 꺼지거나 지워지면 함께 사라진다.
    [DefaultExecutionOrder(60)]
    public sealed class BossDarkness : MonoBehaviour
    {
        const int Pixels=256;
        // 카메라 화면보다 넉넉히 넓은 한 변의 길이
        const float Wide=56;
        EnemyController owner;
        Transform hero;
        FenrirData rules;
        SpriteRenderer cover;
        Texture2D texture;
        // 플레이어의 그림을 어둠과 예고 바닥 위에 한 번 더 그린다. 원래 그림의 순서와 색은 건드리지 않는다.
        readonly System.Collections.Generic.List<(SpriteRenderer source,SpriteRenderer copy)> copies=new();
        // 0은 평소 밝기, 1은 완전히 어두워진 상태
        public float Amount {get;private set;}

        internal static BossDarkness Spread(EnemyController owner,Health target,FenrirData rules)
        {
            var dark=new GameObject("Boss darkness").AddComponent<BossDarkness>();
            dark.transform.SetParent(owner.transform.parent,true);
            dark.owner=owner;
            dark.hero=target.transform;
            dark.rules=rules;
            dark.cover=dark.gameObject.AddComponent<SpriteRenderer>();
            var body=owner.GetComponentInChildren<SpriteRenderer>();
            dark.cover.sharedMaterial=body.sharedMaterial;
            dark.cover.sortingLayerID=body.sortingLayerID;
            dark.cover.sortingOrder=rules.darknessOrder;
            dark.cover.sprite=dark.Draw();
            foreach (var part in target.GetComponentsInChildren<SpriteRenderer>(true))
            {
                var copy=new GameObject("Hero in the dark").AddComponent<SpriteRenderer>();
                copy.transform.SetParent(dark.transform,false);
                copy.sharedMaterial=part.sharedMaterial;
                copy.sortingLayerID=part.sortingLayerID;
                dark.copies.Add((part,copy));
            }
            dark.LateUpdate();
            return dark;
        }

        void LateUpdate()
        {
            bool alive=owner && !owner.Health.IsDead;
            // 처치 직후 보상 창이 게임을 멈춰도 화면은 바로 밝아진다.
            Amount=Mathf.MoveTowards(Amount,alive?1:0,alive?Time.deltaTime/rules.eclipseSeconds:Time.unscaledDeltaTime/rules.restoreSeconds);
            if (!alive && Amount<=0) { Destroy(gameObject);return; }
            if (hero) transform.position=new Vector3(hero.position.x,hero.position.y,0);
            var color=rules.darkness;
            color.a*=Mathf.SmoothStep(0,1,Amount);
            cover.color=color;
            foreach (var (source,copy) in copies)
            {
                copy.enabled=source && source.enabled && source.gameObject.activeInHierarchy;
                if (!copy.enabled) continue;
                copy.sprite=source.sprite;
                copy.flipX=source.flipX;
                copy.flipY=source.flipY;
                copy.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
                copy.transform.localScale=source.transform.lossyScale;
                copy.sortingOrder=rules.darknessOrder+source.sortingOrder;
                var tint=source.color;
                tint.a*=Amount;
                copy.color=tint;
            }
        }

        void OnDestroy()
        {
            if (cover && cover.sprite) Destroy(cover.sprite);
            if (texture) Destroy(texture);
        }

        Sprite Draw()
        {
            texture=new Texture2D(Pixels,Pixels,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[Pixels*Pixels];
            float unit=Wide/Pixels;
            for (int y=0;y<Pixels;y++) for (int x=0;x<Pixels;x++)
            {
                float away=new Vector2(x+.5f-Pixels*.5f,y+.5f-Pixels*.5f).magnitude*unit/rules.lightRadius;
                float shade=Mathf.Lerp(rules.lightShade,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,away)));
                colors[y*Pixels+x]=new Color32(255,255,255,(byte)(255*shade));
            }
            texture.SetPixels32(colors);
            texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,Pixels,Pixels),Vector2.one*.5f,1/unit,0,SpriteMeshType.FullRect);
        }
    }
}
