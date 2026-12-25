using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 전용 보스가 EnemyAI에 무엇을 언제 쓸지 알려 주는 공통 틀과 뛰어오르는 모습.
    // 공격의 순서, 재사용 시간, 판정은 EnemyAI가 맡는다. 이 컴포넌트가 있는 몬스터는 기본 공격 없이 고유 공격만 고른다.
    public abstract class BossPhases : MonoBehaviour
    {
        protected EnemyController owner;
        protected EnemyAI ai;
        protected Health health;
        protected SpriteRenderer body;
        Transform anchor;

        internal abstract float MoveScale { get; }
        protected abstract float LeapHeight { get; }
        protected abstract float DropSeconds { get; }
        // 지금 고를 수 있는 공격인지 확인한다.
        internal abstract bool Allows(EnemyStrike strike);
        // 예약된 체력 패턴을 하나 꺼낸다. index는 재사용 시간을 관리할 고유 공격의 번호이고 없으면 -1이다.
        internal abstract bool Next(out EnemyStrike strike,out int index);
        // 쓰기 직전의 사본을 고친다.
        internal abstract void Tune(EnemyStrike strike);

        protected virtual void Awake()
        {
            owner=GetComponent<EnemyController>();
            ai=GetComponent<EnemyAI>();
            health=GetComponent<Health>();
            body=GetComponentInChildren<SpriteRenderer>();
            anchor=transform.Find("HealthAnchor");
        }

        // 피해도 예고도 없는 포효
        protected static EnemyStrike Roar(string title,float seconds) => new()
        { title=title,shape=StrikeShape.Circle,motion=AttackMotion.Guard,damage=0,windup=seconds,strike=.1f,hitPoint=0,recovery=.3f };

        // ---------------------------------------------------------------- 부하

        readonly List<EnemyController> minions=new();
        public int Minions { get { minions.RemoveAll(m=>!m || m.Health.IsDead);return minions.Count; } }
        protected EnemyController[] Living() { minions.RemoveAll(m=>!m || m.Health.IsDead);return minions.ToArray(); }

        // 보스 둘레에 부하를 부르고 나온 자리를 돌려준다. 능력치는 같은 스테이지의 일반 몬스터와 같다.
        protected List<Vector2> Call(EnemyData minion,int wanted,int most,float distance)
        {
            var spots=new List<Vector2>();
            int count=Mathf.Min(wanted,most-Minions);
            if (!minion || !minion.prefab || count<=0) return spots;
            var room=GetComponentInParent<RoomController>();
            var data=room?room.Minion(minion):minion;
            float turn=Random.value*360;
            for (int i=0;i<count;i++)
            {
                var way=EnemyStrike.Turned(Vector2.right,turn+i*360f/count);
                var unit=Instantiate(data.prefab,transform.position,Quaternion.identity,transform.parent);
                if (unit.Data!=data) unit.ApplyData(data);
                // 벽 너머로 나가지 않게 막힌 곳 앞에서 멈춘 뒤, 몸이 들어가는 바닥으로 맞춘다.
                float far=Mathf.Max(0,EnemyAttack.Reach(transform.position,way,distance*CombatRulesData.Reach)-data.Radius);
                Vector2 spot=unit.GetComponent<EnemyMovement>().Landing((Vector2)transform.position+way*far);
                unit.transform.position=spot;
                if (unit.TryGetComponent<Rigidbody2D>(out var rigid)) rigid.position=spot;
                unit.GetComponent<EnemyAI>().SetTarget(ai.Target);
                SummonPool.Summon(unit,this);
                minions.Add(unit);
                spots.Add(spot);
            }
            return spots;
        }

        protected void Dismiss()
        {
            foreach (var minion in minions) if (minion) minion.Health.Perish();
            minions.Clear();
        }

        protected SpriteRenderer Part(string title,int order,float depth)
        {
            var part=new GameObject(title).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,false);
            part.transform.localPosition=new Vector3(0,0,depth);
            part.sharedMaterial=body.sharedMaterial;
            part.sortingLayerID=body.sortingLayerID;
            part.sortingOrder=order;
            part.enabled=false;
            return part;
        }

        // 뛰어오르고 떨어지는 모습. 실제 위치는 EnemyAI가 착지할 때 한 번만 옮긴다.
        protected void Leap()
        {
            bool jumping=ai.Strike!=null && ai.Strike.step==StrikeStep.Skyfall && ai.State==EnemyState.Windup;
            bool shown=true;
            if (jumping && !ai.Airborne)
            {
                // 앞부분은 웅크린 준비 자세를 그대로 보여 주고 뒷부분에서 솟아오른다.
                float t=Mathf.InverseLerp(ai.Strike.rise*.45f,ai.Strike.rise,ai.Progress);
                body.transform.localPosition+=Vector3.up*(t*t*LeapHeight);
            }
            else if (jumping)
            {
                float left=ai.Remaining/DropSeconds;
                shown=left<1;
                body.transform.position=(Vector3)(ai.Landing+Vector2.up*(left*LeapHeight));
                body.sprite=owner.Data.strikePose?owner.Data.strikePose:owner.Data.sprite;
            }
            body.enabled=shown;
            if (anchor && anchor.gameObject.activeSelf==ai.Airborne) anchor.gameObject.SetActive(!ai.Airborne);
        }
    }
}
