using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // SkillTest 전용. 기존 원소 디버그 키와 겹치지 않는 단축키를 쓴다.
    public sealed class SkillDebugPanel : MonoBehaviour
    {
        [SerializeField] SkillController controller;
        [SerializeField] SkillPool pool;
        [SerializeField] EnemySpawner spawner;
        readonly TagSet example = new TagSet { attackTags = new[] { AttackTag.Melee } };
        readonly string[] cooldown = new string[EquipmentRules.SharedSlotCount];
        int selected;
        bool filter;
        float reduction, refresh;
        GUIStyle body, title;
        string header, rules;

        void OnEnable() => controller.SlotsChanged += Refresh;
        // 6단계의 중복 타이머 실험에만 허용한다. 일반 인벤토리 기본값은 거절이다.
        void Start() => controller.Slots.AllowDuplicates = true;
        void OnDisable() => controller.SlotsChanged -= Refresh;

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                var slots = controller.Slots;
                if (keys.fKey.wasPressedThisFrame) filter = !filter;
                for (int i = 0; i < Mathf.Min(6,pool.Registered.Count); i++)
                {
                    if (!keys[(Key)((int)Key.F1+i)].wasPressedThisFrame) continue;
                    var data = pool.Registered[i];
                    if (!SkillPool.Allowed(data, filter ? example : controller.Stats.Class.excludedSkillTags)) continue;
                    int slot = controller.Equip(data);
                    if (slot >= 0) selected = slot;
                }
                if (keys.leftBracketKey.wasPressedThisFrame) selected = (selected+slots.Capacity-1)%slots.Capacity;
                if (keys.rightBracketKey.wasPressedThisFrame) selected = (selected+1)%slots.Capacity;
                if (keys.backspaceKey.wasPressedThisFrame) controller.Unequip(selected);
                if (keys.hKey.wasPressedThisFrame) { controller.ResetLoadout(); selected = 0; }
                if (keys.qKey.wasPressedThisFrame)
                {
                    if (spawner.IsSpawning) spawner.StopSpawning();
                    else spawner.StartSpawning();
                }
                int step = (keys.equalsKey.wasPressedThisFrame ? 1 : 0) - (keys.minusKey.wasPressedThisFrame ? 1 : 0);
                if (step != 0)
                {
                    reduction = Mathf.Clamp01(reduction + step * .1f);
                    controller.Stats.SetTestCooldownBonus(reduction);
                }
            }
            if (Time.unscaledTime >= refresh) Refresh();
        }

        void Refresh()
        {
            refresh = Time.unscaledTime + .1f;
            var slots = controller.Slots;
            header = $"공용 {slots.Used}/{slots.Capacity}    쿨감 {controller.Stats.Final.cooldownReduction*100:0}%";
            int valid = 0;
            foreach (var data in pool.Registered)
                if (SkillPool.Allowed(data, filter ? example : controller.Stats.Class.excludedSkillTags)) valid++;
            rules = $"F 필터   {(filter ? "근접 제외" : "전사")}   {valid}/{pool.Registered.Count} 후보";
            for (int i = 0; i < slots.Capacity; i++)
            {
                var s = slots[i]?.Skill;
                if (s == null) continue;
                cooldown[i] = s.Remaining > 0 ? $"{s.Remaining:0.0}s" :
                    !s.Ready ? "정지" : s.WaitingForTarget ? "대기" : "준비";
            }
        }

        static void Box(float x,float y,float width,float height, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || header == null) return;
            if (body == null)
            {
                var font = Font.CreateDynamicFontFromOSFont(new[] {"Malgun Gothic","Arial"},16);
                body = new GUIStyle(GUI.skin.label){font=font,fontSize=15,fontStyle=FontStyle.Bold,wordWrap=false};
                title = new GUIStyle(body){fontSize=18};
            }
            var saved = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1450f,Screen.height/780f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width-332*scale,14*scale,0), Quaternion.identity,Vector3.one*scale);
            Box(0,0,318,704,new Color(.045f,.047f,.10f,.95f));
            GUI.Label(new Rect(16,10,290,32),header,title);
            var slots = controller.Slots;
            for (int i = 0; i < slots.Capacity; i++)
            {
                float y = 48 + i*40;
                if (i == selected) Box(7,y,304,38,new Color(.23f,.21f,.32f));
                GUI.Label(new Rect(15,y+5,32,25),(i+1).ToString("00"),body);
                var entry = slots[i];
                if (entry == null) { GUI.Label(new Rect(82,y+5,170,25),"—",body); continue; }
                GUI.Label(new Rect(82,y+1,150,25),entry.Item.displayName,body);
                var s = entry.Skill;
                if (s == null) continue;
                if (s.Data.icon) GUI.DrawTexture(new Rect(45,y+3,30,30),s.Data.icon.texture);
                GUI.Label(new Rect(245,y+1,60,25),cooldown[i],body);
                Box(83,y+27,211,4,new Color(.2f,.21f,.3f));
                Box(83,y+27,211*Mathf.Clamp01(1-s.Remaining/s.FinalCooldown),4,s.Data.tint);
            }
            GUI.Label(new Rect(16,535,300,25),rules,body);
            GUI.Label(new Rect(16,561,300,25),"F1 화염구   F2 서리 칼날   F3 번개",body);
            GUI.Label(new Rect(16,586,300,25),"F4 독구름   F5 회전 참격   F6 수압탄",body);
            GUI.Label(new Rect(16,611,300,25),"[ ] 선택   Backspace 해제   H 초기화",body);
            GUI.Label(new Rect(16,636,300,25),"- / =  감소율 조절     Q 생성기 전환",body);
            GUI.Label(new Rect(16,663,300,25),$"생성기 {(spawner.IsSpawning ? "ON" : "OFF")}    생존 {spawner.AliveCount}    생성 {spawner.Spawned}",body);
            GUI.matrix = saved;
        }
    }
}
