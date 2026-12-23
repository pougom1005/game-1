using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarkFantasy
{
    // M 키로 여는 큰 지도. 미니맵과 같은 그래픽과 방문 기록을 쓰고, 이동 조건은 LabyrinthManager가 판단한다.
    public sealed class MapWindow : MonoBehaviour
    {
        LabyrinthManager manager;
        WeaponController weapon;
        RectTransform window, toast;
        HudGraphic map;
        Text hint, notice;
        float noticeUntil;
        public bool Open => window.gameObject.activeSelf;
        public HudGraphic Map => map;
        public string Notice => toast.gameObject.activeSelf ? notice.text : "";

        internal static MapWindow Create(RectTransform root,Font font,LabyrinthManager owner)
        {
            var view=root.gameObject.AddComponent<MapWindow>();
            view.manager=owner;
            view.weapon=owner.player.GetComponent<WeaponController>();
            RectTransform Place(Transform parent,string name,float x,float y,float w,float h)
            {
                var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(parent,false);
                rect.anchoredPosition=new Vector2(x,y);
                rect.sizeDelta=new Vector2(w,h);
                return rect;
            }
            RectTransform Plate(Transform parent,string name,float x,float y,float w,float h,Color color)
            {
                var rect=Place(parent,name,x,y,w,h);
                var image=rect.gameObject.AddComponent<Image>();
                image.color=color;
                image.raycastTarget=false;
                return rect;
            }
            Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color,TextAnchor align)
            {
                var text=Place(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
                text.font=font;
                text.fontSize=size;
                text.fontStyle=FontStyle.Bold;
                text.alignment=align;
                text.color=color;
                text.text=value;
                text.raycastTarget=false;
                return text;
            }
            Color bone=new Color32(253,240,207,255);
            view.window=Plate(root,"Map window",0,0,1240,860,new Color32(151,104,52,255));
            Plate(view.window,"Ink",0,0,1232,852,new Color32(18,16,24,250));
            Label(view.window,"미궁 지도",0,382,700,60,34,bone,TextAnchor.MiddleCenter);
            var area=Place(view.window,"Map",0,22,1160,640);
            view.map=area.gameObject.AddComponent<HudGraphic>();
            view.map.kind=HudGraphic.Kind.Map;
            view.map.full=true;
            view.map.raycastTarget=false;
            void Legend(string title,Color color,float x)
            {
                Plate(view.window,"Swatch",x-78,-330,24,24,color);
                Label(view.window,title,x+42,-330,200,40,21,bone,TextAnchor.MiddleLeft);
            }
            Legend("현재 위치",HudGraphic.CurrentTint,-330);
            Legend("이동 가능",HudGraphic.ReachableTint,-70);
            Legend("미방문 · 이동 불가",HudGraphic.UnknownTint,190);
            view.hint=Label(view.window,"",0,-386,1160,44,23,bone,TextAnchor.MiddleCenter);
            view.window.gameObject.SetActive(false);
            view.toast=Plate(root,"Map notice",0,250,680,62,new Color32(14,11,18,235));
            view.notice=Label(view.toast,"",0,0,670,60,25,bone,TextAnchor.MiddleCenter);
            view.toast.gameObject.SetActive(false);
            return view;
        }

        void Say(string text)
        {
            notice.text=text;
            noticeUntil=Time.unscaledTime+1.6f;
            toast.SetAsLastSibling();
            toast.gameObject.SetActive(true);
        }

        public void Close()
        {
            if(!Open) return;
            window.gameObject.SetActive(false);
            weapon.SuppressUiClick();
        }

        // 공격 입력(실행 순서 120)보다 먼저 호출되어야 지도 클릭이 공격으로 이어지지 않는다.
        internal void Tick(bool blocked)
        {
            if(toast.gameObject.activeSelf && Time.unscaledTime>=noticeUntil) toast.gameObject.SetActive(false);
            var room=manager.Current ? manager.Current.Room : null;
            bool fighting=room!=null && room.State==RoomState.InCombat;
            if(blocked || room==null || fighting) Close();
            var keys=Keyboard.current;
            if(blocked || room==null || keys==null) return;
            if(keys.mKey.wasPressedThisFrame)
            {
                if(Open) { Close(); return; }
                if(!manager.MapReady)
                {
                    if(fighting) Say("전투 중에는 지도를 열 수 없습니다.");
                    return;
                }
                window.SetAsLastSibling();
                window.gameObject.SetActive(true);
            }
            if(!Open) return;
            weapon.SuppressUiClick();
            if(keys.escapeKey.wasPressedThisFrame) { Close(); return; }
            map.CanEnter=manager.CanTeleport;
            map.Refresh(manager.Run.Stage,room);
            map.Track(manager.Body.position-(Vector2)manager.Current.transform.position);
            var mouse=Mouse.current;
            RoomRuntimeData target=null;
            if(mouse!=null && RectTransformUtility.ScreenPointToLocalPointInRectangle(map.rectTransform,mouse.position.ReadValue(),null,out var local))
                target=map.Pick(local);
            map.Hover(target);
            hint.text=target==null ? "방문한 방을 클릭하면 이동합니다.     M · Esc  닫기" : target==room ? "현재 있는 방입니다." :
                target.Visited ? "클릭하면 이 방으로 이동합니다." : "아직 방문하지 않아 이동할 수 없습니다.";
            if(target==null || target==room || mouse.leftButton.wasPressedThisFrame==false) return;
            if(!target.Visited) Say("방문한 방으로만 이동할 수 있습니다.");
            else if(manager.Teleport(target)) Close();
        }
    }
}
