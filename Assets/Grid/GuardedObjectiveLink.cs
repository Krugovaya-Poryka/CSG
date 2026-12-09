using UnityEngine;

// A gold ground tether makes the guard/object relationship visible from every approach.
public class GuardedObjectiveLink : MonoBehaviour
{
    [SerializeField] private MapObject objective;
    [SerializeField] private LineRenderer tether;
    private static Material material;
    public static void Attach(MapObject target)
    {
        if(target==null || target.guard==null)return;
        var link=target.gameObject.AddComponent<GuardedObjectiveLink>();link.objective=target;
        var child=new GameObject("Guard tether",typeof(LineRenderer));child.transform.SetParent(target.transform,false);
        link.tether=child.GetComponent<LineRenderer>();
        if(material==null)material=new Material(Shader.Find("Sprites/Default"));
        link.tether.sharedMaterial=material;link.tether.positionCount=2;link.tether.useWorldSpace=true;
        link.tether.startWidth=link.tether.endWidth=.055f;
        link.tether.startColor=link.tether.endColor=new Color(1,.75f,.22f,.8f);
        link.tether.sortingOrder=2;link.Refresh();
    }
    private void LateUpdate(){Refresh();}
    private void Refresh()
    {
        if(tether==null)return;
        tether.enabled=objective!=null && objective.IsGuarded;
        if(!tether.enabled)return;
        tether.SetPosition(0,objective.transform.position+new Vector3(0,-.2f,-.01f));
        tether.SetPosition(1,objective.guard.transform.position+new Vector3(0,-.2f,-.01f));
    }
}
