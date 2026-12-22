using UnityEngine;

namespace DarkFantasy
{
    [RequireComponent(typeof(Health))]
    public class CombatFeedback : MonoBehaviour
    {
        protected Health health;
        [SerializeField] Transform healthAnchor;
        SpriteRenderer visual;
        EnemyAI enemy;
        EnemyController owner;
        Camera view;
        float hitAt = -10;
        string label, damage;
        GUIStyle style;

        protected virtual void Awake()
        {
            health = GetComponent<Health>();
            visual = GetComponentInChildren<SpriteRenderer>();
            enemy = GetComponent<EnemyAI>();
            owner = GetComponent<EnemyController>();
            view = Camera.main;
        }

        protected void OnEnable()
        {
            health.Damaged += OnHit;
            health.Changed += UpdateLabel;
            UpdateLabel(health.Current, health.Maximum);
        }

        protected void OnDisable()
        {
            health.Damaged -= OnHit;
            health.Changed -= UpdateLabel;
        }

        void UpdateLabel(float hp, float max) => label = hp <= 0 ? "DEAD" : $"{hp:0.#} / {max:0.#}";

        protected void OnHit(DamageResult result)
        {
            hitAt = Time.time;
            damage = (result.IsCritical ? "CRIT " : "") + result.FinalDamage.ToString("0.##");
        }

        protected void ResetDisplay() => hitAt = -10;

        protected void Update()
        {
            visual.color = Time.time - hitAt < 0.12f ? new Color(1, .23f, .2f) :
                health.IsDead ? Color.gray :
                health.Effects.Frozen ? Color.cyan :
                enemy && enemy.State == EnemyState.Windup ? new Color(1f, .52f, .09f) : Color.white;
            if (owner && health.IsDead)
            {
                Color tint = visual.color;
                tint.a = owner.Fade;
                visual.color = tint;
            }
        }

        // 테스트 씬 전용 표시. 피해 계산 및 체력 변경은 Health가 담당한다.
        protected void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !view || !visual.isVisible) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            Vector3 p = view.WorldToScreenPoint(healthAnchor ? healthAnchor.position : transform.position + Vector3.up * .83f);
            float y = Screen.height - p.y;
            var old = GUI.color;
            GUI.color = new Color(.07f,.05f,.1f,.95f);
            GUI.DrawTexture(new Rect(p.x-41,y-20,82,22),Texture2D.whiteTexture);
            GUI.color = new Color(.88f,.23f,.21f);
            GUI.DrawTexture(new Rect(p.x-39,y-3,78 * health.Current / health.Maximum,3),Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x-50,y-23,100,20),label,style);
            float elapsed = Time.time - hitAt;
            if (elapsed < .75f)
            {
                GUI.color = new Color(1,.8f,.3f);
                GUI.Label(new Rect(p.x-50,y-44-30*elapsed,100,20),damage,style);
            }
            GUI.color = old;
        }
    }
}
