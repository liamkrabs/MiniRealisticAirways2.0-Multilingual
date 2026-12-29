using UnityEngine;

namespace MiniRealisticAirways;

internal static class StatusIconSprite
{
    // Keep the existing SpriteRenderer, sorting groups, blink animations,
    // anchor and world dimensions. Outline vertices are transformed by Unity.
    internal static Sprite Solid(string name, StatusIconGeometry geometry, int units, float worldSize,
        Vector2 pivot, Color32 color, out Texture2D paint)
    {
        paint = new Texture2D(2,2,TextureFormat.RGBA32,false) {
            name = name + " tint", hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        paint.SetPixels32(new[]{color,color,color,color});
        paint.Apply(false, true);
        var vertices = Vertices(geometry, 2f/units);
        return Create(name, paint, new Rect(0,0,2,2), pivot, worldSize, vertices, geometry.Indices.ToArray());
    }

    internal static Vector2[] Vertices(StatusIconGeometry geometry, float scale)
    {
        var vertices = new Vector2[geometry.Points.Count];
        for(int i=0;i<vertices.Length;i++)
        {
            var p=geometry.Points[i];
            vertices[i]=new Vector2(p.x*scale,p.y*scale);
        }
        return vertices;
    }

    internal static Sprite Create(string name, Texture2D texture, Rect rect, Vector2 pivot,
        float worldSize, Vector2[] vertices, ushort[] triangles)
    {
        var sprite=Sprite.Create(texture,rect,pivot,rect.height/worldSize,0,SpriteMeshType.FullRect);
        sprite.name=name;
        sprite.hideFlags=HideFlags.HideAndDontSave;
        sprite.OverrideGeometry(vertices,triangles);
        return sprite;
    }
}
