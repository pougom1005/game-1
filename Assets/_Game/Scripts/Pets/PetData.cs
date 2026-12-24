using UnityEngine;

namespace DarkFantasy.Data
{
    // 마을에서 한 마리를 골라 데려가는 펫. 태그는 장착한 아이템처럼 시너지에 더해지고, 펫의 공격에도 그대로 쓰인다.
    [CreateAssetMenu(menuName = "Dark Fantasy/Pet", fileName = "PetData")]
    public sealed class PetData : ItemData
    {
        [Tooltip("저장 기록에 쓰는 고유 ID. 배포한 뒤에는 바꾸지 않는다")]
        public string id;
        [TextArea] public string description;
        public Sprite icon;
        [Tooltip("해금에 드는 다이아. 0이면 처음부터 데려갈 수 있다")]
        [Min(0)] public int unlockPrice;

        [Header("공격 (임시 수치)")]
        [Tooltip("플레이어의 총공격력에 곱하는 값. 0.5 = 50%")]
        [Min(0)] public float attackCoefficient = .5f;
        [Tooltip("공격 간격(초)")]
        [Min(.05f)] public float interval = 1;
        [Tooltip("펫에게서 이 거리 안의 적을 공격한다")]
        [Min(.1f)] public float range = 6;
        [Tooltip("맞은 적에게 속성 상태이상을 걸 확률. 상태이상 데이터의 Chance에 곱한다")]
        [Range(0,1)] public float statusChance = 1;

        [Header("탄환")]
        public Sprite boltSprite;
        public Color boltColor = Color.white;
        [Min(.1f)] public float boltSpeed = 10;

        [Header("따라다니기")]
        [Tooltip("플레이어가 오른쪽을 볼 때 펫의 자리. 왼쪽을 보면 좌우가 바뀐다")]
        public Vector2 followOffset = new(-.8f,.45f);
        [Tooltip("따라붙는 데 걸리는 시간. 작을수록 바짝 따라온다")]
        [Min(.01f)] public float followTime = .22f;
    }
}
