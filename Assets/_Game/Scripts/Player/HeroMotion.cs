using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 이동과 공격 상태를 읽어 몸 그림만 바꾼다. 위치, 충돌, 공격 판정과 시간은 건드리지 않는다.
    // 무기의 자세가 정해진 뒤에 실행한다.
    [DefaultExecutionOrder(125)]
    public sealed class HeroMotion : MonoBehaviour
    {
        HeroMotionData data;
        SpriteRenderer visual;
        Rigidbody2D body;
        PlayerDodge dodge;
        PlayerAim aim;
        WeaponController weapon;
        Health health;
        // 걸음의 진행. 1이면 걷는 그림을 한 바퀴 돌린 것이다.
        float step;
        public Sprite Idle => data?data.idle:null;
        public int Frame {get;private set;}=-1;

        internal void Wear(SpriteRenderer target,HeroMotionData motion)
        {
            visual=target;
            data=motion && motion.Valid?motion:null;
            if (motion && !data) Debug.LogError("모션 그림이 빠졌습니다: "+motion.name,motion);
            enabled=data;
            step=0;
            Frame=-1;
        }

        void Awake()
        {
            body=GetComponent<Rigidbody2D>();
            dodge=GetComponent<PlayerDodge>();
            aim=GetComponent<PlayerAim>();
            weapon=GetComponent<WeaponController>();
            health=GetComponent<Health>();
        }

        void OnDisable()
        {
            if (visual && data) visual.sprite=data.idle;
            Frame=-1;
        }

        void LateUpdate()
        {
            if (!data || Time.timeScale<=0) return;
            // 얼어붙으면 그 순간의 자세로 멈춘다.
            if (health && health.Effects.Frozen) return;
            if (health && health.IsDead) { Show(data.idle,-1);return; }
            var velocity=body?body.linearVelocity:Vector2.zero;
            if (dodge && dodge.IsDodging && data.dash)
            {
                Show(data.dash,-1);
                if (Mathf.Abs(velocity.x)>.1f && aim) aim.Face(velocity.x<0);
                return;
            }
            int frame=-1;
            if (velocity.sqrMagnitude>.09f)
            {
                // 바라보는 쪽과 반대로 걸으면 걸음도 거꾸로 돌린다.
                bool back=Mathf.Abs(velocity.x)>.1f && velocity.x<0!=visual.flipX;
                step=Mathf.Repeat(step+velocity.magnitude*Time.deltaTime/data.stride*(back?-1:1),1);
                frame=Mathf.Min(data.walk.Length-1,(int)(step*data.walk.Length));
            }
            else step=0;
            if (weapon && weapon.Striking && weapon.Settled<data.hold)
            {
                // 휘두르는 동안 몸은 마우스가 아니라 휘두른 방향을 본다.
                if (aim) aim.Face(weapon.Facing<0);
                var pose=weapon.Sweep<0?data.windup:weapon.Sweep<1?data.swing:data.follow;
                Show(frame<0?pose.stand:pose.walk[frame],frame);
                return;
            }
            Show(frame<0?data.idle:data.walk[frame],frame);
            if (frame>=0 && weapon) weapon.Carry(data.lift[frame]/data.idle.pixelsPerUnit);
        }

        void Show(Sprite sprite,int frame)
        {
            visual.sprite=sprite;
            Frame=frame;
        }
    }
}
