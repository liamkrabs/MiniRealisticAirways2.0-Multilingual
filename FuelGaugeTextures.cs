using System.Collections.Generic;
using UnityEngine;

namespace MiniRealisticAirways;

// The icon is a mesh. All 101 levels share the same two flat colour bands.
// Sliding the sprite's window through that palette changes only the fill line.
public static class FuelGaugeTextures
{
    public const int SIZE = 35;
    public const int REFRESH_GRADIENT = 100;
    public static Rect rect_;
    // Preserve the list used by existing gauges, with one shared texture owner.
    public static List<Texture2D> fuelTextures_;
    private const int Side = FuelIconRasterizer.Side;
    private static Texture2D palette;
    private static Sprite[] sprites;
    private static Vector2[] vertices;
    private static ushort[] triangles;

    public static void PreLoadTextures()
    {
        if (palette != null && sprites != null) return;
        DestroyTextures();
        var mesh = StatusIconGeometry.Fuel();
        vertices = StatusIconSprite.Vertices(mesh,1);
        triangles = mesh.Indices.ToArray();
        palette = new Texture2D(Side, Side*2, TextureFormat.RGBA32, false)
        {
            name = "MiniRealisticAirways FuelCan palette",
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        palette.LoadRawTextureData(FuelIconRasterizer.CreatePalette());
        palette.Apply(false,true);
        rect_ = new Rect(0,0,Side,Side);
        sprites = new Sprite[REFRESH_GRADIENT+1];
        fuelTextures_ = new List<Texture2D>(sprites.Length);
        for(int i=0;i<sprites.Length;i++) fuelTextures_.Add(palette);
    }

    public static Sprite GetSprite(int percent)
    {
        if (palette == null || sprites == null || percent < 0 || percent > REFRESH_GRADIENT) return null;
        if (sprites[percent] == null)
        {
            Rect sample = rect_;
            sample.y = Side - FuelIconRasterizer.FuelLine(percent);
            sprites[percent] = StatusIconSprite.Create("MiniRealisticAirways Fuel " + percent,
                palette,sample,Vector2.zero,SIZE/100f,vertices,triangles);
        }
        return sprites[percent];
    }

    public static void DestroyTextures()
    {
        if (sprites != null)
            foreach (var sprite in sprites) if (sprite != null) Object.Destroy(sprite);
        if (palette != null) Object.Destroy(palette);
        fuelTextures_?.Clear();
        fuelTextures_ = null;
        sprites = null;
        palette = null;
        vertices = null;
        triangles = null;
    }
}
