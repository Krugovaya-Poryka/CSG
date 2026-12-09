using UnityEngine;

// Reusable ground-only sprite. No collider, raycast target or navigation component.
public class GroundShadow : MonoBehaviour
{
    private static Sprite oval;
    public static void Ensure(SpriteRenderer owner)
    {
        if (owner == null || owner.transform.Find("Ground shadow") != null) return;
        if (oval == null) {
            var texture = new Texture2D(64,32,TextureFormat.RGBA32,false) {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            for(int x=0;x<64;x++)for(int y=0;y<32;y++) {
                float dx=(x-31.5f)/31f,dy=(y-15.5f)/15f;
                float alpha=Mathf.Pow(Mathf.Clamp01((1f-dx*dx-dy*dy)*2.2f),1.4f)*.32f;
                texture.SetPixel(x,y,new Color(.18f,.18f,.18f,alpha));
            }
            texture.Apply();oval=Sprite.Create(texture,new Rect(0,0,64,32),Vector2.one*.5f,64);
        }
        var child = new GameObject("Ground shadow",typeof(SpriteRenderer),typeof(GroundShadow));
        child.transform.SetParent(owner.transform,false);
        child.transform.localPosition = new Vector3(0,owner.sprite!=null?owner.sprite.bounds.min.y+.18f:-.26f,.01f);
        child.transform.localScale = new Vector3((owner.sprite!=null?owner.sprite.bounds.size.x:1f)*1.05f,.48f,1);
        SpriteRenderer renderer=child.GetComponent<SpriteRenderer>(); renderer.sprite=oval;
        renderer.sortingLayerID=owner.sortingLayerID;renderer.sortingOrder=owner.sortingOrder-1;
        renderer.color=Color.white;
    }
}
