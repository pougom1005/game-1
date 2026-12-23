using System;
using UnityEngine;

namespace DarkFantasy.Data
{
    // 등급 하나의 소환 시간과 연출 구성
    [Serializable]
    public sealed class SummonGrade
    {
        public EnemyGrade grade;
        [Min(.1f)] public float seconds=.5f;
        // 몸 너비에 대한 소환진 너비의 비율
        [Min(.5f)] public float circle=1.4f;
        public Color color=Color.white;
        // 발밑에서 퍼지는 빛의 세기. 0이면 쓰지 않는다.
        [Range(0,1)] public float glow;
        [Range(0,24)] public int smoke=6;
        [Min(.1f)] public float smokeSize=.7f;
        public Color smokeTint=Color.gray;
        public bool pillar, shockwave;
    }

    // Resources/Summon.asset. 등급별 소환 연출 설정
    [CreateAssetMenu(menuName="DarkFantasy/Summon")]
    public sealed class SummonData : ScriptableObject
    {
        public SummonEffect effect;
        public SummonGrade[] grades=Array.Empty<SummonGrade>();
        public static SummonData Load() => Resources.Load<SummonData>("Summon");
        public SummonGrade For(EnemyGrade grade) => Array.Find(grades,g=>g.grade==grade);
    }
}
