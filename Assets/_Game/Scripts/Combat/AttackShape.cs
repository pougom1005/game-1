using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 입력과 공격 간격은 무기 컨트롤러에 두고, 대상 판정 방식만 교체한다.
    public abstract class AttackShape : MonoBehaviour
    {
        public abstract void Strike(Vector2 direction, WeaponData weapon, StatValues stats);
    }
}
