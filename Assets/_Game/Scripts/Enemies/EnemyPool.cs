using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 몬스터의 공격이 끝난 자리에 남는 화염, 독 장판. 플레이어만 다치게 하고 만든 몬스터가 죽으면 함께 사라진다.
    // 지형 효과인 EnvironmentZone과는 별개라서 환경 효과 설정의 영향을 받지 않는다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EnemyPool : MonoBehaviour
    {
        const float Beat=.6f, Grace=.5f;
        static Sprite fillSprite,rimSprite;
        EnemyController owner;
        Health target;
        EnemyStrike strike;
        SpriteRenderer fill,rim;
        Color color;
        float born,next;
        public float Radius => strike.poolRadius;
        public Color RimColor => rim.color;

        internal static EnemyPool Leave(EnemyController owner,Health target,EnemyStrike strike,Vector2 at)
        {
            var pool=new GameObject("Enemy pool").AddComponent<EnemyPool>();
            pool.transform.SetParent(owner.transform.parent,true);
            pool.transform.position=at;
            pool.owner=owner;
            pool.target=target;
            pool.strike=strike;
            pool.color=strike.poolColor.a>0?strike.poolColor:ElementColors.Of(owner.Data.Element);
            pool.born=Time.time;
            // 예고 없이 바로 다치지 않도록 벗어날 시간을 준다.
            pool.next=Time.time+Grace;
            if(!fillSprite) { fillSprite=Draw(false);rimSprite=Draw(true); }
            var body=owner.GetComponentInChildren<SpriteRenderer>();
            // 동굴 바닥(-3)보다 위, 몸보다 아래에 그린다.
            pool.fill=pool.Part(body,fillSprite,-2);
            pool.rim=pool.Part(body,rimSprite,-1);
            pool.LateUpdate();
            return pool;
        }

        SpriteRenderer Part(SpriteRenderer body,Sprite sprite,int order)
        {
            var part=new GameObject("Part").AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.transform.localScale=Vector3.one*(strike.poolRadius/sprite.bounds.extents.x);
            part.sharedMaterial=body.sharedMaterial;
            part.sortingLayerID=body.sortingLayerID;
            part.sortingOrder=order;
            part.sprite=sprite;
            return part;
        }

        bool Over => !owner || owner.Health.IsDead || Time.time>=born+strike.pool;

        void FixedUpdate()
        {
            if(Over) { Destroy(gameObject);return; }
            if(Time.time<next || !target || !target.isActiveAndEnabled || target.IsDead || target.Team!=Faction.Player) return;
            if(((Vector2)(target.transform.position-transform.position)).sqrMagnitude>strike.poolRadius*strike.poolRadius) return;
            next=Time.time+Beat;
            var data=owner.Data;
            target.TakeDamage(new DamageInfo(owner.gameObject,target,Faction.Enemy,data.attackTags,data.attackPower,strike.poolDamage,0,1));
        }

        void LateUpdate()
        {
            float left=Mathf.Clamp01((born+strike.pool-Time.time)/.5f),beat=.5f+.5f*Mathf.Sin(Time.time*6);
            var c=color;
            c.a=Mathf.Lerp(.5f,.7f,beat)*left;
            fill.color=c;
            // 위험한 범위의 가장자리는 다른 공격 예고와 같은 빨간색이다.
            rim.color=new Color(1,.1f,.08f,Mathf.Lerp(.85f,1,beat)*left);
        }

        static Sprite Draw(bool border)
        {
            const int n=40;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float r=new Vector2(x+.5f-n*.5f,y+.5f-n*.5f).magnitude/(n*.5f);
                float a=r>1?0:border?r>.92f?1:0:(x*7+y*13)%11==0?1:(x+y)%2==0?.62f:.48f;
                texture.SetPixel(x,y,new Color(1,1,1,a));
            }
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,n,n),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
