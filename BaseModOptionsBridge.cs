using System;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace MiniRealisticAirways;

/// <summary>
/// Zero-hard-dependency reflection bridge to MiniAirwaysBaseMod.ModUi.ModOptionsCoordinator.
/// </summary>
internal static class BaseModOptionsBridge
{
	private static bool _resolved;
	private static Type _coordinatorType;
	private static Type _builderType;
	private static PropertyInfo _isAvailableProp;
	private static MethodInfo _registerSectionMethod;
	private static MethodInfo _requestRefreshMethod;
	private static MethodInfo _addToggleMethod;
	private static MethodInfo _addButtonMethod;
	private static MethodInfo _addKeybindRowMethod;
	private static MethodInfo _addReadonlyBindingMethod;
	private static MethodInfo _addNoteMethod;

	internal static bool IsAvailable
	{
		get
		{
			EnsureResolved();
			if (_isAvailableProp == null) return false;
			try { return _isAvailableProp.GetValue(null) is bool b && b; }
			catch { return false; }
		}
	}

	private static void EnsureResolved()
	{
		if (_resolved && _coordinatorType != null) return;
		foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
		{
			string hostName = asm.GetName().Name;
			if (!BaseModIdentity.Matches(hostName))
				continue;
			_coordinatorType = asm.GetType(hostName + ".ModUi.ModOptionsCoordinator", throwOnError: false);
			_builderType = asm.GetType(hostName + ".ModUi.ModOptionsSectionBuilder", throwOnError: false);
			if (_coordinatorType != null && _builderType != null)
			{
				_isAvailableProp = _coordinatorType.GetProperty("IsAvailable", BindingFlags.Public | BindingFlags.Static);
				_registerSectionMethod = _coordinatorType.GetMethod("RegisterSection", BindingFlags.Public | BindingFlags.Static);
				_requestRefreshMethod = _coordinatorType.GetMethod("RequestRefresh", BindingFlags.Public | BindingFlags.Static);
				_addToggleMethod = _builderType.GetMethod("AddToggle", BindingFlags.Public | BindingFlags.Instance);
				_addButtonMethod = _builderType.GetMethod("AddButton", BindingFlags.Public | BindingFlags.Instance);
				_addKeybindRowMethod = _builderType.GetMethod("AddKeybindRow", BindingFlags.Public | BindingFlags.Instance);
				_addReadonlyBindingMethod = _builderType.GetMethod("AddReadonlyBinding", BindingFlags.Public | BindingFlags.Instance);
				_addNoteMethod = _builderType.GetMethod("AddNote", BindingFlags.Public | BindingFlags.Instance);
				_resolved = _registerSectionMethod != null && _addToggleMethod != null;
			}
			break;
		}
	}

	internal static bool RegisterSection(string sectionId, int order, Func<string> titleProvider, Action<object> buildSection)
	{
		EnsureResolved();
		if (_registerSectionMethod == null || _builderType == null || buildSection == null)
			return false;
		try
		{
			Type actionOpen = typeof(Action<>).MakeGenericType(_builderType);
			var adapter = new SectionBuilderAdapter(buildSection);
			MethodInfo invokeMethod = typeof(SectionBuilderAdapter).GetMethod(nameof(SectionBuilderAdapter.Invoke), BindingFlags.Public | BindingFlags.Instance);
			Delegate del = Delegate.CreateDelegate(actionOpen, adapter, invokeMethod);
			_registerSectionMethod.Invoke(null, new object[] { sectionId, order, titleProvider, del });
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Log?.LogWarning("BaseMod RegisterSection failed: " + ex.Message);
			return false;
		}
	}

	private sealed class SectionBuilderAdapter
	{
		private readonly Action<object> _callback;
		internal SectionBuilderAdapter(Action<object> callback) => _callback = callback;
		public void Invoke(object builder) => _callback?.Invoke(builder);
	}

	internal static void RequestRefresh()
	{
		EnsureResolved();
		try { _requestRefreshMethod?.Invoke(null, null); } catch { }
	}

	internal static void AddToggle(object builder, string id, Func<string> labelProvider, Func<bool> getter, Action<bool> setter)
	{
		try { _addToggleMethod?.Invoke(builder, new object[] { id, labelProvider, getter, setter, null }); } catch { }
	}

	internal static void AddButton(object builder, string id, Func<string> labelProvider, Func<string> buttonTextProvider, Action onClick)
	{
		try { _addButtonMethod?.Invoke(builder, new object[] { id, labelProvider, buttonTextProvider, onClick, null }); } catch { }
	}

	internal static void AddKeybindRow(
		object builder,
		string id,
		Func<string> labelProvider,
		Func<string> primaryText,
		Action onPrimaryClick,
		Action onPrimaryClear,
		Func<string> secondaryText,
		Action onSecondaryClick,
		Action onSecondaryClear)
	{
		try
		{
			_addKeybindRowMethod?.Invoke(builder, new object[]
			{
				id, labelProvider, primaryText, onPrimaryClick, onPrimaryClear, secondaryText, onSecondaryClick, onSecondaryClear
			});
		}
		catch { }
	}

	internal static void AddReadonlyBinding(object builder, string id, Func<string> labelProvider, string keyText, Func<string> badgeProvider)
	{
		try { _addReadonlyBindingMethod?.Invoke(builder, new object[] { id, labelProvider, keyText, badgeProvider }); } catch { }
	}

	internal static void AddNote(object builder, string id, Func<string> textProvider)
	{
		try { _addNoteMethod?.Invoke(builder, new object[] { id, textProvider }); } catch { }
	}
}
