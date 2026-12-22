using UnityEngine;

namespace DarkFantasy
{
    // 보스인 경우에만 기존 전투 표시기에서 생성한다. 방의 활성 상태와 수명을 공유한다.
    public sealed class BossHealthBar
    {
        float displayed = 1;
        public float Displayed => displayed;
        GUIStyle nameStyle;
        Font font;
        readonly string name;

        public BossHealthBar(string displayName) => name = displayName;

        public void Tick(float fraction, float speed)
        {
            displayed = Mathf.Lerp(displayed, fraction, 1-Mathf.Exp(-speed*Time.deltaTime));
            if (Mathf.Abs(displayed-fraction)<.001f) displayed = fraction;
        }

        public void Release()
        {
            if (font) Object.Destroy(font);
        }

        static void Fill(float x,float y,float w,float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }

        public void Draw()
        {
            if (nameStyle == null)
            {
                font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},21);
                nameStyle = new GUIStyle(GUI.skin.label){font=font,fontSize=21,fontStyle=FontStyle.Bold,
                    alignment=TextAnchor.MiddleCenter};
            }
            var old = GUI.matrix;
            var color = GUI.color;
            // 우측 인벤토리까지의 여백 안에서 가운데 정렬한다.
            float scale = Mathf.Min(Screen.width/1580f,Screen.height/870f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width*.5f,14*scale,0),Quaternion.identity,Vector3.one*scale);
            Color edge = new(.06f,.03f,.055f), brass = new(.69f,.49f,.28f);
            Fill(-128,0,256,36,new Color(.05f,.025f,.045f,.9f));
            GUI.color = new Color(1,.85f,.59f);
            GUI.Label(new Rect(-200,0,400,34),name,nameStyle);
            Fill(-202,36,404,26,edge);
            Fill(-198,39,396,20,brass);
            Fill(-196,41,392,16,new Color(.15f,.055f,.075f));
            float width = Mathf.Round(388*displayed);
            Fill(-194,43,width,12,new Color(.54f,.036f,.07f));
            Fill(-194,43,width,3,new Color(.87f,.14f,.13f));
            Fill(-194,52,width,3,new Color(.34f,.012f,.054f));
            for (int i=-1;i<=1;i+=2)
            {
                float x=i*204;
                Fill(x-8,32,16,34,edge);
                Fill(x-13,39,26,20,edge);
                Fill(x-4,36,8,26,brass);
                Fill(x-9,42,18,14,brass);
                Fill(x-5,44,10,10,new Color(.44f,.045f,.075f));
                Fill(x-3,45,4,3,new Color(1,.68f,.34f));
            }
            GUI.color = color;
            GUI.matrix = old;
        }
    }
}
