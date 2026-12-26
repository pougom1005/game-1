using System;
using UnityEngine;

public enum Team { Player, Enemy, Object }

public class Health : MonoBehaviour
{
    public Team Team;
    public float Max = 1, Current = 1;
    public bool Invulnerable;
    public bool Soft; // 투사체가 맞히고 그대로 지나가는 물체(약초)

    /// 받은 피해, 공격이 온 위치, 경직 여부
    public event Action<float, Vector2, bool> Damaged;
    public event Action Died;
    public bool IsDead => Current <= 0;

    public void Setup(Team team, float max)
    {
        Team = team;
        Max = Current = max;
    }

    /// 플레이어의 공격은 적과 부술 수 있는 물체에, 적의 공격은 플레이어에게만 닿는다.
    public bool HitBy(Team attacker) => !IsDead && (attacker == Team.Player ? Team != Team.Player : Team == Team.Player);

    public bool Take(float amount, Vector2 from, bool critical = false, bool stagger = true, Color? color = null)
    {
        if (IsDead || Invulnerable) return false;
        if (Team == Team.Object) Sound.Play("wood", transform.position);
        if (Team == Team.Object) amount = 1; // 물체는 정해진 횟수만큼 쳐야 부서진다.
        else
            GameHud.Popup(transform.position + Vector3.up, Mathf.CeilToInt(amount).ToString(),
                color ?? (Team == Team.Player ? new Color(1, .35f, .35f) : critical ? new Color(1, .8f, .2f) : Color.white), critical);
        Current = Mathf.Max(0, Current - amount);
        Damaged?.Invoke(amount, from, stagger);
        if (IsDead) Died?.Invoke();
        return true;
    }

    public void Heal(float amount, bool show = true)
    {
        if (IsDead || amount <= 0) return;
        Current = Mathf.Min(Max, Current + amount);
        if (show) GameHud.Popup(transform.position + Vector3.up, "+" + Mathf.CeilToInt(amount), new Color(.4f, 1, .5f));
    }
}
