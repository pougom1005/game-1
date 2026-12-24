using DarkFantasy.Data;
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
        public HitFlashController flash = new();
        public ImpactEffectController impact = new();
        [SerializeField, Min(.1f)] float bossBarSpeed = 12;
        BossHealthBar boss;
        LabyrinthPanel hud;
        public bool HideOverhead { get; set; }
        public Color BaseTint {get;set;}=Color.white;
        float fraction;
        float hitAt = -10;
        string label, damage;
        // 연속 피해 숫자를 서로 다른 자리에 띄우기 위한 순번
        int shown;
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
            boss?.Release();
            boss = null;
        }

        void UpdateLabel(float hp, float max)
        {
            fraction = max > 0 ? Mathf.Clamp01(hp/max) : 0;
            if (!owner) label = hp <= 0 ? "DEAD" : $"{hp:0.#} / {max:0.#}";
        }

        protected void OnHit(DamageResult result)
        {
            if (result.FinalDamage <= 0) return;
            float since = Time.time - hitAt;
            hitAt = Time.time;
            if (health.Team == Faction.Player)
                damage = (result.IsCritical ? "CRIT " : "") + result.FinalDamage.ToString("0.##");
            else if (DamageNumberData.Load() is { } numbers)
            {
                shown = since < numbers.burst ? shown + 1 : 0;
                DamageNumberPool.Show(healthAnchor ? healthAnchor.position : transform.position + Vector3.up*.83f,
                    result.FinalDamage,result.IsCritical,shown);
            }
            if (result.Info.IsStatusDamage || result.Info.Depth > 0) return;
            flash.Play(result.IsCritical);
            // 몬스터의 공격이 플레이어에게 닿은 순간에도 같은 타격 불꽃을 쓴다.
            if (result.Info.SourceTeam != Faction.Neutral && !result.Info.Environment)
                impact.Play(transform.position,result.IsCritical);
        }

        protected void ResetDisplay()
        {
            hitAt = -10;
            flash.Clear();
            impact.Clear();
        }

        protected void Update()
        {
            if (owner && owner.Data && owner.Data.rank == Data.EnemyRank.Boss && !health.IsDead)
            {
                if (boss == null)
                {
                    boss = new BossHealthBar(owner.Data.displayName);
                    hud = GetComponentInParent<LabyrinthPanel>();
                    if (hud) hud.BindBoss(health,boss,owner.Data.displayName);
                }
                boss.Tick(fraction,bossBarSpeed);
            }
            Color tint = health.IsDead ? Color.gray :
                health.Effects.Frozen ? Color.cyan :
                health.Effects.SlowRate > 0 ? new Color(.7f, .88f, 1) * BaseTint :
                enemy && enemy.State == EnemyState.Windup ? new Color(1f, .86f, .83f) * BaseTint : BaseTint;
            visual.color = flash.Resolve(tint);
            if (owner && owner.Summoning)
            {
                // 어두운 그림자에서 본래 색으로 서서히 드러난다.
                tint = visual.color * Mathf.Lerp(.25f,1,owner.Opacity);
                tint.a = owner.Opacity;
                visual.color = tint;
            }
            if (owner && health.IsDead)
            {
                tint = visual.color;
                tint.a = owner.Fade;
                visual.color = tint;
            }
        }

        // 테스트 씬 전용 표시. 피해 계산 및 체력 변경은 Health가 담당한다.
        protected void OnGUI()
        {
            // 정지 중에는 피해 숫자가 가방 Canvas 위에 겹치지 않도록 한다.
            if (Time.timeScale <= 0f || Event.current.type != EventType.Repaint || !view) return;
            if (boss != null && !hud && !health.IsDead) boss.Draw();
            if (!visual.isVisible) return;
            impact.Draw(view);
            float elapsed = Time.time - hitAt;
            bool number = health.Team == Faction.Player && elapsed < .75f;
            if ((owner || HideOverhead) && !number) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            Vector3 p = view.WorldToScreenPoint(healthAnchor ? healthAnchor.position : transform.position + Vector3.up * .83f);
            float y = Screen.height - p.y;
            var old = GUI.color;
            // 몬스터의 피해 숫자는 DamageNumberPool이 띄운다. 플레이어와 훈련용 더미의 체력 표시를 유지한다.
            if (!owner && !HideOverhead)
            {
                GUI.color = new Color(.07f,.05f,.1f,.95f);
                GUI.DrawTexture(new Rect(p.x-41,y-20,82,22),Texture2D.whiteTexture);
                GUI.color = new Color(.88f,.23f,.21f);
                GUI.DrawTexture(new Rect(p.x-39,y-3,78*fraction,3),Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(p.x-50,y-23,100,20),label,style);
            }
            if (number)
            {
                GUI.color = new Color(1,.8f,.3f);
                GUI.Label(new Rect(p.x-50,y-44-30*elapsed,100,20),damage,style);
            }
            GUI.color = old;
        }
    }
}
