using System;
using System.Collections;
using System.Collections.Generic;
using MapSelection;
using UnityEngine;

namespace MiniRealisticAirways;

public class EventManager : MonoBehaviour
{
	public static Runway closedRunway_;

	public static Weather weather_;

	public const float EVENT_RESTORE_TIME = 75f;

	public static Sprite f16Sprite_;

	public static Sprite b747Sprite_;

	private static EventManager activeInstance_;

	private List<Event> events_;

	private int index_ = 0;
	private Coroutine scheduler_;
	private bool waitingForRestore_;

	private const float EVENT_BASE_TIME = 1800f;

	private const float EVENT_RANDOM_TIME_OFFSET_LIMIT = 300f;

	private const float EVENT_RETRIGGER_INTERVAL = 1f;

	private const int MAX_TRIGGER_ATTEMPTS = 10;

	private IEnumerator StartEventCoroutine()
	{
		WaitForSeconds retryDelay = new WaitForSeconds(EVENT_RETRIGGER_INTERVAL);
		WaitForSeconds restoreDelay = new WaitForSeconds(EVENT_RESTORE_TIME);
		while (!Settings.DISABLE_EVENTS && events_ != null && events_.Count > 0)
		{
			yield return new WaitForSeconds(EVENT_BASE_TIME + (2f * UnityEngine.Random.value - 1f) * EVENT_RANDOM_TIME_OFFSET_LIMIT);
			// 不适用事件最多等待 MAX_TRIGGER_ATTEMPTS 秒，再尝试下一种；本轮最多触发一个特情。
			for (int skipped = 0; !Settings.DISABLE_EVENTS && events_ != null && skipped < events_.Count; skipped++)
			{
				Event currentEvent = events_[GetIndex(index_)];
				bool triggered = false;
				for (int attempt = 0; !Settings.DISABLE_EVENTS && currentEvent != null && attempt < MAX_TRIGGER_ATTEMPTS; attempt++)
				{
					if (currentEvent.Trigger()) { triggered = true; break; }
					yield return retryDelay;
				}
				index_ = GetIndex(index_ + 1);
				if (!triggered) continue;
				waitingForRestore_ = true;
				yield return restoreDelay;
				waitingForRestore_ = false;
				if (currentEvent != null) currentEvent.Restore();
				break;
			}
		}
		scheduler_ = null;
	}

	private void Start()
	{
		activeInstance_ = this;
		closedRunway_ = null;
		weather_ = null;
		f16Sprite_ = null;
		b747Sprite_ = null;
		// Aircraft appearance is independent of whether random events are enabled.
		LoadAircraftSprites();
		RefreshSchedule();
	}

	internal static void ApplySetting()
	{
		if (activeInstance_ != null) activeInstance_.RefreshSchedule();
	}

	private void RefreshSchedule()
	{
		if (Settings.DISABLE_EVENTS)
		{
			FlightIncidents.StopNewEvents();
			// A pending closure or storm must still receive its Restore call.
			// An idle/retrying scheduler can stop now without touching aircraft.
			if (scheduler_ != null && !waitingForRestore_)
			{
				StopCoroutine(scheduler_);
				scheduler_ = null;
			}
			return;
		}
		if (scheduler_ != null || !isActiveAndEnabled) return;
		if (events_ == null) CreateEventPool();
		scheduler_ = StartCoroutine(StartEventCoroutine());
	}

	private void CreateEventPool()
	{
		EngineOut item = base.gameObject.GetComponent<EngineOut>();
		if (item == null)
		{
			item = base.gameObject.AddComponent<EngineOut>();
		}
		RunwayClose item2 = base.gameObject.GetComponent<RunwayClose>();
		if (item2 == null)
		{
			item2 = base.gameObject.AddComponent<RunwayClose>();
		}
		LowFuelArrival lowFuelEvent = base.gameObject.GetComponent<LowFuelArrival>();
		if (lowFuelEvent == null)
		{
			lowFuelEvent = base.gameObject.AddComponent<LowFuelArrival>();
		}
		BadWeather badWeatherEvent = base.gameObject.GetComponent<BadWeather>();
		if (badWeatherEvent == null)
		{
			badWeatherEvent = base.gameObject.AddComponent<BadWeather>();
		}
		// Retain both aircraft slots in the shuffle. They share one draw.
		events_ = new List<Event> { item, lowFuelEvent, badWeatherEvent };
		if (MapManager.mapName != "Barra") events_.Add(item2);
		Utils.Shuffle(events_);
		Plugin.LogDebug("Event setup completed.");
	}

	private static void LoadAircraftSprites()
	{
		PreLevel02Manager preLevel02Manager = (PreLevel02Manager)UnityEngine.Object.FindObjectOfType(typeof(PreLevel02Manager));
		if (preLevel02Manager == null)
		{
			return;
		}
		List<MapItem> fieldValue = preLevel02Manager.GetFieldValue<List<MapItem>>("MapData");
		if (fieldValue == null)
		{
			return;
		}
		foreach (MapItem item3 in fieldValue)
		{
			if (item3 == null || item3.MapContent == null || !(item3.sceneName == "SanFrancisco"))
			{
				continue;
			}
			AirForceOne componentInChildren = item3.MapContent.GetComponentInChildren<AirForceOne>();
			if (!(componentInChildren == null))
			{
				GameObject fieldValue2 = componentInChildren.GetFieldValue<GameObject>("F16Prefab");
				GameObject fieldValue3 = componentInChildren.GetFieldValue<GameObject>("B747Prefab");
				if (!(fieldValue2 == null) && !(fieldValue3 == null))
				{
					f16Sprite_ = GetAircraftSprite(fieldValue2);
					b747Sprite_ = GetAircraftSprite(fieldValue3);
				}
			}
			break;
		}
	}

	private static Sprite GetAircraftSprite(GameObject prefab)
	{
		Aircraft aircraft = prefab.GetComponent<Aircraft>();
		SpriteRenderer renderer = aircraft != null && aircraft.AP != null
			? aircraft.AP.GetComponent<SpriteRenderer>() : prefab.GetComponentInChildren<SpriteRenderer>(true);
		return renderer == null ? null : renderer.sprite;
	}

	private int GetIndex(int index)
	{
		return events_ == null || events_.Count == 0 ? 0 : Math.Abs(index % events_.Count);
	}

	private void OnDestroy()
	{
		StopAllCoroutines();
		scheduler_ = null;
		waitingForRestore_ = false;
		events_?.Clear();
		events_ = null;
		if (activeInstance_ == this)
		{
			activeInstance_ = null;
			closedRunway_ = null;
			weather_ = null;
			f16Sprite_ = null;
			b747Sprite_ = null;
		}
	}
}
