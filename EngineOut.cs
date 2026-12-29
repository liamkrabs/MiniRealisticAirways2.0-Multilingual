using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace MiniRealisticAirways;

public class EngineOut : Event
{
	public override bool Trigger() => FlightIncidents.RequestTimed();

	internal void Announce(AircraftState state, IncidentKind kind)
	{
		var a = state.aircraft_;
		if (kind == IncidentKind.Emergency && AudioManager.instance != null)
		{
			int n = Random.Range(0, 3);
			AudioManager.instance.StartCoroutine(AudioManager.instance.PlayWithCallsign("PanPanPan/Random_" + n,
				null, AudioManager.AudioCharacter.Antoni, 3f, ignoreOccupied: true));
		}
		if (kind == IncidentKind.Engine || kind == IncidentKind.Fuel)
		{
			try { PlayRadio(kind == IncidentKind.Engine ? "eng" : "fuel"); }
			catch (System.Exception e) { Plugin.Log?.LogWarning("Incident voice unavailable: " + e.Message); }
		}
		if (kind == IncidentKind.Engine)
			state.StartCoroutine(ReportEngine(state));
		else
			state.StartCoroutine(TextDisplayCoroutine(a, ModLocalization.Get(
				kind == IncidentKind.Fuel ? "incident.fuel" : "incident.em"), 3f, 3f));
	}

	// Short mono radio phrases embedded as signed 8 kHz PCM. The stock
	// controller supplies the user's radio toggle and global volume.
	private AudioSource radio;
	private void PlayRadio(string id)
	{
		var options = OptionsManager.instance;
		if (options == null || !options.RadioCalloutOn || Application.isBatchMode) return;
		float volume = options.GetFieldValue<int>("VolumeIndex") switch
		{
			0 => 0f, 1 => .25f, 3 => 1f, _ => .75f
		};
		if (volume <= 0) return;
		using var stream = typeof(EngineOut).Assembly.GetManifestResourceStream("MiniRealisticAirways.audio." + id);
		if (stream == null) return;
		using var reader = new System.IO.BinaryReader(stream);
		var pcm = new float[stream.Length / 2];
		for (int i=0; i<pcm.Length; i++) pcm[i] = reader.ReadInt16() / 32768f;
		if (radio == null)
		{
			radio = gameObject.AddComponent<AudioSource>();
			radio.playOnAwake = false;
			radio.spatialBlend = 0;
		}
		if (radio.clip != null) Destroy(radio.clip);
		radio.clip = AudioClip.Create("MRA "+id,pcm.Length,1,8000,false);
		radio.clip.SetData(pcm,0);
		radio.volume = volume;
		radio.Play();
	}

	private void OnDestroy()
	{
		if (radio != null && radio.clip != null) Destroy(radio.clip);
	}

	// A valid landing clearance must still be able to command Low and the
	// landing speed during the radio exchange. Only unlock our own locks.
	internal static void PrepareApproach(Aircraft a)
	{
		if (!FlightSession.Running || !AircraftState.GetAircraftState(a,out var state) ||
			state.incident != IncidentKind.Engine) return;
		if (state.lockedAltitude) state.aircraftAltitude_.altitudeDisabled_ = false;
		if (state.lockedSpeed) state.aircraftSpeed_.speedDisabled_ = false;
		state.lockedAltitude = state.lockedSpeed = false;
	}

	private IEnumerator ReportEngine(AircraftState state)
	{
		var a = state.aircraft_;
		var speed = state.aircraftSpeed_;
		var altitude = state.aircraftAltitude_;
		bool locked = a.state != Aircraft.State.Landing;
		state.lockedAltitude = locked && !altitude.altitudeDisabled_;
		state.lockedSpeed = locked && !speed.speedDisabled_;
		try
		{
			if (locked) { altitude.altitudeDisabled_ = true; speed.speedDisabled_ = true; }
			yield return TextDisplayCoroutine(a, ModLocalization.Get("engine.mayday"), 3f, 2f);
			yield return TextDisplayCoroutine(a, ModLocalization.Get("engine.failure"), 5f, 3f);
			yield return TextDisplayCoroutine(a, ModLocalization.Get("engine.return"), 5f, 3f);
		}
		finally
		{
			if (state != null && altitude != null && speed != null) PrepareApproach(a);
		}
	}

	private IEnumerator TextDisplayCoroutine(Aircraft aircraft, string text, float dialogueLength, float disappearTime)
	{
		if (aircraft == null)
		{
			yield break;
		}
		GameObject obj = new GameObject("Text");
		obj.transform.SetParent(aircraft.transform, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(0f, 2f, -9f);
		TMP_Text dialogue = obj.AddComponent<TextMeshPro>();
		dialogue.enableAutoSizing = false;
		// 世界空间文字：字号以世界单位计，与飞机呼号等标签一样随相机/分辨率
		// 保持固定屏幕占比，任何分辨率下显示比例一致（1080p 调好后他分辨率同样适用）。
		dialogue.fontSize = 5f;
		dialogue.fontSizeMin = 5f;
		dialogue.fontSizeMax = 5f;
		dialogue.horizontalAlignment = HorizontalAlignmentOptions.Center;
		dialogue.verticalAlignment = VerticalAlignmentOptions.Top;
		// 字号放大后同步加宽文本框，保持每行容量，避免中文长句过度折行。
		dialogue.rectTransform.sizeDelta = new Vector2(16f, 2f);
		dialogue.gameObject.SetActive(value: true);
		// Resolve the font from the text's complete localized payload once, then
		// type it out without repeating font discovery on every character.
		ChineseTypography.SetHudText(dialogue, text, "Engine-out HUD");
		obj.transform.localPosition = new Vector3(0f, 2f + GetHalfLineHeight(dialogue), -9f);
		ArabicTextFormatter.SetText(dialogue, "");
		dialogue.color = Color.white;
		float timePassed = 0f;
		if (ModLocalization.IsRtl)
		{
			// 阿拉伯字母连写形态依赖上下文，逐字揭示会让已显示字符逐帧变形；
			// 按词揭示，只有正在追加的词会重新定型。
			string[] words = text.Split(' ');
			int revealedWords = 0;
			while (aircraft != null && dialogue != null && timePassed < dialogueLength)
			{
				int target = Mathf.Min(words.Length, (int)((float)words.Length * (timePassed / dialogueLength)) + 1);
				if (target != revealedWords)
				{
					revealedWords = target;
					ArabicTextFormatter.SetText(dialogue, string.Join(" ", words, 0, revealedWords));
				}
				timePassed += Time.unscaledDeltaTime * 1.75f;
				yield return null;
			}
		}
		else
		{
			int[] elements = System.Globalization.StringInfo.ParseCombiningCharacters(text);
			int revealed = -1;
			while (aircraft != null && dialogue != null && timePassed < dialogueLength)
			{
				int count = Mathf.Min(elements.Length, (int)(elements.Length * (timePassed / dialogueLength)));
				if (count != revealed)
				{
					revealed = count;
					int end = count == elements.Length ? text.Length : elements[count];
					ArabicTextFormatter.SetText(dialogue, text.Substring(0, end));
				}
				timePassed += Time.unscaledDeltaTime * 1.75f;
				yield return null;
			}
		}
		if (dialogue == null)
		{
			yield break;
		}
		ArabicTextFormatter.SetText(dialogue, text);
		yield return new WaitForSeconds(disappearTime);
		if (dialogue == null || aircraft == null) yield break;
		Tween fade = dialogue.DOFade(0f, 1f).SetUpdate(isIndependentUpdate: true);
		try
		{
			yield return new WaitForSeconds(1f);
		}
		finally
		{
			fade.Kill();
			if (dialogue != null) Object.Destroy(dialogue.gameObject);
		}
	}

	private static float GetHalfLineHeight(TMP_Text dialogue)
	{
		if (dialogue == null)
		{
			return 0f;
		}
		try
		{
			// SetHudText has already selected the localized font. Force the mesh so
			// the line metric is measured with the same face and size that will be
			// rendered, rather than using a fixed world-space guess.
			dialogue.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: false);
			if (dialogue.textInfo != null && dialogue.textInfo.lineCount > 0)
			{
				float lineHeight = dialogue.textInfo.lineInfo[0].lineHeight;
				if (lineHeight > 0f && !float.IsNaN(lineHeight) && !float.IsInfinity(lineHeight))
				{
					return lineHeight * 0.5f;
				}
			}
		}
		catch (System.Exception exception)
		{
			Plugin.LogDebug("Engine-out dialogue line metric was unavailable: " + exception.GetBaseException().Message);
		}
		return 0f;
	}
}
