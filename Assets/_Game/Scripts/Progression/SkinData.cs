using UnityEngine;
namespace DarkFantasy.Data
{
    public enum SkinGrade { Normal, Rare, Epic, Legendary, Pass }
    [CreateAssetMenu(menuName="Dark Fantasy/Skin")]
    public sealed class SkinData:ScriptableObject
    {
        public string id, title, condition;
        public ClassData job;
        public SkinGrade grade;
        public Sprite sprite;
        [Tooltip("이 스킨의 이동과 공격 그림. 비워 두면 기본 그림을 쓰는 스킨만 직업의 모션을 쓴다.")] public HeroMotionData motion;
        public RuntimeAnimatorController animationController;
        public GameObject effect;
        public bool Moon => grade is SkinGrade.Epic or SkinGrade.Legendary;
        public int Price => grade==SkinGrade.Pass ? 0 : grade is SkinGrade.Normal or SkinGrade.Epic ? 500 : 1000;
        public string ColorHex => grade switch { SkinGrade.Normal=>"#A4A4A4", SkinGrade.Rare=>"#498FEA",
            SkinGrade.Epic=>"#A46BE5",SkinGrade.Legendary=>"#E9B64B",_=>"#43D9C4" };
    }
}
