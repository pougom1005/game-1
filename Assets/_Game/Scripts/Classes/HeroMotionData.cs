using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 플레이어 몸의 이동과 공격 그림. 무기는 WeaponController가 따로 그리므로 몸 그림에 넣지 않는다.
    // 모든 그림은 오른쪽을 향하고, 서 있는 그림과 발밑의 위치가 같아야 한다.
    [CreateAssetMenu(menuName="Dark Fantasy/Hero motion",fileName="HeroMotion")]
    public sealed class HeroMotionData : ScriptableObject
    {
        // 공격 동작 하나. 움직이면서 공격하면 걸음에 맞는 그림을 쓴다.
        [Serializable] public struct Pose
        {
            [Tooltip("서서 공격할 때")] public Sprite stand;
            [Tooltip("걸으면서 공격할 때. 걷는 그림과 장수와 순서가 같다.")] public Sprite[] walk;
            [Tooltip("서서 공격할 때 그림의 기준점에서 팔을 붙일 어깨까지(픽셀)")] public Vector2 shoulder;
            [Tooltip("걸으면서 공격할 때의 어깨 자리. 걷는 그림과 장수와 순서가 같다.")] public Vector2[] shoulders;
        }
        [Tooltip("서 있는 그림")] public Sprite idle;
        [Header("이동")]
        public Sprite[] walk=Array.Empty<Sprite>();
        [Tooltip("위로 걸을 때의 뒷모습. 걷는 그림과 장수가 같다. 비워 두면 옆모습으로 걷는다.")] public Sprite[] up=Array.Empty<Sprite>();
        [Tooltip("아래로 걸을 때의 앞모습. 걷는 그림과 장수가 같다. 비워 두면 옆모습으로 걷는다.")] public Sprite[] down=Array.Empty<Sprite>();
        [Tooltip("위나 아래로 걷다 멈췄을 때 쓸 그림의 번호"),Min(0)] public int rest=1;
        [Tooltip("걷는 그림마다 몸이 떠오른 높이(픽셀). 손에 든 무기도 같이 움직인다.")] public int[] lift=Array.Empty<int>();
        [Tooltip("걷는 그림을 한 바퀴 돌리는 동안 나아가는 거리"),Min(.1f)] public float stride=2.4f;
        [Tooltip("대시하는 동안의 그림. 비워 두면 걷는 그림을 쓴다.")] public Sprite dash;
        [Header("공격 · 준비, 타격, 마무리")]
        public Pose windup;
        public Pose swing, follow;
        [Tooltip("휘두르기의 뒤쪽 절반에 깊게 내딛는 자세. 비워 두면 타격 자세를 계속 쓴다.")] public Pose impact;
        [Tooltip("칼을 따라 도는 팔. 한 줄에 24방향(오른쪽부터 반시계로 15도씩), 아래로 갈수록 길게 뻗고, 아래쪽 절반은 같은 자세의 주먹만 있다. 공격 그림에는 이 팔이 없어야 한다.")] public Texture2D arm;
        public const int ArmTurns=24, ArmCell=60;
        // 줄마다 어깨에서 쥔 손까지의 거리(픽셀)
        public static readonly int[] ArmReach={11,13,15,17,19,21,23};
        // 앞모습이나 뒷모습 한쪽. 무기를 쥔 팔과 어깨가 그림과 따로 움직인다.
        [Serializable] public struct View
        {
            [Tooltip("무기를 쥔 팔이 없는 그림")] public Sprite[] one;
            [Tooltip("두 팔이 모두 없는 그림. 두 손 무기에 쓴다.")] public Sprite[] none;
            [Tooltip("그림마다 무기를 쥔 쪽의 어깨")] public Vector2[] shoulders;
            [Tooltip("그림마다 반대쪽 어깨")] public Vector2[] others;
            [Tooltip("어깨에서 손잡이까지")] public Vector2 grip, gripTwo;
            [Tooltip("반대쪽 어깨에서 방패 가운데까지")] public Vector2 shield;
            [Tooltip("가로베기 그림. 가로로 서기와 걸음 넷, 세로로 준비, 타격, 깊은 타격, 마무리마다 한 팔 없는 줄과 두 팔 없는 줄")] public Texture2D strikes;
            [Tooltip("가로베기 그림마다 두 어깨의 자리. 자세마다 서기와 걸음 넷 순서다.")] public Vector2[] strikeShoulders, strikeOthers;
        }
        public const int StrikePoses=4;
        // 앞이나 뒤로 벨 때 쓸 그림과 어깨 자리가 다 있는지
        public bool Slashes => arm && Slashing(upView) && Slashing(downView);
        bool Slashing(View view) => view.strikes && view.strikeShoulders?.Length==StrikePoses*(walk.Length+1) && view.strikeOthers?.Length==StrikePoses*(walk.Length+1);
        [Header("무기를 쥔 자세 · 픽셀, 오른쪽을 볼 때")]
        [Tooltip("팔이 없는 서고 걷는 그림")] public Pose carry;
        public Vector2 dashShoulder;
        [Tooltip("어깨에서 손잡이까지")] public Vector2 grip=new(11,-12);
        [Tooltip("방패를 함께 들 때 어깨에서 손잡이까지")] public Vector2 gripShield=new(15,-10);
        [Tooltip("어깨에서 방패 가운데까지")] public Vector2 shield=new(-6,-10);
        [Tooltip("어깨에서 몸에 가린 반대쪽 어깨까지")] public Vector2 farShoulder=new(6,0);
        public View upView, downView;
        [Tooltip("마무리 자세를 유지하는 비율. 그 뒤에는 서거나 걷는 그림으로 돌아간다."),Range(0,1)] public float hold=.6f;

        public bool Valid => idle && walk.Length>0 && Array.TrueForAll(walk,s=>s) && lift.Length==walk.Length &&
            Complete(windup) && Complete(swing) && Complete(follow) &&
            (!arm || (Complete(impact) && Complete(carry) && Jointed(carry) && Matches(up,upView) && Matches(down,downView) && Jointed(windup) && Jointed(swing) && Jointed(impact) && Jointed(follow)));
        static bool Matches(Sprite[] steps,View view) => steps.Length==0 || view.one?.Length==steps.Length && view.none?.Length==steps.Length &&
            view.shoulders?.Length==steps.Length && view.others?.Length==steps.Length && Array.TrueForAll(view.one,s=>s) && Array.TrueForAll(view.none,s=>s);
        bool Jointed(Pose pose) => pose.shoulders!=null && pose.shoulders.Length==walk.Length;
        bool Complete(Pose pose) => pose.stand && pose.walk!=null && pose.walk.Length==walk.Length && Array.TrueForAll(pose.walk,s=>s);
    }
}
