using System;
using TMPro;
using UnityEngine;

namespace MiniRealisticAirways;

/// <summary>
/// Owns the aircraft's Mod-created HUD geometry. Text is rendered with one
/// locale Regular face and one size; altitude/speed levels are rendered by
/// shared solid-block sprites so their height never depends on a glyph.
/// The two rows share column anchors. Only the whole table is centered.
/// </summary>
internal sealed class AircraftHudLayoutController : MonoBehaviour
{
	private const float HudFontSize = 2.85f;
	private const float InfinityScale = 1.35f;
	// Thin open strokes look slightly higher than a solid square of the
	// same height. Offsets are local HUD units and zoom with the glyphs.
	private const float InfinityOpticalDrop = .006f;
	private const float BlockOpticalDrop = .0025f;
	private float indicatorY_, altitudeLabelShift_;
	private const float LabelHeight = 2.5f;
	private const float MaxBlockSide = .194f;
	private const float MinGapRatio = .24f;
	private const float DefaultBarWidth = .72f;
	private float blockSide_ = MaxBlockSide, blockGap_;
	private float fuelStart_, weightStart_, fuelLabelShift_, weightLabelShift_;
	private bool alignValues_, rtl_;
	// Fixed local distances keep both rows and all block gaps independent
	// of font size. They scale with the aircraft when zooming the map.
	private const float ColonToBlock = .1055f;
	// At the 1080p reference zoom leave about ten pixels after the third
	// square, or a normal word gap if the translated fuel line is longer.
	private const float BlockToSpeed = .155625f;
	private const float MinValueGap = .095f;
	private const float FirstRowY = -2.0f;
	private const float RowPitch = .4375f;
	private const float TextZ = 5f;
	private const float IndicatorZ = 4.8f;

	private static int lastGeometryDiagnosticRevision_ = -1;

	private Aircraft aircraft_;
	private TMP_Text altitudePrefix_;
	private TMP_Text speedPrefix_;
	private TMP_Text fuelText_;
	private TMP_Text weightText_;
	private SpriteRenderer[] altitudeIndicators_;
	private SpriteRenderer[] speedIndicators_;
	private bool initialized_;
	private bool lastVisible_;
	private AltitudeLevel lastAltitude_;
	private SpeedLevel lastSpeed_;
	private int lastLocaleRevision_ = -1;
	private string lastAltitudePrefix_, lastSpeedPrefix_;

	internal static AircraftHudLayoutController GetOrCreate(Aircraft aircraft)
	{
		if (aircraft == null)
		{
			return null;
		}
		AircraftHudLayoutController controller = aircraft.GetComponent<AircraftHudLayoutController>();
		if (controller == null)
		{
			controller = aircraft.gameObject.AddComponent<AircraftHudLayoutController>();
		}
		return controller;
	}

	internal void Initialize(Aircraft aircraft, TMP_Text altitudePrefix, TMP_Text speedPrefix, TMP_Text fuelText, TMP_Text weightText, AircraftVisualSortingController sorting)
	{
		if (initialized_ || aircraft == null)
		{
			return;
		}
		aircraft_ = aircraft;
		altitudePrefix_ = altitudePrefix;
		speedPrefix_ = speedPrefix;
		fuelText_ = fuelText;
		weightText_ = weightText;
		edgeLabels_ = new[] {altitudePrefix_,speedPrefix_,fuelText_,weightText_};
		ConfigureText(altitudePrefix_);
		ConfigureText(speedPrefix_);
		ConfigureText(fuelText_);
		ConfigureText(weightText_);
		if (altitudePrefix_ != null) altitudePrefix_.OnPreRenderText += AlignAltitude;
		if (fuelText_ != null) fuelText_.OnPreRenderText += AlignFuel;
		if (weightText_ != null) weightText_.OnPreRenderText += AlignWeight;
		CreateIndicators(ref altitudeIndicators_, "AltitudeBlock");
		CreateIndicators(ref speedIndicators_, "SpeedBlock");
		if (sorting != null)
		{
			sorting.RegisterHudIndicatorRenderers(altitudeIndicators_);
			sorting.RegisterHudIndicatorRenderers(speedIndicators_);
		}
		initialized_ = true;
	}

	internal void Refresh(bool visible, AltitudeLevel altitude, SpeedLevel speed)
	{
		if (!initialized_)
		{
			return;
		}
		int localeRevision = ModLocalization.Revision;
		bool layoutChanged = visible != lastVisible_ || localeRevision != lastLocaleRevision_
			|| !string.Equals(altitudePrefix_?.text, lastAltitudePrefix_, StringComparison.Ordinal)
			|| !string.Equals(speedPrefix_?.text, lastSpeedPrefix_, StringComparison.Ordinal);
		if (!layoutChanged && altitude == lastAltitude_ && speed == lastSpeed_) return;
		lastVisible_ = visible;
		lastAltitude_ = altitude;
		lastSpeed_ = speed;
		lastLocaleRevision_ = localeRevision;
		lastAltitudePrefix_ = altitudePrefix_?.text;
		lastSpeedPrefix_ = speedPrefix_?.text;
		UpdateIndicators(altitudeIndicators_, visible ? AltitudeBlockCount(altitude) : 0);
		UpdateIndicators(speedIndicators_, visible ? SpeedBlockCount(speed) : 0);
		if (visible && layoutChanged) LayoutRows();
	}

	// Reserve three blocks and the widest supported fuel value. Both rows
	// keep the same anchors as a flight changes level, weight or fuel.
	private static float SlotWidth(TMP_Text label, string logicalText)
	{
		if (label == null) return 0f;
		string text = ModLocalization.IsRtl ? ArabicTextFormatter.ShapeForFont(logicalText) : logicalText;
		return label.GetPreferredValues(text).x;
	}

	private float WeightWidth(Weight weight, bool valueOnly)
	{
		string name = ModLocalization.GetWeightName(weight);
		return SlotWidth(weightText_, valueOnly ? name : ModLocalization.Format("hud.weight", name));
	}

	private void ConfigureText(TMP_Text label)
	{
		if (label == null)
		{
			return;
		}
		label.fontSize = HudFontSize;
		label.fontStyle = FontStyles.Normal;
		label.fontWeight = FontWeight.Regular;
		label.horizontalAlignment = HorizontalAlignmentOptions.Left;
		label.verticalAlignment = VerticalAlignmentOptions.Middle;
		label.richText = true;
		label.enableAutoSizing = false;
		label.enableWordWrapping = false;
		label.overflowMode = TextOverflowModes.Overflow;
		label.transform.localScale = Vector3.one;
		label.transform.localRotation = Quaternion.identity;
		label.transform.localPosition = new Vector3(label.transform.localPosition.x, label.transform.localPosition.y, TextZ);
		if (label.rectTransform != null)
		{
			label.rectTransform.pivot = new Vector2(0f, 0.5f);
			label.rectTransform.sizeDelta = new Vector2(1f, LabelHeight);
		}
	}

	private void CreateIndicators(ref SpriteRenderer[] indicators, string namePrefix)
	{
		indicators = new SpriteRenderer[3];
		for (int i = 0; i < indicators.Length; i++)
		{
			GameObject indicatorObject = new GameObject(namePrefix + (i + 1));
			indicatorObject.transform.SetParent(aircraft_.transform, worldPositionStays: false);
			indicatorObject.transform.localScale = new Vector3(blockSide_, blockSide_, 1f);
			indicatorObject.transform.localPosition = new Vector3(0f, 0f, IndicatorZ);
			SpriteRenderer renderer = indicatorObject.AddComponent<SpriteRenderer>();
			renderer.sprite = HudIndicatorTexture.GetOrCreate();
			renderer.color = Color.white;
			renderer.enabled = false;
			indicators[i] = renderer;
		}
	}

	private void UpdateIndicators(SpriteRenderer[] indicators, int count)
	{
		if (indicators == null)
		{
			return;
		}
		for (int i = 0; i < indicators.Length; i++)
		{
			SpriteRenderer renderer = indicators[i];
			if (renderer == null)
			{
				continue;
			}
			renderer.enabled = i < count;
		}
	}

	private float layoutHalfWidth_, layoutBottom_;
	private Vector3 labelOffset_;
	private Camera layoutCamera_;
	private Transform transitionBar_;

	// Move the whole annotation, including all six level blocks. Never move
	// the aircraft, its input target or its trajectory. Only the active edge
	// requires transform writes. A lower-edge contact flips both rows above.
	private void LateUpdate()
	{
		if (!initialized_ || !lastVisible_ || aircraft_ == null || layoutHalfWidth_ <= 0) return;
		if (layoutCamera_ == null) layoutCamera_ = Camera.main;
		if (layoutCamera_ == null || !layoutCamera_.orthographic) return;
		var camera = layoutCamera_;
		var rect = camera.pixelRect;
		var center = camera.WorldToScreenPoint(transform.position);
		float pixels = rect.height * Mathf.Abs(transform.lossyScale.x) / (2 * camera.orthographicSize);
		if (center.z <= 0 || pixels < .001f) return;
		float border = layoutHalfWidth_ * pixels + 6;
		if (border >= rect.width * .5f) return;
		float targetX = Mathf.Clamp(center.x, rect.xMin+border, rect.xMax-border);
		// Don't drag distant off-screen aircraft into view.
		if (center.x < rect.xMin - 4 || center.x > rect.xMax + 4 ||
			center.y < rect.yMin - 4 || center.y > rect.yMax + 4) targetX = center.x;
		if (transitionBar_ == null && CorridorForecast.Assigned(aircraft_))
			transitionBar_ = aircraft_.transform.Find("AirCorridorHud/PhaseProgressBG");
		float shiftY = transitionBar_ != null && transitionBar_.gameObject.activeInHierarchy ? -.85f : 0f;
		if (center.y >= rect.yMin-4 && center.y + (layoutBottom_ + shiftY) * pixels < rect.yMin+5)
			shiftY = -layoutBottom_ - FirstRowY;
		var target = new Vector3((targetX-center.x)/pixels, shiftY, 0);
		var delta = target-labelOffset_;
		if (delta.sqrMagnitude < .000001f) return;
		foreach (var label in edgeLabels_)
			if (label != null) label.transform.localPosition += delta;
		foreach (var item in altitudeIndicators_)
			if (item != null) item.transform.localPosition += delta;
		foreach (var item in speedIndicators_)
			if (item != null) item.transform.localPosition += delta;
		labelOffset_ = target;
	}

	private TMP_Text[] edgeLabels_;

	// A full-width colon includes blank advance after the glyph. Use the
	// same visible edge that anchors the blocks to measure the whole group.
	private float PrefixWidth(TMP_Text label, float width, out float leading)
	{
		leading = 0;
		if (label == null || width <= 0f) return width;
		if (ModLocalization.IsRtl) PlaceTextRight(label, 0, 0, width, LabelHeight);
		else PlaceText(label, 0, 0, width, LabelHeight);
		float edge = GetColonEdgeInAircraft(label, ModLocalization.IsRtl, ModLocalization.IsRtl ? -width : width);
		var info = label.textInfo;
		for (int i = 0; i < info.characterCount; ++i)
		{
			int j = rtl_ ? info.characterCount - 1 - i : i;
			ref var glyph = ref info.characterInfo[j];
			if (!glyph.isVisible) continue;
			leading = rtl_ ? glyph.topRight.x : glyph.bottomLeft.x;
			break;
		}
		return Mathf.Abs(edge);
	}

	// TMP's line height includes leading, but a translated prefix may descend
	// below that estimate. Check actual glyphs only when rebuilding the columns.
	private static float RowExtent(TMP_Text label, bool upper)
	{
		if (label == null || string.IsNullOrEmpty(label.text)) return 0f;
		label.ForceMeshUpdate(true, false);
		float extent = 0;
		var info = label.textInfo;
		for (int i = 0; i < info.characterCount; ++i)
		{
			var glyph = info.characterInfo[i];
			if (glyph.isVisible)
				extent = Mathf.Max(extent, upper ? glyph.topRight.y : -glyph.bottomLeft.y);
		}
		return extent;
	}

	// Work in label-local units. A leading 1, a 4 and a percent sign all
	// have different side bearings. Use the visible glyph edges for each run.
	private static bool ValueEdges(TMP_TextInfo text, bool rtl, out int begin, out int end,
		out float left, out float right)
	{
		int colon = -1;
		for (int i = 0; i < text.characterCount; ++i)
		{
			char ch = text.characterInfo[i].character;
			if (ch == ':' || ch == '：') { colon = i; break; }
		}
		begin = rtl ? 0 : colon + 1;
		end = rtl && colon >= 0 ? colon : text.characterCount;
		left = float.PositiveInfinity;
		right = float.NegativeInfinity;
		for (int i = begin; i < end; ++i)
		{
			ref var glyph = ref text.characterInfo[i];
			if (!glyph.isVisible) continue;
			left = Mathf.Min(left, glyph.bottomLeft.x);
			right = Mathf.Max(right, glyph.topRight.x);
		}
		return left < right;
	}

	private static float FullFuelWidth(TMP_Text label, bool rtl)
	{
		if (label == null || label.font == null) return DefaultBarWidth;
		// GetTextInfo lays out a string without drawing it. Restore the live
		// value before TMP uploads its mesh. Only runs on layout changes.
		string shown = label.text;
		try
		{
			string sample = ModLocalization.GetFuelString(100);
			var info = label.GetTextInfo(rtl ? ArabicTextFormatter.ShapeForFont(sample) : sample);
			if (ValueEdges(info, rtl, out _, out _, out float left, out float right))
				return right - left;
		}
		finally { label.text = shown; }
		return DefaultBarWidth;
	}

	// TMP centers a line box. Use the rendered letter bodies instead.
	// Blend the bounds with individual letter centers so a tall accent,
	// ascender or descender does not set the entire row's visual center.
	private static float LetterCenter(TMP_TextInfo text)
	{
		float upper = float.NegativeInfinity, lower = float.PositiveInfinity, sum = 0f;
		int count = 0;
		for (int i = 0; i < text.characterCount; ++i)
		{
			ref var c = ref text.characterInfo[i];
			if (!c.isVisible || !char.IsLetter(c.character)) continue;
			upper = Mathf.Max(upper, c.topRight.y);
			lower = Mathf.Min(lower, c.bottomLeft.y);
			sum += c.topRight.y + c.bottomLeft.y;
			count++;
		}
		return count > 0 ? (upper + lower + sum / count) * .25f : 0f;
	}

	private void AlignAltitude(TMP_TextInfo text)
	{
		if (Mathf.Abs(altitudeLabelShift_) < .00001f) return;
		var offset = new Vector3(0f, altitudeLabelShift_, 0f);
		for (int i = 0; i < text.characterCount; ++i)
			if (text.characterInfo[i].isVisible) ShiftGlyph(text, ref text.characterInfo[i], offset);
	}

	private void AlignFuel(TMP_TextInfo text)
	{
		AlignValue(text, fuelStart_, fuelLabelShift_);
		// Only enlarge the infinity glyph. Keep the start edge and the row's
		// original height, so switching to a percentage never moves the table.
		int index = text.characterCount - 1;
		if (index < 1 || text.characterInfo[index].character != '∞') return;
		ref var symbol = ref text.characterInfo[index];
		if (!symbol.isVisible) return;
		// A fallback face for ∞ can change TMP's vertical centering for
		// the entire line. Match the neighbouring caption's punctuation.
		float dy = 0;
		if (weightText_ != null && ColonCenter(text, out float current) &&
			ColonCenter(weightText_.textInfo, out float peer)) dy = peer - current;
		if (Mathf.Abs(dy) > .00001f)
		{
			var offset = new Vector3(0f, dy, 0f);
			for (int i = 0; i < index; ++i)
				if (text.characterInfo[i].isVisible) ShiftGlyph(text, ref text.characterInfo[i], offset);
		}
		var pivot = new Vector3(symbol.bottomLeft.x, (symbol.topRight.y + symbol.bottomLeft.y) * .5f, 0f);
		var center = new Vector3(pivot.x, LetterCenter(text) - InfinityOpticalDrop, 0f);
		var vertices = text.meshInfo[symbol.materialReferenceIndex].vertices;
		int first = symbol.vertexIndex;
		for (int k = first; k < first + 4; ++k)
			vertices[k] = center + (vertices[k] - pivot) * InfinityScale;
		symbol.bottomLeft = vertices[first];
		symbol.topLeft = vertices[first + 1];
		symbol.topRight = vertices[first + 2];
		symbol.bottomRight = vertices[first + 3];
	}

	private static bool ColonCenter(TMP_TextInfo text, out float y)
	{
		if (text != null)
		{
			for (int i = 0; i < text.characterCount; i++)
			{
				ref var glyph = ref text.characterInfo[i];
				if (!glyph.isVisible || (glyph.character != ':' && glyph.character != '：')) continue;
				y = (glyph.bottomLeft.y + glyph.topRight.y) * .5f;
				return true;
			}
		}
		y = 0;
		return false;
	}

	internal static void ShiftGlyph(TMP_TextInfo text, ref TMP_CharacterInfo c, Vector3 delta)
	{
		var vertices = text.meshInfo[c.materialReferenceIndex].vertices;
		for (int k = c.vertexIndex; k < c.vertexIndex + 4; ++k) vertices[k] += delta;
		c.bottomLeft += delta;
		c.bottomRight += delta;
		c.topLeft += delta;
		c.topRight += delta;
		c.origin += delta.x;
		c.xAdvance += delta.x;
		c.baseLine += delta.y;
		c.ascender += delta.y;
		c.descender += delta.y;
	}

	private void AlignWeight(TMP_TextInfo text) => AlignValue(text, weightStart_, weightLabelShift_);

	// Align the lower prefix to the upper prefix and the value to the
	// first square, independently. TMP calls this only on mesh rebuilds.
	private void AlignValue(TMP_TextInfo text, float anchor, float prefixShift)
	{
		if (!alignValues_ || !ValueEdges(text, rtl_, out int first, out int end, out float left, out float right)) return;
		float valueShift = anchor - (rtl_ ? right : left);
		for (int i = 0; i < text.characterCount; ++i)
		{
			ref var c = ref text.characterInfo[i];
			float shift = i >= first && i < end ? valueShift : prefixShift;
			// Keep the punctuation at its original tab stop. In particular, the
			// full-width colons of equal-length CJK labels should stay aligned.
			if (!c.isVisible || c.character is ':' or '：' || Mathf.Abs(shift) < .00001f) continue;
			ShiftGlyph(text, ref c, new Vector3(shift, 0f, 0f));
		}
	}

	private void LayoutRows()
	{
		labelOffset_ = Vector3.zero;
		alignValues_ = false;
		altitudeLabelShift_ = 0f;
		rtl_ = ModLocalization.IsRtl;
		var alignment = rtl_ ? HorizontalAlignmentOptions.Right : HorizontalAlignmentOptions.Left;
		foreach (var label in edgeLabels_) SetTextAlignment(label, alignment);

		bool chinese = ModLocalization.CurrentLocaleCode is "zh-Hans" or "zh-Hant";
		float bar = FullFuelWidth(fuelText_, rtl_);
		// Reduce the two gaps first. With a narrow numeral font reduce the
		// squares as well, retaining the visible separation of three levels.
		blockSide_ = Mathf.Min(MaxBlockSide, bar / (3f + 2f * MinGapRatio));
		blockGap_ = (bar - 3f * blockSide_) * .5f;
		float altitudeWidth = Measure(altitudePrefix_);
		float speedWidth = Measure(speedPrefix_);
		float direction = rtl_ ? -1f : 1f;
		float altitudeEdge = PrefixWidth(altitudePrefix_, altitudeWidth, out float altitudeLead);
		float speedEdge = PrefixWidth(speedPrefix_, speedWidth, out float speedLead);
		float fuelOffset = altitudeEdge + ColonToBlock;
		float weightOffset = speedEdge + ColonToBlock;
		fuelStart_ = direction * fuelOffset;
		weightStart_ = direction * weightOffset;

		// Chinese uses four two-character captions. Other locales keep the
		// translated label and its value together, including their own spacing.
		float fuelWidth = Mathf.Max(SlotWidth(fuelText_, ModLocalization.GetFuelString(100)),
			Mathf.Max(SlotWidth(fuelText_, ModLocalization.GetFuelString(99)), SlotWidth(fuelText_, ModLocalization.GetFuelString(-1))));
		float weightWidth = Mathf.Max(WeightWidth(Weight.Light, chinese),
			Mathf.Max(WeightWidth(Weight.Medium, chinese), WeightWidth(Weight.Heavy, chinese)));
		if (chinese)
		{
			PrefixWidth(fuelText_, fuelWidth, out float fuelLead);
			PrefixWidth(weightText_, Measure(weightText_), out float weightLead);
			fuelLabelShift_ = altitudeLead - fuelLead;
			weightLabelShift_ = speedLead - weightLead;
			fuelWidth = fuelOffset + bar;
			weightWidth += weightOffset;
		}

		float pitch = Mathf.Max(fuelOffset + bar + BlockToSpeed, fuelWidth + MinValueGap);
		float rightWidth = Mathf.Max(weightOffset + bar, weightWidth);
		float altitudeHeight = LayoutHeight(altitudePrefix_), speedHeight = LayoutHeight(speedPrefix_);
		float fuelHeight = LayoutHeight(fuelText_), weightHeight = LayoutHeight(weightText_);
		// A locale can use different font atlases for two labels. Keep
		// their colons on one baseline, including Russian ВЫС and СКОР.
		if (altitudePrefix_ != null && speedPrefix_ != null &&
			ColonCenter(altitudePrefix_.textInfo, out float altitudeY) &&
			ColonCenter(speedPrefix_.textInfo, out float speedY))
		{
			altitudeLabelShift_ = speedY - altitudeY;
		}
		float axis = speedPrefix_ == null ? 0f : LetterCenter(speedPrefix_.textInfo);
		indicatorY_ = FirstRowY + axis - BlockOpticalDrop;
		float lowerEdge = Mathf.Max(FirstRowY - indicatorY_ + blockSide_ * .5f,
			Mathf.Max(RowExtent(altitudePrefix_, false), RowExtent(speedPrefix_, false)));
		float upperEdge = Mathf.Max(RowExtent(fuelText_, true), RowExtent(weightText_, true));
		float secondRowY = FirstRowY - Mathf.Max(RowPitch, lowerEdge + upperEdge + .025f);
		layoutHalfWidth_ = (pitch + rightWidth) * .5f;
		layoutBottom_ = secondRowY - Mathf.Max(fuelHeight, weightHeight) * .5f;
		float first = -direction * layoutHalfWidth_;
		float second = first + direction * pitch;
		alignValues_ = chinese;
		void Place(TMP_Text label, float x, float y, float width, float height)
		{
			if (rtl_) PlaceTextRight(label, x, y, width, height);
			else PlaceText(label, x, y, width, height);
		}
		Place(altitudePrefix_, first, FirstRowY, altitudeWidth, altitudeHeight);
		Place(speedPrefix_, second, FirstRowY, speedWidth, speedHeight);
		Place(fuelText_, first, secondRowY, fuelWidth, fuelHeight);
		Place(weightText_, second, secondRowY, weightWidth, weightHeight);
		weightText_?.ForceMeshUpdate(true, false);
		fuelText_?.ForceMeshUpdate(true, false);
		PlaceIndicators(altitudeIndicators_, first + fuelStart_, direction);
		PlaceIndicators(speedIndicators_, second + weightStart_, direction);
		LogLayoutGeometry(first + direction * altitudeEdge, second + direction * speedEdge);
	}

	private static void SetTextAlignment(TMP_Text label, HorizontalAlignmentOptions alignment)
	{
		if (label != null)
		{
			label.horizontalAlignment = alignment;
		}
	}

	private void PlaceText(TMP_Text label, float x, float y, float width, float height)
	{
		if (label == null)
		{
			return;
		}
		if (label.rectTransform != null)
		{
			label.rectTransform.pivot = new Vector2(0f, 0.5f);
			label.rectTransform.sizeDelta = new Vector2(Mathf.Max(0.01f, width), Mathf.Max(0.01f, height));
		}
		label.transform.localPosition = new Vector3(x, y, TextZ);
	}

	private void PlaceTextRight(TMP_Text label, float rightEdge, float y, float width, float height)
	{
		if (label == null)
		{
			return;
		}
		if (label.rectTransform != null)
		{
			label.rectTransform.pivot = new Vector2(1f, 0.5f);
			label.rectTransform.sizeDelta = new Vector2(Mathf.Max(0.01f, width), Mathf.Max(0.01f, height));
		}
		label.transform.localPosition = new Vector3(rightEdge, y, TextZ);
	}

	private void PlaceIndicators(SpriteRenderer[] indicators, float start, float direction)
	{
		for (int i = 0; i < indicators.Length; ++i)
		{
			if (indicators[i] == null) continue;
			var item = indicators[i].transform;
			float offset = blockSide_ * .5f + i * (blockSide_ + blockGap_);
			item.localPosition = new Vector3(start + direction * offset, indicatorY_, IndicatorZ);
			item.localScale = new Vector3(blockSide_, blockSide_, 1f);
		}
	}

	private float GetVisibleEdgeInAircraft(TMP_Text label, bool left, float fallback)
	{
		if (label == null || aircraft_ == null)
		{
			return fallback;
		}
		try
		{
			label.ForceMeshUpdate(false, true);
			if (label.textInfo == null || label.textInfo.characterInfo == null)
			{
				return fallback;
			}
			bool found = false;
			float edge = left ? float.PositiveInfinity : float.NegativeInfinity;
			for (int i = 0; i < label.textInfo.characterCount; i++)
			{
				TMP_CharacterInfo character = label.textInfo.characterInfo[i];
				if (!character.isVisible)
				{
					continue;
				}
				float characterEdge = left ? character.bottomLeft.x : character.topRight.x;
				if (!found || (left ? characterEdge < edge : characterEdge > edge))
				{
					edge = characterEdge;
					found = true;
				}
			}
			if (!found)
			{
				return fallback;
			}
			Vector3 worldPoint = label.transform.TransformPoint(new Vector3(edge, 0f, 0f));
			return aircraft_.transform.InverseTransformPoint(worldPoint).x;
		}
		catch (Exception exception)
		{
			Plugin.LogDebug("Aircraft HUD visible-bound measurement deferred: " + exception.GetBaseException().Message);
			return fallback;
		}
	}

	private float GetColonEdgeInAircraft(TMP_Text label, bool left, float fallback)
	{
		if (label == null || aircraft_ == null)
		{
			return fallback;
		}
		try
		{
			label.ForceMeshUpdate(false, true);
			if (label.textInfo != null && label.textInfo.characterInfo != null)
			{
				for (int i = 0; i < label.textInfo.characterCount; i++)
				{
					TMP_CharacterInfo character = label.textInfo.characterInfo[i];
					if (!character.isVisible || (character.character != ':' && character.character != '\uFF1A'))
					{
						continue;
					}
					float edge = left ? character.bottomLeft.x : character.topRight.x;
					Vector3 worldPoint = label.transform.TransformPoint(new Vector3(edge, 0f, 0f));
					return aircraft_.transform.InverseTransformPoint(worldPoint).x;
				}
			}
		}
		catch (Exception exception)
		{
			Plugin.LogDebug("Aircraft HUD colon-bound measurement deferred: " + exception.GetBaseException().Message);
		}
		return GetVisibleEdgeInAircraft(label, left, fallback);
	}

	private void LogLayoutGeometry(float altitudeColonEdge, float speedColonEdge)
	{
		if (lastGeometryDiagnosticRevision_ == ModLocalization.Revision || aircraft_ == null || altitudeIndicators_ == null || speedIndicators_ == null || altitudeIndicators_.Length == 0 || speedIndicators_.Length == 0 || altitudeIndicators_[0] == null || speedIndicators_[0] == null)
		{
			return;
		}
		float altitudeIndicatorEdge = IndicatorFacingEdge(altitudeIndicators_[0]);
		float speedIndicatorEdge = IndicatorFacingEdge(speedIndicators_[0]);
		float altitudeActualGap = ModLocalization.IsRtl ? altitudeColonEdge - altitudeIndicatorEdge : altitudeIndicatorEdge - altitudeColonEdge;
		float speedActualGap = ModLocalization.IsRtl ? speedColonEdge - speedIndicatorEdge : speedIndicatorEdge - speedColonEdge;
		if (!IsFinite(altitudeActualGap) || !IsFinite(speedActualGap))
		{
			return;
		}
		Plugin.LogDebug("Aircraft HUD geometry locale=" + ModLocalization.CurrentLocaleCode + " rtl=" + ModLocalization.IsRtl + " colonToBlock=" + ColonToBlock.ToString("0.###") + " altitudeGap=" + altitudeActualGap.ToString("0.###") + " speedGap=" + speedActualGap.ToString("0.###") + " altitudeColon=" + altitudeColonEdge.ToString("0.###") + " speedColon=" + speedColonEdge.ToString("0.###"));
		lastGeometryDiagnosticRevision_ = ModLocalization.Revision;
	}

	private float IndicatorFacingEdge(SpriteRenderer renderer)
	{
		if (renderer == null)
		{
			return float.NaN;
		}
		float halfSize = Mathf.Abs(renderer.transform.localScale.x) * 0.5f;
		return renderer.transform.localPosition.x + (ModLocalization.IsRtl ? halfSize : -halfSize);
	}

	private static bool IsFinite(float value)
	{
		return !float.IsNaN(value) && !float.IsInfinity(value);
	}

	private static float Measure(TMP_Text label)
	{
		if (label == null || string.IsNullOrEmpty(label.text))
		{
			return 0f;
		}
		try
		{
			label.ForceMeshUpdate(false, true);
			return Mathf.Max(0f, label.GetPreferredValues(label.text).x);
		}
		catch (Exception exception)
		{
			Plugin.LogDebug("Aircraft HUD width measurement deferred: " + exception.GetBaseException().Message);
			return 0f;
		}
	}

	private static float MeasureHeight(TMP_Text label)
	{
		if (label == null || string.IsNullOrEmpty(label.text))
		{
			return 0f;
		}
		try
		{
			label.ForceMeshUpdate(false, true);
			return Mathf.Max(0f, label.GetPreferredValues(label.text).y);
		}
		catch (Exception exception)
		{
			Plugin.LogDebug("Aircraft HUD height measurement deferred: " + exception.GetBaseException().Message);
			return 0f;
		}
	}

	private static float LayoutHeight(TMP_Text label)
	{
		if (label == null || string.IsNullOrEmpty(label.text))
		{
			return 0f;
		}
		float measured = MeasureHeight(label);
		return measured > 0f ? measured : LabelHeight;
	}

	private static int AltitudeBlockCount(AltitudeLevel altitude)
	{
		switch (altitude)
		{
			case AltitudeLevel.Low:
				return 1;
			case AltitudeLevel.Normal:
				return 2;
			case AltitudeLevel.High:
				return 3;
			default:
				return 0;
		}
	}

	private static int SpeedBlockCount(SpeedLevel speed)
	{
		switch (speed)
		{
			case SpeedLevel.Slow:
				return 1;
			case SpeedLevel.Normal:
				return 2;
			case SpeedLevel.Fast:
				return 3;
			default:
				return 0;
		}
	}

	internal static void ResetSharedSprite()
	{
		// 实心方块纹理已上移到 HudIndicatorTexture 共享；这里只保留诊断戳重置。
		HudIndicatorTexture.Reset();
		lastGeometryDiagnosticRevision_ = -1;
	}

	private void OnDestroy()
	{
		if (altitudePrefix_ != null) altitudePrefix_.OnPreRenderText -= AlignAltitude;
		if (fuelText_ != null) fuelText_.OnPreRenderText -= AlignFuel;
		if (weightText_ != null) weightText_.OnPreRenderText -= AlignWeight;
		aircraft_ = null;
		altitudePrefix_ = null;
		speedPrefix_ = null;
		fuelText_ = null;
		weightText_ = null;
		altitudeIndicators_ = null;
		speedIndicators_ = null;
		initialized_ = false;
	}
}
