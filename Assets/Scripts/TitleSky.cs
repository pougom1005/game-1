using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class TitleSky : RawImage
{
    RectTransform left, right;
    Texture2D cast;

    protected override void Start()
    {
        base.Start();
        texture = AshPixels.Court();
        cast = AshPixels.Figures(false);
        left = Figure("Wanderer",cast,0);
        right = Figure("Rogue",cast,1);
        Layout();
    }

    RectTransform Figure(string label,Texture2D cast,int index)
    {
        var image = new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RawImage>();
        image.rectTransform.SetParent(transform,false);
        image.raycastTarget = false;
        image.texture = cast;
        image.uvRect = DungeonArt.CastCell(index);
        return image.rectTransform;
    }

    protected override void OnDestroy()
    {
        if (cast) Destroy(cast);
        if (texture) Destroy(texture);
        base.OnDestroy();
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        if (left && right) Layout();
    }

    void Layout()
    {
        var r = rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        float ratio = r.width / r.height / 1.5f;
        float u = Mathf.Min(1,ratio), v = Mathf.Min(1,1/ratio);
        uvRect = new Rect((1-u)/2, .24f*(1-v), u, v);
        float size = Mathf.Clamp((r.width-470)*.46f,0,r.height*.43f);
        left.sizeDelta = right.sizeDelta = Vector2.one*size;
        float x = Mathf.Max(232 + size/2, r.width*.31f);
        float y = -.26f*r.height + size*.44f;
        left.anchoredPosition = new Vector2(-x,y);
        right.anchoredPosition = new Vector2(x,y);
    }
}
