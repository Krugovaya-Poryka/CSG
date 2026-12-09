using System.Collections.Generic;
using UnityEngine;

// Original code-native pixel icons; no external artwork or import dependencies.
public static class AdventureSprites
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    public static Sprite Get(string key)
    {
        if (cache.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
        var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Color outline = new Color32(38, 28, 41, 255), stone = new Color32(145, 143, 158, 255);
        Color gold = new Color32(239, 190, 72, 255), wood = new Color32(132, 76, 45, 255), blue = new Color32(77, 186, 224, 255);
        for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++) texture.SetPixel(x, y, Color.clear);
        System.Action<int,int,int,int,Color> box = (x,y,w,h,c) => {
            for (int dx = x; dx < x+w; dx++) for (int dy = y; dy < y+h; dy++) texture.SetPixel(dx,dy,c);
        };
        if (key == "mine") {
            box(3,3,26,20,outline); box(5,5,22,16,stone); box(10,4,12,13,outline);
            box(5,20,22,4,wood); box(3,24,26,3,gold); box(7,12,2,8,gold); box(23,12,2,8,gold);
        } else if (key == "guard") {
            box(10,4,13,16,outline); box(12,6,9,14,wood); box(9,20,15,9,outline); box(11,22,11,5,stone);
            box(16,21,6,2,outline); box(5,9,3,18,stone); box(4,22,5,3,gold); box(12,4,3,4,gold); box(19,4,3,4,gold);
        } else if (key == "ArtifactPickup") {
            box(6,4,5,5,outline); box(9,7,4,5,wood); box(8,12,11,3,gold);
            for (int i = 0; i < 12; i++) { box(13+i/2,15+i,4,1,outline); box(14+i/2,15+i,2,1,stone); }
        } else if (key == "TreasureChest") {
            box(4,6,24,19,outline); box(6,8,20,15,wood); box(6,17,20,2,gold);
            box(8,8,3,15,gold); box(21,8,3,15,gold); box(14,14,4,6,gold); box(15,16,2,2,outline);
        } else if (key == "ManaWell") {
            box(4,5,24,12,outline); box(6,7,20,8,stone); box(8,15,16,5,blue);
            box(6,19,3,9,wood); box(23,19,3,9,wood); box(4,27,24,3,gold);
        } else if (key == "Shrine") {
            box(4,4,24,4,outline); box(6,8,20,3,stone); box(8,11,5,12,stone); box(19,11,5,12,stone);
            for (int y = 23; y < 30; y++) box(5+(y-23),y,22-2*(y-23),1,gold);
            box(14,13,4,6,blue);
        } else {
            box(5,7,22,18,outline); box(7,9,9,14,gold); box(17,9,8,14,stone); box(15,8,2,17,wood);
            box(9,18,4,1,wood); box(19,18,4,1,wood); box(9,14,4,1,wood); box(19,14,4,1,wood);
        }
        texture.Apply(); sprite = Sprite.Create(texture, new Rect(0,0,32,32), Vector2.one*.5f, 32);
        sprite.name = key; cache[key] = sprite; return sprite;
    }
}
