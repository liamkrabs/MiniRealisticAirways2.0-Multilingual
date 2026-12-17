using UnityEngine;
using UnityEngine.UI;

namespace MiniRealisticAirways;

// 圆环与箭头共用透明纹理，旋转时保持同一圆心。
internal sealed class WindArrowVisual : MonoBehaviour
{
	internal const float Frame = 90f;
	private Sprite sprite_;
	internal bool IsCompass => sprite_ != null && image_ != null && image_.sprite == sprite_;
	private Texture2D texture_;
	private Image image_;
	private Sprite originalSprite_;
	private Sprite originalOverrideSprite_;
	private Image.Type originalType_;
	private bool originalMesh_;
	private bool originalAspect_;
	private Quaternion originalRotation_;
	private Vector2 originalSize_, originalPosition_;

	internal static void Apply(Image image)
	{
		if (image == null) return;
		WindArrowVisual visual = image.GetComponent<WindArrowVisual>();
		if (visual == null) visual = image.gameObject.AddComponent<WindArrowVisual>();
		visual.Initialize(image);
	}

	private void Initialize(Image image)
	{
		if (sprite_ != null) return;
		image_ = image;
		originalSprite_ = image.sprite;
		originalOverrideSprite_ = image.overrideSprite;
		originalType_ = image.type;
		originalMesh_ = image.useSpriteMesh;
		originalAspect_ = image.preserveAspect;
		originalRotation_ = image.rectTransform.localRotation;
		originalSize_ = image.rectTransform.sizeDelta;
		originalPosition_ = image.rectTransform.anchoredPosition;
		// Keep the whole padded square. A tight mesh would clip the ring at the back of the arrow.
		texture_ = new Texture2D(WindArrowShape.Width, WindArrowShape.Height, TextureFormat.RGBA32, true);
		texture_.name = "真实空管风向圆标";
		texture_.hideFlags = HideFlags.HideAndDontSave;
		Color32[] pixels = new Color32[WindArrowShape.Width * WindArrowShape.Height];
		for (int y = 0; y < WindArrowShape.Height; y++)
		for (int x = 0; x < WindArrowShape.Width; x++)
			pixels[y * WindArrowShape.Width + x] = new Color32(255, 255, 255, WindArrowShape.Coverage(x, y));
		texture_.wrapMode = TextureWrapMode.Clamp;
		texture_.filterMode = FilterMode.Trilinear;
		texture_.SetPixels32(pixels);
		texture_.Apply(true, true);
		sprite_ = Sprite.Create(texture_, new Rect(0, 0, WindArrowShape.Width, WindArrowShape.Height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
		sprite_.name = "风向圆标";
		sprite_.hideFlags = HideFlags.HideAndDontSave;
		SetWindEnabled(!Settings.DISABLE_WIND);
	}

	internal void SetWindEnabled(bool enabled)
	{
		if (image_ == null || sprite_ == null) return;
		if (enabled)
		{
			image_.rectTransform.sizeDelta = Vector2.one * Frame;
			image_.rectTransform.anchoredPosition = new Vector2(90f,-82f);
			image_.overrideSprite = null;
			image_.sprite = sprite_;
			image_.type = Image.Type.Simple;
			image_.useSpriteMesh = false;
			image_.preserveAspect = true;
		}
		else if (image_.sprite == sprite_)
		{
			image_.sprite = originalSprite_;
			image_.overrideSprite = originalOverrideSprite_;
			image_.type = originalType_;
			image_.useSpriteMesh = originalMesh_;
			image_.preserveAspect = originalAspect_;
			image_.rectTransform.localRotation = originalRotation_;
			image_.rectTransform.sizeDelta = originalSize_;
			image_.rectTransform.anchoredPosition = originalPosition_;
		}
	}

	// windFromDegrees 使用游戏航向（北为零，顺时针）；尖头表示空气流去的方向。
	internal static bool SetWindDirection(Image image, Camera mapCamera, float windFromDegrees)
	{
		if (image == null || mapCamera == null) return false;
		RectTransform rect = image.rectTransform;
		RectTransform parent = rect.parent as RectTransform;
		if (parent == null) return false;
		Canvas canvas = image.canvas;
		Camera uiCamera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay
			? null : canvas.worldCamera;
		Vector3 worldFlow = Quaternion.AngleAxis(windFromDegrees, Vector3.back) * Vector3.down;
		Vector3 origin = mapCamera.transform.position + mapCamera.transform.forward * 10f;
		Vector2 flow = (Vector2)(mapCamera.WorldToScreenPoint(origin + worldFlow) - mapCamera.WorldToScreenPoint(origin));
		if (flow.sqrMagnitude < 0.0001f) return false;
		Vector2 center = RectTransformUtility.WorldToScreenPoint(uiCamera, rect.position);
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, center, uiCamera, out Vector2 a)
			|| !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, center + flow.normalized * 100f, uiCamera, out Vector2 b)) return false;
		Vector2 direction = b - a;
		if (direction.sqrMagnitude < 0.0001f || Mathf.Abs(rect.localScale.x) < 0.0001f) return false;
		// 纹理尖头向左；负缩放会翻转尖头，必须一起计入。
		float tipAngle = rect.localScale.x < 0f ? 0f : 180f;
		Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - tipAngle);
		if (rect.localRotation != rotation) rect.localRotation = rotation;
		return true;
	}

	private void OnDestroy()
	{
		SetWindEnabled(false);
		if (sprite_ != null) Object.Destroy(sprite_);
		if (texture_ != null) Object.Destroy(texture_);
	}
}
