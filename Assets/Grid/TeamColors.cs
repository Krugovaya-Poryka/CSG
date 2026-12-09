using UnityEngine;

public static class TeamColors
{
    public static Color Get(int id)
    {
        switch (id) {
            case 0: return new Color32(232, 74, 64, 255);
            case 1: return new Color32(68, 137, 241, 255);
            case 2: return new Color32(73, 191, 95, 255);
            case 3: return new Color32(245, 211, 62, 255);
            default: return Color.gray;
        }
    }
    public static void Tint(GameObject obj, int id)
    {
        foreach (SpriteRenderer sprite in obj.GetComponentsInChildren<SpriteRenderer>()) sprite.color = Get(id);
    }
}
