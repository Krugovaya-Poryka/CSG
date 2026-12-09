using UnityEngine;

// Presentation only: use the user's existing imported hero sprite, keeping navigation/collider untouched.
public class HeroMapAppearance : MonoBehaviour
{
    public Sprite heroSprite;
    public void Bind(Sprite sprite,int team)
    {
        heroSprite=sprite;
        var old=GetComponent<SpriteRenderer>();if(old!=null)old.enabled=false;
        Transform child=transform.Find("Hero artwork");
        if(child==null){var go=new GameObject("Hero artwork",typeof(SpriteRenderer));go.transform.SetParent(transform,false);child=go.transform;}
        var renderer=child.GetComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.color=Color.white;renderer.sortingOrder=25;
        Vector2 size=sprite.bounds.size;child.localScale=Vector3.one*Mathf.Min(1.15f/Mathf.Max(.01f,size.x),1.35f/Mathf.Max(.01f,size.y));
        OwnershipMarker.Set(gameObject,team);
    }
    private void OnEnable(){if(heroSprite!=null){var hero=GetComponent<HeroController>();Bind(heroSprite,hero!=null?hero.teamId:-1);}}
}
