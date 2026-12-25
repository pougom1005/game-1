using System;
using UnityEditor;
using UnityEngine;

namespace DarkFantasy.EditorTools
{
    // Coordinates follow the restored illustration, in pixels from its top left.
    internal sealed class TownPixels
    {
        const string Path="Assets/_Game/Art/TownDistrict.png";
        const string PartsPath="Assets/_Game/Art/TownParts.png", LayoutPath="Assets/_Game/Editor/TownLayout.txt";
        const float Ppu=35;
        readonly Texture2D parts;
        readonly Sprite art;
        readonly Transform root;
        public TownPixels(TownController town)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=Ppu;
            importer.maxTextureSize=2048;
            importer.filterMode=FilterMode.Bilinear;
            importer.mipmapEnabled=false;
            importer.isReadable=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.npotScale=TextureImporterNPOTScale.None;
            var settings=new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsOutline=false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var numbers=(TextureImporter)AssetImporter.GetAtPath(PartsPath);
            numbers.textureType=TextureImporterType.Default;
            numbers.sRGBTexture=false;
            numbers.maxTextureSize=2048;
            numbers.filterMode=FilterMode.Point;
            numbers.mipmapEnabled=false;
            numbers.isReadable=true;
            numbers.textureCompression=TextureImporterCompression.Uncompressed;
            numbers.npotScale=TextureImporterNPOTScale.None;
            numbers.SaveAndReimport();
            parts=AssetDatabase.LoadAssetAtPath<Texture2D>(PartsPath);
            art=AssetDatabase.LoadAssetAtPath<Sprite>(Path);
            if(!art || art.rect.width!=1671 || art.rect.height!=941) throw new Exception("Town artwork dimensions changed");
            root=new GameObject("Town District").transform;
            root.SetParent(town.transform,false);
            town.district=root.gameObject.AddComponent<SpriteRenderer>();
            town.district.sprite=art;
            town.district.sortingOrder=-5000;
        }

        public Vector3 At(float x,float y)=>new((x-art.rect.width/2)/Ppu,(art.rect.height/2-y)/Ppu,0);
        public void Box(string name,int left,int top,int right,int bottom)
        {
            var box=new GameObject(name).AddComponent<BoxCollider2D>();
            box.transform.SetParent(root,false);
            box.transform.position=At((left+right)*.5f,(top+bottom)*.5f);
            box.size=new Vector2(right-left,bottom-top)/Ppu;
        }

        // 배치표의 물체마다 앞가림 조각과 발밑의 충돌 상자를 만든다.
        public void Objects()
        {
            foreach(var line in System.IO.File.ReadAllLines(LayoutPath))
            {
                if(line.Length==0 || line[0]=='#') continue;
                var f=line.Split(' ');
                int N(int i)=>int.Parse(f[i],System.Globalization.CultureInfo.InvariantCulture);
                string name=f[0].Replace('_',' ');
                int left=N(2),top=N(3),right=N(4),bottom=N(5),foot=N(6),depth=N(7),center=N(9),width=N(10);
                float part=float.Parse(f[8],System.Globalization.CultureInfo.InvariantCulture);
                // 숲 가장자리의 나무와 바위도 밑동은 막는다.
                if(depth==0 && name is ("Tree" or "Rock" or "Flowers")) { depth=12;part=.4f; }
                if(depth>0)
                {
                    int half=Mathf.Max(6,(int)(width*part/2));
                    Box(name,center-half,foot-depth,center+half,foot);
                }
                var slice=new GameObject(name+" foreground").AddComponent<TownOccluder>();
                slice.transform.SetParent(root,false);
                slice.transform.position=At((left+right)*.5f,(top+bottom)*.5f);
                slice.source=art;
                slice.region=new Rect(left,art.rect.height-bottom,right-left,bottom-top);
                slice.outline=Array.Empty<Vector2>();
                slice.parts=parts;
                slice.part=N(1);
                slice.foot=foot-bottom;
                slice.GetComponent<SpriteRenderer>().sortingOrder=TownController.Depth(At(0,foot).y);
            }
        }
    }
}
