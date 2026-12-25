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
        // 걷는 방향. 0은 옆, 1은 위, -1은 아래. 멈춰도 마지막으로 걷던 쪽을 본다.
        int look;
        public Sprite Idle => data?data.idle:null;
        public int Frame {get;private set;}=-1;
        // 무기를 쥔 팔과, 두 손 무기를 받치는 반대쪽 팔
        SpriteRenderer arm, farArm;
        // 칼보다 앞에서 손잡이를 감싸는 주먹
        SpriteRenderer fist;
        Vector2 heldGrip, heldShield;
        Sprite[] arms;
        Texture2D armSheet;
        // 아래, 위 순서로 이어 붙인 가로베기 그림
        Sprite[] strikes;

        internal void Wear(SpriteRenderer target,HeroMotionData motion)
        {
            visual=target;
            data=motion && motion.Valid?motion:null;
            if (motion && !data) Debug.LogError("모션 그림이 빠졌습니다: "+motion.name,motion);
            Dress();
            enabled=data;
            step=0;
            look=0;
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

        void Dress()
        {
            Drop();
            var sheet=data?data.arm:null;
            if (sheet==armSheet) return;
            Strip();
            armSheet=sheet;
            if (!sheet) return;
            const int cell=HeroMotionData.ArmCell,turns=HeroMotionData.ArmTurns;
            int rows=HeroMotionData.ArmReach.Length*2;
            arms=new Sprite[turns*rows];
            for (int i=0;i<arms.Length;i++)
                arms[i]=Sprite.Create(sheet,new Rect(i%turns*cell,(rows-1-i/turns)*cell,cell,cell),Vector2.one*.5f,data.idle.pixelsPerUnit,0,SpriteMeshType.FullRect);
            if (data.Slashes)
            {
                int half=HeroMotionData.StrikePoses*2*(data.walk.Length+1);
                strikes=new Sprite[half*2];
                for (int i=0;i<half;i++)
                {
                    strikes[i]=Cut(data.downView.strikes,i);
                    strikes[half+i]=Cut(data.upView.strikes,i);
                }
            }
            if (arm) return;
            arm=Limb("Arm");
            farArm=Limb("Far arm");
            fist=Limb("Fist");
        }

        Sprite Cut(Texture2D sheet,int index)
        {
            var size=data.idle.rect.size;
            int columns=data.walk.Length+1,rows=HeroMotionData.StrikePoses*2;
            return Sprite.Create(sheet,new Rect(index%columns*size.x,(rows-1-index/columns)*size.y,size.x,size.y),data.idle.pivot/size,data.idle.pixelsPerUnit,0,SpriteMeshType.FullRect);
        }

        SpriteRenderer Limb(string title)
        {
            var limb=new GameObject(title).AddComponent<SpriteRenderer>();
            limb.transform.SetParent(visual.transform,false);
            limb.gameObject.layer=visual.gameObject.layer;
            limb.enabled=false;
            return limb;
        }

        void Strip()
        {
            if (arms!=null) foreach (var s in arms) Destroy(s);
            if (strikes!=null) foreach (var s in strikes) Destroy(s);
            arms=strikes=null;
        }

        void OnDestroy() => Strip();

        // 비스듬히 걸을 때 옆모습과 앞뒤 모습이 번갈아 나오지 않게 기준에 여유를 둔다.
        void Look(Vector2 velocity)
        {
            float x=Mathf.Abs(velocity.x),y=Mathf.Abs(velocity.y);
            if (y>x*1.2f) look=velocity.y>0?1:-1;
            else if (y<x*1.05f) look=0;
            else if (look!=0) look=velocity.y>0?1:-1;
            if (Steps.Length!=data.walk.Length) look=0;
        }
        Sprite[] Steps => look>0?data.up:look<0?data.down:data.walk;

        void OnDisable()
        {
            if (weapon && visual) weapon.Tuck(visual,false);
            Drop();
            if (visual && data) visual.sprite=data.idle;
            Frame=-1;
        }


        void LateUpdate()
        {
            if (!data) return;
            // 얼어붙거나 게임이 멈추면 그 순간의 자세로 멈춘다. 무기는 제자리로 돌아가므로 다시 쥐여 준다.
            if (Time.timeScale<=0 || health && health.Effects.Frozen) { if (arms!=null && arm.enabled) Regrip();return; }
            if (health && health.IsDead) { look=0;Show(data.idle,-1);return; }
            var velocity=body?body.linearVelocity:Vector2.zero;
            if (dodge && dodge.IsDodging && data.dash)
            {
                Look(velocity);
                Show(look==0?data.dash:Steps[0],-1);
                if (Mathf.Abs(velocity.x)>.1f && aim) aim.Face(velocity.x<0);
                if (look==0) Side(data.dashShoulder); else Front(0);
                return;
            }
            int frame=-1;
            bool spinning=weapon && weapon.Spinning;
            if (spinning) look=0;
            if (velocity.sqrMagnitude>.09f)
            {
                if (!spinning) Look(velocity);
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
                var heading=weapon.Heading;
                look=strikes==null || Mathf.Abs(heading.y)<=Mathf.Abs(heading.x)*1.2f?0:heading.y>0?1:-1;
                bool deep=data.impact.stand && (weapon.Sweep<1?weapon.Sweep>=.45f:weapon.Settled<data.hold*.35f);
                var pose=weapon.Sweep<0?data.windup:deep?data.impact:weapon.Sweep<1?data.swing:data.follow;
                Show(frame<0?pose.stand:pose.walk[frame],frame);
                if (look!=0 && weapon.Blade) Slash(weapon.Sweep<0?0:deep?2:weapon.Sweep<1?1:3,frame+1);
                else Side(frame<0?pose.shoulder:pose.shoulders[frame]);
                return;
            }
            if (look!=0)
            {
                int still=frame>=0?frame:Mathf.Min(data.rest,Steps.Length-1);
                Show(Steps[still],frame);
                Front(still);
            }
            else if (arms!=null && weapon && weapon.Blade)
            {
                Show(frame<0?data.carry.stand:data.carry.walk[frame],frame);
                Side(frame<0?data.carry.shoulder:data.carry.shoulders[frame]);
            }
            else Show(frame<0?data.idle:data.walk[frame],frame);
            if (arms==null && frame>=0 && weapon) weapon.Carry(data.lift[frame]/data.idle.pixelsPerUnit);
        }

        // 그림의 기준점에서 잰 픽셀 자리를 세계 좌표로 바꾼다. 왼쪽을 보면 좌우를 뒤집는다.
        Vector2 Point(Vector2 pixel)
        {
            if (visual.flipX) pixel.x=-pixel.x;
            return visual.transform.TransformPoint(pixel/data.idle.pixelsPerUnit);
        }

        // 옆모습. 팔이 어깨에서 손잡이까지 이어지고, 휘두르는 동안에는 어깨를 축으로 팔과 칼이 함께 돈다.
        // 칼의 각도와 시간은 무기가 정한 그대로 쓴다.
        void Side(Vector2 joint)
        {
            if (arms==null || !weapon || !weapon.Blade) return;
            float dot=1/data.idle.pixelsPerUnit;
            bool shield=weapon.Offhand;
            Vector2 shoulder=Point(joint),grip=Point(joint+(shield?data.gripShield:data.grip));
            float swing=0,sweep=Mathf.Clamp01(weapon.Sweep);
            if (weapon.Spinning) { swing=1;sweep=.5f; }
            else if (weapon.Striking && weapon.Settled<data.hold) swing=Raise();
            // 휘두르는 가운데에서 가장 멀리 뻗는다.
            var reach=HeroMotionData.ArmReach;
            float far=Mathf.Lerp(reach[2],reach[5],Mathf.Sin(Mathf.PI*sweep));
            grip=Vector2.Lerp(grip,shoulder+weapon.BladeWay*(far*dot),swing);
            weapon.Grip=grip;
            Stretch(arm,shoulder,grip,weapon.Blade.sortingOrder+1,1,false);
            // 두 손 무기는 몸에 가린 반대쪽 팔도 손잡이 끝을 받친다.
            if (weapon.Equipped.twoHanded)
                Stretch(farArm,Point(joint+data.farShoulder),grip-weapon.BladeWay*(4*dot),visual.sortingOrder-1,.62f,false);
            // 방패는 준비할 때 앞으로 내밀고 벨 때는 몸 쪽으로 거둔다.
            if (shield) weapon.Brace(Point(joint+data.shield+Vector2.right*(swing*Mathf.Lerp(3,-4,sweep))));
            Keep();
        }

        // 칼을 치켜들며 어깨로 가져오고, 거두며 들고 다니던 자리로 돌아가는 정도
        float Raise() => weapon.Sweep<0?Mathf.SmoothStep(0,1,weapon.Raised):Mathf.SmoothStep(1,0,weapon.Settled/Mathf.Max(.01f,data.hold));

        // 앞이나 뒤로 벨 때는 허리 높이에서 옆으로 가로지른다. 칼의 진행은 무기의 것을 따르고 그림만 눕힌다.
        void Slash(int pose,int column)
        {
            var view=look>0?data.upView:data.downView;
            bool both=weapon.Equipped.twoHanded;
            int columns=data.walk.Length+1,at=pose*columns+column;
            visual.sprite=strikes[(look>0?strikes.Length/2:0)+(pose*2+(both?1:0))*columns+column];
            Vector2 joint=view.strikeShoulders[at];
            float swing=Raise(),sweep=Mathf.Clamp01(weapon.Sweep);
            float center=Mathf.Atan2(weapon.Heading.y,weapon.Heading.x)*Mathf.Rad2Deg,raw=Mathf.Atan2(weapon.BladeWay.y,weapon.BladeWay.x)*Mathf.Rad2Deg;
            // 좁게 베는 무기도 몸의 한쪽 끝에서 반대쪽 끝까지 가로지른다.
            float wide=Mathf.Max(weapon.Arc,85);
            float goal=weapon.Sweep<0?center+weapon.Facing*wide:weapon.Sweep>=1?center-weapon.Facing*wide:center+Mathf.DeltaAngle(center,raw)*wide/Mathf.Max(1,weapon.Arc);
            float angle=Mathf.LerpAngle(raw,goal,swing)*Mathf.Deg2Rad;
            var way=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*Mathf.Lerp(1,.5f,swing));
            var waist=new Vector2(joint.x*(both?.1f:.4f),joint.y-10);
            float far=both?11:Mathf.Lerp(14,17,Mathf.Sin(Mathf.PI*sweep));
            var grip=Vector2.Lerp(Point(joint+(both?view.gripTwo:view.grip)),Point(waist)+way*(far/data.idle.pixelsPerUnit),swing);
            weapon.Wield(grip,way);
            // 앞으로 벨 때는 칼이 방패 앞을 지나간다.
            if (look<0 && weapon.Offhand)
            {
                weapon.Offhand.sortingOrder=visual.sortingOrder+1;
                weapon.Blade.sortingOrder=visual.sortingOrder+3;
            }
            Hands(view,joint,view.strikeOthers[at],grip,way);
        }

        // 앞모습과 뒷모습. 몸, 팔, 칼, 주먹 순으로 겹쳐 주먹이 손잡이만 감싸게 한다. 뒷모습에서는 모두 몸에 가린다.
        void Front(int frame)
        {
            if (arms==null || !weapon || !weapon.Blade) return;
            var view=look>0?data.upView:data.downView;
            bool both=weapon.Equipped.twoHanded;
            visual.sprite=(both?view.none:view.one)[frame];
            Vector2 joint=view.shoulders[frame],grip=Point(joint+(both?view.gripTwo:view.grip));
            weapon.Grip=grip;
            Hands(view,joint,view.others[frame],grip,weapon.BladeWay);
        }

        void Hands(HeroMotionData.View view,Vector2 joint,Vector2 other,Vector2 grip,Vector2 way)
        {
            Vector2 shoulder=Point(joint);
            int blade=weapon.Blade.sortingOrder;
            Stretch(arm,shoulder,grip,blade-1,1,false);
            Stretch(fist,shoulder,grip,blade+1,1,true);
            if (weapon.Equipped.twoHanded) Stretch(farArm,Point(other),grip-way*(5/data.idle.pixelsPerUnit),blade+1,1,false);
            if (weapon.Offhand) weapon.Brace(Point(other+view.shield));
            Keep();
        }

        void Stretch(SpriteRenderer limb,Vector2 shoulder,Vector2 at,int order,float shade,bool hand)
        {
            var reach=HeroMotionData.ArmReach;
            var way=at-shoulder;
            float length=way.magnitude*data.idle.pixelsPerUnit;
            int row=0;
            for (int i=1;i<reach.Length;i++) if (Mathf.Abs(reach[i]-length)<Mathf.Abs(reach[row]-length)) row=i;
            bool left=visual.flipX;
            if (left) way.x=-way.x;
            const int turns=HeroMotionData.ArmTurns;
            int turn=(Mathf.RoundToInt(Mathf.Atan2(way.y,way.x)*Mathf.Rad2Deg*turns/360)+turns)%turns;
            limb.sprite=arms[((hand?reach.Length:0)+row)*turns+turn];
            limb.flipX=left;
            var tint=visual.color;
            limb.color=new Color(tint.r*shade,tint.g*shade,tint.b*shade,tint.a);
            limb.sharedMaterial=visual.sharedMaterial;
            limb.transform.position=new Vector3(shoulder.x,shoulder.y,visual.transform.position.z);
            limb.sortingLayerID=visual.sortingLayerID;
            limb.sortingOrder=order;
            limb.enabled=visual.enabled;
        }

        void Keep()
        {
            heldGrip=weapon.Grip-(Vector2)transform.position;
            if (weapon.Offhand) heldShield=weapon.Offhand.transform.position-transform.position;
        }

        void Regrip()
        {
            if (!weapon || !weapon.Blade) return;
            weapon.Grip=heldGrip+(Vector2)transform.position;
            if (weapon.Offhand) weapon.Brace(heldShield+(Vector2)transform.position);
        }

        void Drop()
        {
            if (arm) arm.enabled=farArm.enabled=fist.enabled=false;
        }

        void Show(Sprite sprite,int frame)
        {
            Drop();
            if (weapon) weapon.Tuck(visual,look>0);
            visual.sprite=sprite;
            Frame=frame;
        }
    }
}
