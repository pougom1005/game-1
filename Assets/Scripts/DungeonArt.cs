using UnityEngine;

public static class DungeonArt
{
    public static Rect CastCell(int index) => new Rect(index%3/3f,index<3 ? .5f : 0,1f/3,.5f);

    public static void Actor(int x,int y,int size,int index,Texture2D cast,bool portrait=false)
    {
        if (portrait)
        {
            int step = Mathf.FloorToInt(Time.unscaledTime*3 + index)%4;
            if (step==1) y-=4;
        }
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),cast,CastCell(index));
    }

    public static void Prop(int x,int y,int size,int index,Texture2D props)
    {
        var cell = new Rect(index%3/3f,(2-index/3)/3f,1f/3,1f/3);
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),props,cell);
    }
}
