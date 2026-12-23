using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasy
{
    // HUD 한 세트를 만들어 재사용한다. 모든 좌표는 1920×1080 기준이다.
    internal sealed class LabyrinthHudView
    {
        static readonly Vector2 TopLeft = new(0,1), TopRight = new(1,1), Top = new(.5f,1),
            Center = new(.5f,.5f), BottomRight = new(1,0);
        static readonly Color32 Gold = new(243,200,120,255), Bone = new(253,240,207,255),
            Ink = new(14,11,18,248), Bronze = new(163,111,59,255);
        readonly Font font;
        public readonly RectTransform Root, Boss, Wallet, Prompt;
        public readonly Text Title, Stage, Money, Life, BossName, Result, Key;
        public readonly HudGraphic Map, Marker;
        public readonly RectTransform HeroFill, DashFill, BossFill, ExperienceFill;
        public readonly Text Experience;
        public readonly Image AbilityIcon;
        public readonly Text AbilityTime;
        public readonly RectTransform Ability;
#if UNITY_EDITOR
        public readonly Text Diagnostics;
#endif
        public LabyrinthHudView(Transform parent)
        {
            font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},30);
            Root = new GameObject("Labyrinth HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler))
                .GetComponent<RectTransform>();
            Root.SetParent(parent,false);
            var canvas = Root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = Root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var header = Place(Root,"Location",TopLeft,36,-30,360,90);
            Title = Label(header,"Labyrinth",TopLeft,0,0,360,44,32,Bone,TextAnchor.MiddleLeft);
            Icon(header,HudGraphic.Kind.Ornament,TopLeft,1,-54,28);
            Stage = Label(header,"Floor and stage",TopLeft,37,-50,310,34,23,Gold,TextAnchor.MiddleLeft);

            Map = Place(Root,"Minimap",TopRight,-35,-37,348,286).gameObject.AddComponent<HudGraphic>();
            Map.kind = HudGraphic.Kind.Map;
            Map.raycastTarget = false;

            var health = Place(Root,"Player Health",Vector2.zero,36,62,392,66);
            HeroFill = Gauge(health,338,30,33,18);
            Icon(health,HudGraphic.Kind.Ruby,Vector2.zero,0,3,60);
            Icon(health,HudGraphic.Kind.Ornament,Vector2.zero,356,19,28);
            Life = Label(health,"Health value",Vector2.zero,56,12,288,42,23,Bone,TextAnchor.MiddleCenter);

            var track=Plate(Root,"Run experience",72,58,330,7,Ink);
            ExperienceFill=Plate(track,"Progress",1,1,328,5,new Color32(221,177,82,255));
            var dash=Plate(Root,"Dash",72,15,110,6,Ink);
            DashFill=Plate(dash,"Charge",1,1,108,4,new Color32(109,213,197,255));
            Experience=Label(Root,"Run level",Vector2.zero,72,23,358,33,19,Bone,TextAnchor.MiddleLeft);
            Ability=Place(Root,"Weapon Skill",new Vector2(.5f,0),0,24,194,90);
            Plate(Ability,"Steel",0,0,194,90,Ink);
            AbilityIcon=Place(Ability,"Icon",Vector2.zero,10,13,64,64).gameObject.AddComponent<Image>();
            AbilityIcon.preserveAspect=true;
            AbilityIcon.raycastTarget=false;
            AbilityTime=Label(Ability,"Cooldown",Vector2.zero,76,9,114,72,21,Bone,TextAnchor.MiddleCenter);
            Label(Root,"Return",BottomRight,-36,106,240,42,21,Bone,TextAnchor.MiddleRight).text="[R] 중도 귀환";

            Wallet = Place(Root,"Gold",BottomRight,-43,40,240,48);
            Icon(Wallet,HudGraphic.Kind.Coin,BottomRight,0,2,44);
            Money = Label(Wallet,"Amount",BottomRight,-55,0,185,48,30,Gold,TextAnchor.MiddleRight);

            Boss = Place(Root,"Boss",Top,0,-24,524,84);
            BossName = Label(Boss,"Name",Top,0,0,524,42,28,Bone,TextAnchor.MiddleCenter);
            BossFill = Gauge(Boss,482,24,21,13);
            Icon(Boss,HudGraphic.Kind.Ornament,Vector2.zero,6,11,28);
            Icon(Boss,HudGraphic.Kind.Ornament,Vector2.zero,490,11,28);
            Boss.gameObject.SetActive(false);

            Marker = Icon(Root,HudGraphic.Kind.Interaction,Center,0,0,36);
            Marker.gameObject.SetActive(false);
            Prompt = Place(Root,"Interact",Center,0,0,56,44);
            Plate(Prompt,"Rim",0,0,56,44,Bronze);
            Plate(Prompt,"Keycap",3,3,50,38,Ink);
            Key = Label(Prompt,"Key",Center,0,1,50,40,25,Gold,TextAnchor.MiddleCenter);
            Key.text = "E";
            Prompt.gameObject.SetActive(false);
            Result = Label(Root,"Result",Center,0,0,1100,160,42,Gold,TextAnchor.MiddleCenter);
#if UNITY_EDITOR
            Diagnostics = Label(Root,"Editor diagnostics",TopLeft,36,-132,700,210,20,Bone,TextAnchor.UpperLeft);
            Diagnostics.gameObject.SetActive(false);
#endif
        }

        static RectTransform Place(Transform parent,string name,Vector2 anchor,float x,float y,float width,float height)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x,y);
            rect.sizeDelta = new Vector2(width,height);
            return rect;
        }

        static HudGraphic Icon(Transform parent,HudGraphic.Kind kind,Vector2 anchor,float x,float y,float size)
        {
            var rect = Place(parent,kind.ToString(),anchor,x,y,size,size);
            rect.pivot = Center;
            rect.anchoredPosition += (Center-anchor)*size;
            var icon = rect.gameObject.AddComponent<HudGraphic>();
            icon.kind = kind;
            icon.raycastTarget = false;
            return icon;
        }

        Text Label(Transform parent,string name,Vector2 anchor,float x,float y,float w,float h,int size,
            Color32 color,TextAnchor align)
        {
            var text = Place(parent,name,anchor,x,y,w,h).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0,0,0,.95f);
            outline.effectDistance = new Vector2(2,-2);
            return text;
        }

        static RectTransform Plate(Transform parent,string name,float x,float y,float w,float h,Color32 color)
        {
            var rect = Place(parent,name,Vector2.zero,x,y,w,h);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return rect;
        }

        static RectTransform Gauge(Transform parent,float width,float height,float x,float y)
        {
            var frame = Plate(parent,"Frame",x,y,width,height,Ink);
            Plate(frame,"Edge",3,3,width-6,height-6,Bronze);
            Plate(frame,"Empty",5,5,width-10,height-10,new Color32(48,20,29,255));
            var fill = Plate(frame,"Life",6,6,width-12,height-12,new Color32(151,17,39,255));
            Plate(fill,"Light",0,height-15,width-12,3,new Color32(226,54,58,255));
            Plate(fill,"Shade",0,0,width-12,3,new Color32(92,9,28,255));
            return fill;
        }

        public static void Fill(RectTransform bar,float amount)
            => bar.localScale = new Vector3(Mathf.Clamp01(amount),1,1);

        public void Release()
        {
            if (font) Object.Destroy(font);
            if (Root) Object.Destroy(Root.gameObject);
        }
    }
}
