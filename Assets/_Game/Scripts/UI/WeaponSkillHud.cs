using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasy
{
    // 무기 고유 스킬의 아이콘과 남은 재사용 대기시간. 미궁과 마을 HUD가 같은 표시를 쓴다.
    public sealed class WeaponSkillHud : MonoBehaviour
    {
        const float IconSize = 64;
        SkillController skills;
        WeaponController weapon;
        Image icon;
        RectTransform shade;
        Text time;
        public string Status => time.text;

        internal static WeaponSkillHud Create(Transform parent,Font font,SkillController owner,Vector2 anchor,Vector2 position)
        {
            Image Plate(Transform host,string name,float x,float y,float w,float h,Color color)
            {
                var image=new GameObject(name,typeof(RectTransform)).AddComponent<Image>();
                var rect=image.rectTransform;
                rect.SetParent(host,false);
                rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero;
                rect.anchoredPosition=new Vector2(x,y);
                rect.sizeDelta=new Vector2(w,h);
                image.color=color;
                image.raycastTarget=false;
                return image;
            }
            var back=Plate(parent,"Weapon Skill",0,0,224,90,new Color32(14,11,18,248));
            var root=back.rectTransform;
            root.anchorMin=root.anchorMax=root.pivot=anchor;
            root.anchoredPosition=position;
            var hud=root.gameObject.AddComponent<WeaponSkillHud>();
            hud.skills=owner;
            hud.weapon=owner.GetComponent<WeaponController>();
            hud.icon=Plate(root,"Icon",10,13,IconSize,IconSize,Color.white);
            hud.icon.preserveAspect=true;
            hud.shade=Plate(root,"Cooldown shade",10,13,IconSize,IconSize,new Color(0,0,0,.72f)).rectTransform;
            var label=new GameObject("Cooldown",typeof(RectTransform)).AddComponent<Text>();
            label.rectTransform.SetParent(root,false);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=label.rectTransform.pivot=Vector2.zero;
            label.rectTransform.anchoredPosition=new Vector2(78,7);
            label.rectTransform.sizeDelta=new Vector2(142,76);
            label.font=font;
            label.fontSize=20;
            label.fontStyle=FontStyle.Bold;
            label.alignment=TextAnchor.MiddleCenter;
            label.color=new Color32(253,240,207,255);
            label.raycastTarget=false;
            hud.time=label;
            hud.Refresh();
            return hud;
        }

        void LateUpdate() => Refresh();

        void Refresh()
        {
            if(!skills) return;
            var skill=skills.WeaponSkill;
            var gear=weapon ? weapon.Equipped : null;
            icon.sprite=skill!=null && skill.Data.icon ? skill.Data.icon : gear ? gear.icon : null;
            icon.enabled=icon.sprite;
            float left=skill?.Remaining ?? 0;
            // 남은 시간만큼 위에서부터 어둡게 덮는다.
            shade.sizeDelta=new Vector2(IconSize,skill==null ? 0 : IconSize*Mathf.Clamp01(left/Mathf.Max(.01f,skill.FinalCooldown)));
            string text=skill==null ? "고유 스킬\n미지정" : skill.Data.displayName+"\n"+(left>0 ? $"{left:F1}초" : "우클릭");
            if(time.text!=text) time.text=text;
        }
    }
}
