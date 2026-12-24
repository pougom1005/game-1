using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasy
{
    public sealed class TownSign : RawImage
    {
        Texture2D glyph;

        internal void SetIcon(string symbol)
        {
            string rows=symbol switch
            {
                "gear"=>"000111000/010111010/011111110/111000111/111010111/111000111/011111110/010111010/000111000",
                "bag" =>"001101100/000111000/001111100/000111000/001111100/011101110/011000110/011101110/001111100",
                "flag"=>"010000000/011110010/011111110/011111110/011101110/010000010/010000000/010000000/111000000",
                "up"  =>"000010000/000111000/001111100/011010110/110010011/000111000/000010000/000111000/000010000",
                "pet" =>"001000100/011101110/011101110/001000100/110000011/110111011/001111100/011111110/011101110",
                _     =>"001111100/011000110/010111010/010000011/010001110/011011010/010110010/010000010/011111110"
            };
            glyph=new Texture2D(9,9,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            int x=0,y=8;
            foreach(char p in rows)
            {
                if(p=='/') { x=0; y--; continue; }
                glyph.SetPixel(x++,y,p=='1' ? new Color32(230,222,210,255) : Color.clear);
            }
            glyph.Apply(false,true);
            texture=glyph;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if(glyph) Destroy(glyph);
        }
    }
}
