using UnityEngine;

// Ownership is a small banner; artwork keeps its original colors.
public class OwnershipMarker : MonoBehaviour
{
    private static Sprite banner;
    public int teamId=-2;
    private SpriteRenderer flag;
    public static void Set(GameObject owner,int id)
    {
        var marker=owner.GetComponent<OwnershipMarker>();if(marker==null)marker=owner.AddComponent<OwnershipMarker>();marker.Apply(id);
    }
    private void Apply(int id)
    {
        teamId=id;
        if(banner==null){
            var tex=new Texture2D(12,18,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            for(int x=0;x<12;x++)for(int y=0;y<18;y++)tex.SetPixel(x,y,Color.clear);
            for(int y=0;y<18;y++)tex.SetPixel(1,y,new Color(.28f,.2f,.13f));
            for(int x=2;x<12;x++)for(int y=9;y<17;y++)if(x<10||y>10)tex.SetPixel(x,y,Color.white);
            tex.Apply();banner=Sprite.Create(tex,new Rect(0,0,12,18),new Vector2(.1f,0),20);
        }
        Transform child=transform.Find("Ownership banner");
        if(child==null){var go=new GameObject("Ownership banner",typeof(SpriteRenderer));go.transform.SetParent(transform,false);child=go.transform;child.localPosition=new Vector3(.9f,.7f,-.03f);}
        Vector3 scale=ownerScale();
        bool hero=GetComponent<HeroController>()!=null;
        child.localPosition=new Vector3((hero ? 0.28f : 0.9f)/scale.x,(hero ? 0.15f : 0.7f)/scale.y,-.03f);
        child.localScale=new Vector3(1f/scale.x,1f/scale.y,1);
        flag=child.GetComponent<SpriteRenderer>();flag.sprite=banner;flag.sortingOrder=30;flag.color=TeamColors.Get(id);
    }
    private Vector3 ownerScale(){return new Vector3(Mathf.Max(.001f,transform.lossyScale.x),Mathf.Max(.001f,transform.lossyScale.y),1);}
    private void OnEnable(){if(teamId>=-1)Apply(teamId);}
}
