using UnityEngine;

namespace MiniRealisticAirways;

public class WaypointNameInput : MonoBehaviour
{
	public string text = "";

	public PlaceableWaypoint waypoint_;

	public bool active;

	internal WaypointAutoHover orbit_;
	internal CorridorName corridor_;
	internal Waypoint Point => waypoint_ != null ? (Waypoint)waypoint_ : orbit_;
	internal bool Visible => corridor_ != null || (Point != null && !Point.Invisible);

	// Keep non-heading names separate from altitude and speed hit testing.
	private static WaypointNameInput RenameTarget()
	{
		var props = WaypointPropsManager.Instance;
		if (props != null && props.HasPlacingProps)
		{
			var current = props.currentPlacingWaypoint;
			return current == null ? null : current.GetComponent<WaypointNameInput>();
		}
		if (CorridorName.Preview != null && CorridorName.Preview.isActiveAndEnabled)
			return CorridorName.Preview;
		WaypointNameInput nearest = null;
		float best = float.PositiveInfinity;
		foreach (var input in inputs_)
		{
			if (input == null || !input.isActiveAndEnabled || input.Point == null || !input.Visible) continue;
			if (PointerUtility.TryGetDistance(input.transform, ref mainCamera_, out float d)
				&& (d < best || (d == best && input.GetInstanceID() < nearest.GetInstanceID())))
			{
				best = d;
				nearest = input;
			}
		}
		if (nearest != null) return nearest;
		if (hovered_ != null && hovered_.Visible) return hovered_;
		if (!PointerUtility.TryGetPointer(ref mainCamera_, out Vector2 pointer)) return null;
		// Shared endpoints belong to the last placed segment, like Base Mod's relocate tool.
		for (int i = inputs_.Count - 1; i >= 0; i--)
		{
			var input = inputs_[i];
			if (input != null && input.isActiveAndEnabled && input.corridor_ != null
				&& input.corridor_.Contains(pointer)) return input;
		}
		return null;
	}

	private const int MAX_LENGTH = 5;
	private string originalText_;
	private static bool resumeOnConfirm_;
	private static bool imeOwned_;
	private static IMECompositionMode previousImeMode_;

	private static readonly System.Collections.Generic.List<WaypointNameInput> inputs_ = new System.Collections.Generic.List<WaypointNameInput>();
	private static WaypointNameInput focused_;
	private static WaypointNameInput hovered_;
	private static Camera mainCamera_;
	private static int processedFrame_ = -1;
	private static bool consumedFrame_;
	// 会话在本帧结束过。原版把 Space 绑定为暂停（LevelManager.Update），命名必须
	// 通过 OnPauseTimeBtnPressed 前缀接管同一个按键；该戳记防止同帧"结束后又立即
	// 重新开启"或把结束用的按键再交给暂停。
	private static int sessionEndedFrame_ = -1;

	internal static bool AnyActive
	{
		get { ProcessInput(); return focused_ != null || consumedFrame_; }
	}

	internal static Transform HoveredTarget
	{
		get { ProcessInput(); return hovered_ == null ? null : hovered_.waypoint_.transform; }
	}

	private void OnEnable() { active = false; if (!inputs_.Contains(this)) inputs_.Add(this); }
	private void OnDisable()
	{
		active = false;
		if (focused_ == this) EndSession();
		if (hovered_ == this) hovered_ = null;
		inputs_.Remove(this);
		if (inputs_.Count == 0) mainCamera_ = null;
		if (focused_ == null) RestoreIme();
	}
	private void OnDestroy() { OnDisable(); }
	private void Update() { ProcessInput(); }
	private void OnApplicationFocus(bool hasFocus)
	{
		if (!hasFocus && focused_ == this) { EndSession(); RestoreIme(); }
	}

	// All consumers resolve the same target and naming state before reading flight keys.
	// This is independent of Unity's order of Update callbacks.
	private static void ProcessInput()
	{
		if (processedFrame_ == Time.frameCount) return;
		processedFrame_ = Time.frameCount;
		consumedFrame_ = sessionEndedFrame_ == Time.frameCount;
		if (focused_ == null && !consumedFrame_) RestoreIme();
		hovered_ = null;
		float best = float.PositiveInfinity;
		foreach (WaypointNameInput input in inputs_)
		{
			if (input == null || !input.isActiveAndEnabled || input.waypoint_ == null || input.waypoint_.Invisible || !(input.waypoint_ is BaseWaypointAutoHeading)) continue;
			if (PointerUtility.TryGetDistance(input.waypoint_.transform, ref mainCamera_, out float distance)
				&& (distance < best || (distance == best && (hovered_ == null || input.GetInstanceID() < hovered_.GetInstanceID()))))
			{
				best = distance;
				hovered_ = input;
			}
		}
		// Drag/rotation owns input independently of the pointer location.
		var editing = inputs_.Find(input => input != null && input.isActiveAndEnabled && input.waypoint_ != null && input.waypoint_ is BaseWaypointAutoHeading
			&& input.waypoint_.GetFieldValue<object>("state")?.ToString() is "WaitingForPlacing" or "WaitingForLockingRotation" or "WaitingForSelectingRunway" || (input != null && input.isActiveAndEnabled && input.waypoint_ is BaseWaypointAutoHeading && input.waypoint_.GetFieldValue<object>("state")?.ToString() == "WaitingForRepositioning" && Input.GetMouseButton(0)));
		if (editing != null) hovered_ = editing;
		if (WaypointPropsManager.Instance != null && WaypointPropsManager.Instance.HasPlacingProps)
			hovered_ = inputs_.Find(input => input != null && input.waypoint_ == WaypointPropsManager.Instance.currentPlacingWaypoint && input.isActiveAndEnabled);
		if (focused_ != null && (!focused_.isActiveAndEnabled || !focused_.Visible || !focused_.active))
		{
			EndSession();
		}
		if (focused_ != null)
		{
			consumedFrame_ = true;
			if (!CanEdit()) EndSession();
			else if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
			{
				EndSession();
			}
			else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape))
			{
				EndSession(cancel: Input.GetKeyDown(KeyCode.Escape));
			}
			else focused_.Type(); // Continue editing after the pointer leaves the waypoint.
		}
		else if (!consumedFrame_ && FlightBindings.Pressed(FlightAction.Rename) && CanEdit())
		{
			var target = RenameTarget();
			if (target != null && target.isActiveAndEnabled && target.Visible)
			{
				bool hardcore = MapManager.gameMode == GameMode.HardCore;
				resumeOnConfirm_ = !hardcore && Time.timeScale > 0f;
				if (resumeOnConfirm_) TimeManager.Instance.Pause(isManual: true);
				// Hardcore permits naming while traffic keeps running. Never change its speed.
				if (!imeOwned_)
				{
					previousImeMode_ = Input.imeCompositionMode;
					imeOwned_ = true;
				}
				Input.imeCompositionMode = IMECompositionMode.Off;
				focused_ = target;
				focused_.originalText_ = focused_.text ?? string.Empty;
				focused_.active = true;
				consumedFrame_ = true;
			}
		}
	}

	private static bool CanEdit()
	{
		if (FlightBindings.Consumed || Aircraft.CurrentCommandingAircraft != null) return false;
		if (TimeManager.Instance == null || LevelManager.Instance == null
			|| LevelManager.Instance.ShowingPauseMenu || LevelManager.Instance.ShowingOptions
			|| (GameOverManager.Instance != null && GameOverManager.Instance.GameOverFlag)
			|| (UpgradeManager.Instance != null && UpgradeManager.Instance.HasShowingUpgradePanel)) return false;
		return !TimeManager.Instance.IsManualTimeControlBlocked()
			|| (CorridorName.Preview != null && CorridorName.Preview.isActiveAndEnabled)
			|| (WaypointPropsManager.Instance != null && WaypointPropsManager.Instance.HasPlacingProps);
	}

	/// <summary>
	/// LevelManager.OnPauseTimeBtnPressed 的键盘 Space 仲裁入口。
	/// ProcessInput resolves Space once per frame, before any flight/time shortcut consumer.
	/// Suppress the native toggle on entry/exit so it cannot undo the requested pause/resume.
	/// </summary>
	internal static bool ConsumePauseKey()
	{
		ProcessInput();
		return consumedFrame_ || focused_ != null;
	}

	private static void EndSession(bool cancel = false)
	{
		if (focused_ != null)
		{
			if (cancel) focused_.text = focused_.originalText_;
			focused_.originalText_ = null;
			focused_.active = false;
			focused_ = null;
		}
		consumedFrame_ = true;
		sessionEndedFrame_ = Time.frameCount;
		if (resumeOnConfirm_ && TimeManager.Instance != null && (cancel || !Input.GetKeyDown(KeyCode.Escape))) TimeManager.Instance.Resume(isManual: true);
		resumeOnConfirm_ = false;
		// Keep IME disabled through the confirming Space/click frame.
	}

	private static void RestoreIme()
	{
		if (!imeOwned_) return;
		Input.imeCompositionMode = previousImeMode_;
		imeOwned_ = false;
	}

	private void Type()
	{
		text ??= string.Empty;
		if (Input.GetKeyDown(KeyCode.Backspace) && text.Length > 0)
		{
			text = text.Substring(0, text.Length - 1);
			return;
		}
		Input.imeCompositionMode = IMECompositionMode.Off;
		// Read the letter/digit keys even with a Chinese input method selected.
		// Prefer key events to committed text so an IME candidate cannot replace the name.
		bool hadKey = false;
		for (int i = 0; i < 26; i++)
		{
			if (!Input.GetKeyDown((KeyCode)((int)KeyCode.A + i))) continue;
			hadKey = true;
			AppendAscii((char)('A' + i));
		}
		for (int i = 0; i < 10; i++)
		{
			if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + i))
				&& !Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + i))) continue;
			hadKey = true;
			AppendAscii((char)('0' + i));
		}
		if (hadKey) return;
		string inputString = Input.inputString;
		for (int i = 0; i < inputString.Length; i++)
		{
			AppendAscii(inputString[i]);
		}
	}

	private void AppendAscii(char c)
	{
		// Normalize full-width Latin letters/digits; reject Han characters and symbols.
		if (c >= '\uFF01' && c <= '\uFF5E') c = (char)(c - 0xFEE0);
		if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
		if (text.Length < MAX_LENGTH && ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')))
			text += c;
	}
}
