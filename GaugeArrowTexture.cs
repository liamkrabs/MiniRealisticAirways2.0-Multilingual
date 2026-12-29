using UnityEngine;

namespace MiniRealisticAirways;

public static class GaugeArrowTexture
{
	public static Rect rect_;

	public static Texture2D texture_;

	private static Sprite sprite_;
	private static Sprite aircraftChevron;
	private static Texture2D aircraftChevronTexture;

	internal static Sprite AircraftChevron() => aircraftChevron;

	private static void LoadAircraftChevron()
	{
		// Geometry and proportions match the approved square, three-arrow preview.
		const int width = 128, height = 59;
		float slope = AircraftGaugeLayout.ChevronSlope;
		float inner = AircraftGaugeLayout.ChevronInner;
		float span = AircraftGaugeLayout.ChevronHeight;
		var pixels = new Color32[width * height];
		for (int y = 0; y < height; y++)
		for (int x = 0; x < width; x++)
		{
			int coverage = 0;
			for (int sy = 0; sy < 4; sy++)
			for (int sx = 0; sx < 4; sx++)
			{
				float horizontal = Mathf.Abs((x + (sx + .5f) / 4f) / width - .5f);
				float fromTip = (1f - (y + (sy + .5f) / 4f) / height) * span;
				if (fromTip >= horizontal * slope && fromTip <= horizontal * slope + inner &&
					horizontal + fromTip * slope <= .5f + .5f * slope * slope)
					coverage++;
			}
			pixels[y * width + x] = new Color32(255, 255, 255, (byte)(coverage * 255 / 16));
		}
		aircraftChevronTexture = new Texture2D(width, height, TextureFormat.RGBA32, true);
		aircraftChevronTexture.name = "Flight HUD Chevron";
		aircraftChevronTexture.wrapMode = TextureWrapMode.Clamp;
		aircraftChevronTexture.filterMode = FilterMode.Trilinear;
		aircraftChevronTexture.SetPixels32(pixels);
		aircraftChevronTexture.Apply(true, true);
		aircraftChevron = Sprite.Create(aircraftChevronTexture, new Rect(0, 0, width, height),
			new Vector2(.5f, .5f), width, 0u, SpriteMeshType.FullRect);
		aircraftChevron.name = "Flight HUD Chevron";
	}

	public const int HEIGHT = 45;

	public const int WIDTH = 90;

	public const int STROKE = 20;

	private static Texture2D DrawArrow()
	{
		Texture2D texture = new Texture2D(90, 45);
		Color32[] pixels = new Color32[WIDTH * HEIGHT];
		for (int i = 0; i < texture.height; i++)
		{
			for (int j = 0; j < texture.width; j++)
			{
				pixels[i * WIDTH + j] = (j > i && j - STROKE < i) || (-j + WIDTH - STROKE < i && -j + WIDTH - STROKE > i - STROKE) ? (Color32)Animation.gaugeColor : (Color32)Color.clear;
			}
		}
		texture.SetPixels32(pixels);
		texture.Apply();
		return texture;
	}

	public static void PreLoadTexture()
	{
		if (texture_ != null)
		{
			return;
		}
		Plugin.LogDebug("Pre-rendered gauge texture.");
		texture_ = DrawArrow();
		LoadAircraftChevron();
		rect_ = new Rect(0f, 3f, 90f, 30f);
	}

	public static Sprite GetSprite()
	{
		if (texture_ == null)
		{
			return null;
		}
		if (sprite_ == null)
		{
			sprite_ = Sprite.Create(texture_, rect_, Vector2.zero);
			sprite_.name = "MiniRealisticAirways Gauge Arrow";
			sprite_.hideFlags = HideFlags.HideAndDontSave;
		}
		return sprite_;
	}

	public static void DestroyTexture()
	{
		if (aircraftChevron != null) Object.Destroy(aircraftChevron);
		if (aircraftChevronTexture != null) Object.Destroy(aircraftChevronTexture);
		aircraftChevron = null;
		aircraftChevronTexture = null;
		if (texture_ != null || sprite_ != null)
		{
			Plugin.LogDebug("Gauge texture destroyed.");
			if (sprite_ != null)
			{
				Object.Destroy(sprite_);
				sprite_ = null;
			}
			if (texture_ != null)
			{
				Object.Destroy(texture_);
			}
			texture_ = null;
		}
	}
}
