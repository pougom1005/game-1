using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 사슬에서 떨어지는 마법 파편 하나. 예고 그림과 피해 판정이 같은 EnemyStrike를 쓴다.
    // 만든 보스가 쓰러지면 피해를 주지 않고 바로 사라진다.
    [DefaultExecutionOrder(46)]
    public sealed class FallingShard : MonoBehaviour
    {
        const float FallSeconds=.3f,FallHeight=9,FadeSeconds=.22f;
        EnemyController owner;
        FenrirBoss boss;
        EnemyAttack attack;
        Health target;
        EnemyStrike strike;
        SpriteRenderer area,fill,edge,piece,wave;
        float born,landed=-1;
        public EnemyStrike Strike => strike;
        public bool Landed => landed>=0;

        internal static FallingShard Drop(EnemyController owner,FenrirBoss boss,Health target,Vector2 at)
        {
            var shard=new GameObject("Seal shard").AddComponent<FallingShard>();
            shard.transform.SetParent(owner.transform.parent,true);
            shard.transform.position=at;
            shard.owner=owner;
            shard.boss=boss;
            shard.attack=owner.GetComponent<EnemyAttack>();
            shard.target=target;
            shard.strike=owner.Data.Fit(owner.Data.fenrir.shard);
            shard.born=Time.time;
            var body=owner.GetComponentInChildren<SpriteRenderer>();
            shard.area=shard.Part(body,EnemyAttackView.Shapes.Area(shard.strike));
            shard.fill=shard.Part(body,shard.area.sprite);
            shard.edge=shard.Part(body,EnemyAttackView.Shapes.Edge(shard.strike));
            shard.wave=shard.Part(body,EnemyAttackView.Shapes.Swing(shard.strike));
            shard.piece=shard.Part(body,owner.Data.fenrir.shardSprite);
            shard.LateUpdate();
            return shard;
        }

        SpriteRenderer Part(SpriteRenderer body,Sprite sprite)
        {
            var part=new GameObject("Part").AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.sharedMaterial=body.sharedMaterial;
            part.sortingLayerID=body.sortingLayerID;
            part.sprite=sprite;
            return part;
        }

        bool Over => !owner || owner.Health.IsDead || Landed && Time.time>=landed+FadeSeconds;

        void FixedUpdate()
        {
            if (Over) { Destroy(gameObject);return; }
            if (Landed || Time.time<born+strike.windup-.0001f) return;
            landed=Time.time;
            attack.Execute(target,owner.Data,strike,transform.position,Vector2.right);
            EnemySparks.Burst(wave,boss.Lift,transform.position,Mathf.Clamp(strike.range,.7f,2),owner.Data.fenrir.sealColor,16);
        }

        void LateUpdate()
        {
            if (!owner || owner.Health.IsDead) { Destroy(gameObject);return; }
            int lift=boss.Lift;
            area.sortingOrder=fill.sortingOrder=-1+lift;
            edge.sortingOrder=wave.sortingOrder=5+lift;
            piece.sortingOrder=6+lift;
            float t=Mathf.Clamp01((Time.time-born)/strike.windup);
            area.enabled=fill.enabled=edge.enabled=!Landed;
            EnemyAttackView.Tint(area,fill,edge,t);
            fill.transform.localScale=new Vector3(t,t,1);
            // 파편은 경고가 끝나는 순간에 바닥에 닿는다.
            float left=(born+strike.windup-Time.time)/FallSeconds;
            piece.enabled=!Landed && left<1;
            piece.transform.localPosition=new Vector3(0,Mathf.Max(0,left)*FallHeight+.5f);
            piece.transform.localScale=new Vector3(1,-1,1)*1.6f;
            piece.color=owner.Data.fenrir.sealColor;
            wave.enabled=Landed;
            if (!Landed) return;
            float gone=Mathf.Clamp01((Time.time-landed)/FadeSeconds);
            var color=owner.Data.fenrir.sealColor;
            color.a=1-gone*gone;
            wave.color=color;
            wave.transform.localScale=Vector3.one*Mathf.Lerp(.7f,1,gone);
        }
    }
}
