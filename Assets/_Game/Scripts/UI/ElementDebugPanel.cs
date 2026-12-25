using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // ElementTest 전용 도구. 공유 무기 에셋을 변경하지 않는다.
    public sealed class ElementDebugPanel : MonoBehaviour
    {
        public bool HidePanel { get; set; }
        [SerializeField] CharacterStats player;
        [SerializeField] Health[] targets;
        SectorAttack sector;
        WeaponController weapon;
        ElementTag selected;
        int index;
        bool dirty = true, running;
        float nextRefresh;
        readonly GUIContent content = new GUIContent();
        GUIStyle style;
        readonly StringBuilder report = new StringBuilder();
        Health Target => targets[index];

        void Start()
        {
            sector = player.GetComponent<SectorAttack>();
            weapon = player.GetComponent<WeaponController>();
            player.Health.Effects.Changed += Invalidate;
            foreach (var target in targets) target.Effects.Changed += Invalidate;
            Select(ElementTag.NonElemental);
        }

        void OnDestroy()
        {
            if (sector) sector.TestTags = null;
            if (player && player.Health) player.Health.Effects.Changed -= Invalidate;
            foreach (var target in targets)
                if (target && target.Effects) target.Effects.Changed -= Invalidate;
        }

        void Invalidate() => dirty = true;

        public void Select(ElementTag element)
        {
            selected = element;
            sector.TestTags = new TagSet { attackTags = weapon.Equipped.tags.attackTags,
                elementTags = new[] { element } };
            dirty = true;
        }

        public void ApplySelected()
        {
            var data = ElementEffectResolver.Catalog.Find(selected);
            var target = selected == ElementTag.Light ? player.Health : Target;
            if (!data || !target || target.IsDead) return;
            var stats = player.Final;
            var hit = new DamageInfo(player.gameObject, target, Faction.Player, sector.TestTags,
                stats.TotalAttack(weapon.Equipped.attackPower), 1, stats.criticalChance, stats.criticalMultiplier);
            target.Effects.Apply(data, new StatusEffectContext(hit));
        }

        public void ResetEffects()
        {
            player.Health.Effects.Clear();
            foreach (var target in targets)
            {
                if (!target) continue;
                target.Effects.Clear();
                if (target.TryGetComponent(out TrainingDummy dummy)) dummy.ResetHealth();
            }
            dirty = true;
        }

        void NextTarget()
        {
            for (int i = 0; i < targets.Length; i++)
            {
                index = (index + 1) % targets.Length;
                if (Target && !Target.IsDead) break;
            }
            dirty = true;
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.digit0Key.wasPressedThisFrame) Select(ElementTag.NonElemental);
                for (int i = 1; i <= 9; i++)
                    if (keys[(Key)((int)Key.Digit1 + i - 1)].wasPressedThisFrame) Select((ElementTag)i);
                if (keys.tKey.wasPressedThisFrame) NextTarget();
                if (keys.vKey.wasPressedThisFrame) ApplySelected();
                if (keys.rKey.wasPressedThisFrame) ResetEffects();
                if (keys.gKey.wasPressedThisFrame)
                {
                    running = !running;
                    foreach (var target in targets)
                        if (target && !target.IsDead && target.TryGetComponent(out EnemyAI ai)) ai.enabled = running;
                    dirty = true;
                }
            }
            if (!dirty && Time.unscaledTime < nextRefresh) return;
            if (!Target) NextTarget();
            dirty = false;
            nextRefresh = Time.unscaledTime + .2f;
            report.Clear();
            report.AppendLine($"ELEMENT TEST   |   {(int)selected}  {InventoryBagView.ElementName(selected)}");
            report.AppendLine("0 무속성  1 불  2 물  3 얼음  4 번개");
            report.AppendLine("5 바람  6 땅  7 풀  8 빛  9 어둠");
            report.AppendLine("T 대상 변경   V 직접 부여   R 초기화");
            report.AppendLine($"G 고블린 AI  {(running ? "ON" : "OFF")}    좌클릭 무기 공격");
            report.AppendLine($"\n전사 공격력  {player.Final.TotalAttack(weapon.Equipped.attackPower):0.##}");
            Append(player.Health);
            if (Target)
            {
                report.AppendLine($"\n대상 {index+1}   {Target.name}");
                Append(Target);
                report.AppendLine($"반응 반경 (기준 3)   {ElementReactionSystem.ReactionRange(Target,3):0.##}");
            }
            content.text = report.ToString();
        }

        void Append(Health unit)
        {
            report.AppendLine($"방어력 {unit.EffectiveDefense:0.##}   받는 피해 증가 {unit.TotalTakenIncrease:P0}");
            foreach (var item in unit.Effects.Active)
            {
                string time = float.IsInfinity(item.Remaining) ? "∞" : $"{item.Remaining:0.0}s";
                report.Append($"{item.Data.displayName} ×{item.Stacks}   {time}");
                if (item.TickDamage > 0) report.Append($"   {item.TickDamage*(1+item.DamageBonus):0.#} / {item.Interval:0.##}s");
                if (item.Context.FromSpread) report.Append("   확산");
                report.AppendLine();
            }
        }

        Camera view;
        void OnGUI()
        {
            if (HidePanel || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(content.text)) return;
            if (style == null)
            {
                view = Camera.main;
                style = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
                style.font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 15);
            }
            var matrix = GUI.matrix;
            float scale = Mathf.Clamp(Screen.width / 1480f, .65f, 1.3f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float height = style.CalcHeight(content, 336);
            GUI.color = new Color(.04f,.04f,.1f,.92f);
            GUI.DrawTexture(new Rect(14,14,360,height+20),Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(26,24,336,height+5), content, style);
            GUI.matrix = matrix;
            if (Target && view)
            {
                Vector3 p = view.WorldToScreenPoint(Target.transform.position);
                GUI.color = new Color(1,.8f,.25f);
                GUI.DrawTexture(new Rect(p.x-15,Screen.height-p.y+view.pixelHeight*.055f,30,3),Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
