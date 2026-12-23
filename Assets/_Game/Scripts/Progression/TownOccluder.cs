using UnityEngine;

namespace DarkFantasy
{
    // Each strip samples the same texture as the ground. No duplicate texture or hidden terrain is needed.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TownOccluder : MonoBehaviour
    {
        public Sprite source;
        public Rect region;
        public Vector2[] outline;
        Sprite slice;

        void Awake()
        {
            slice=Sprite.Create(source.texture,region,Vector2.one*.5f,source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            slice.name=name;
            var triangles=new ushort[(outline.Length/2-1)*6];
            for(int i=0,j=0;i<outline.Length-2;i+=2)
            {
                triangles[j++]=(ushort)i;
                triangles[j++]=(ushort)(i+1);
                triangles[j++]=(ushort)(i+2);
                triangles[j++]=(ushort)(i+1);
                triangles[j++]=(ushort)(i+3);
                triangles[j++]=(ushort)(i+2);
            }
            slice.OverrideGeometry(outline,triangles);
            GetComponent<SpriteRenderer>().sprite=slice;
        }

        void OnDestroy()
        {
            if(slice) Destroy(slice);
        }
    }
}
