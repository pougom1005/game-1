using System;
using UnityEditor;
using UnityEngine;

namespace DarkFantasy.EditorTools
{
    // Coordinates follow the restored illustration, in pixels from its top left.
    internal sealed class TownPixels
    {
        const string Path="Assets/_Game/Art/TownDistrict.png";
        const float Ppu=35;
        readonly Sprite art;
        readonly Transform root;
        public TownPixels(TownController town)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=Ppu;
            importer.maxTextureSize=2048;
            importer.filterMode=FilterMode.Point;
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

        // Each row gives y, left and right edge. The last row is the depth baseline.
        public void Slice(string name,params int[] rows)
        {
            int left=int.MaxValue,right=0,top=rows[0],bottom=rows[^3];
            for(int i=0;i<rows.Length;i+=3)
            {
                left=Math.Min(left,rows[i+1]);
                right=Math.Max(right,rows[i+2]);
            }
            var slice=new GameObject(name+" foreground").AddComponent<TownOccluder>();
            slice.transform.SetParent(root,false);
            slice.transform.position=At((left+right)*.5f,(top+bottom)*.5f);
            slice.source=art;
            slice.region=new Rect(left,art.rect.height-bottom,right-left,bottom-top);
            slice.outline=new Vector2[rows.Length/3*2];
            for(int i=0;i<rows.Length;i+=3)
            {
                slice.outline[i/3*2]=new(rows[i+1]-left,bottom-rows[i]);
                slice.outline[i/3*2+1]=new(rows[i+2]-left,bottom-rows[i]);
            }
            slice.GetComponent<SpriteRenderer>().sortingOrder=TownController.Depth(At(0,bottom).y);
        }
        public void Prop(string name,int x,int y,int width,int height,int depth)
        {
            int half=width/2;
            Box(name,x-half,y-depth,x+half,y);
            Slice(name,y-height,x-half+2,x+half-2,y-height+5,x-half,x+half,y,x-half,x+half);
        }
        public void House(int l,int t,int r,int b)
        {
            int mid=(l+r)/2;
            Box("House",l+5,b-(b-t)/3,r-5,b);
            Slice("House",t,mid-9,mid+9,t+12,l+15,r-15,(t+b)/2,l,r,b,l+4,r-4);
        }
        public void Tree(int x,int y,int width,int height)
        {
            int d=width/2;
            Box("Tree",x-13,y-16,x+13,y);
            Slice("Tree",y-height,x-d/3,x+d/3,y-height+17,x-d,x+d,y-30,x-d,x+d,y-16,x-13,x+13,y,x-7,x+7);
        }
    }
}
