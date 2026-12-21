using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RimTalkExpandActions.Patches;

public static class RimTalkCooldownBypass
{
	private static bool initialized;

	private static Type cacheType;

	private static Type pawnStateType;

	private static MethodInfo getCacheMethod;

	private static FieldInfo lastStatusField;

	private static FieldInfo rejectCountField;

	private static FieldInfo lastTalkTickField;

	private static FieldInfo isGeneratingTalkField;

	public static bool Initialize()
	{
		if (initialized)
		{
			return true;
		}
		try
		{
			cacheType = AccessTools.TypeByName("RimTalk.Data.Cache");
			pawnStateType = AccessTools.TypeByName("RimTalk.Data.PawnState");
			if (cacheType == null)
			{
				Log.Warning("[RimTalk-ExpandActions] RimTalkCooldownBypass: Cache type not found");
				return false;
			}
			if (pawnStateType == null)
			{
				Log.Warning("[RimTalk-ExpandActions] RimTalkCooldownBypass: PawnState type not found");
				return false;
			}
			getCacheMethod = AccessTools.Method(cacheType, "Get", new Type[1] { typeof(Pawn) }, (Type[])null);
			if (getCacheMethod == null)
			{
				Log.Warning("[RimTalk-ExpandActions] RimTalkCooldownBypass: Cache.Get method not found");
				return false;
			}
			lastStatusField = AccessTools.Field(pawnStateType, "LastStatus");
			rejectCountField = AccessTools.Field(pawnStateType, "RejectCount");
			lastTalkTickField = AccessTools.Field(pawnStateType, "LastTalkTick");
			isGeneratingTalkField = AccessTools.Field(pawnStateType, "IsGeneratingTalk");
			if (lastStatusField == null && AccessTools.Property(pawnStateType, "LastStatus") != null)
			{
				Log.Message("[RimTalk-ExpandActions] LastStatus is a property; PropertyInfo will be used");
			}
			initialized = true;
			Log.Message("[RimTalk-ExpandActions] RimTalkCooldownBypass: initialised");
			return true;
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] RimTalkCooldownBypass initialisation failed: " + ex.Message);
			return false;
		}
	}

	public static bool ResetPawnTalkState(Pawn pawn)
	{
		if (pawn == null)
		{
			Log.Warning("[RimTalk-ExpandActions] ResetPawnTalkState: pawn is null");
			return false;
		}
		if (!Initialize())
		{
			return false;
		}
		try
		{
			object obj = getCacheMethod.Invoke(null, new object[1] { pawn });
			if (obj == null)
			{
				RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
				if (settings != null && settings.enableDetailedLogging)
				{
					Log.Message("[RimTalk-ExpandActions] " + ((Entity)pawn).LabelShort + " has no PawnState (this is normal)");
				}
				return true;
			}
			if (lastStatusField != null)
			{
				lastStatusField.SetValue(obj, "");
			}
			else
			{
				AccessTools.Property(pawnStateType, "LastStatus")?.SetValue(obj, "");
			}
			if (rejectCountField != null)
			{
				rejectCountField.SetValue(obj, 0);
			}
			else
			{
				AccessTools.Property(pawnStateType, "RejectCount")?.SetValue(obj, 0);
			}
			if (lastTalkTickField != null)
			{
				lastTalkTickField.SetValue(obj, 0);
			}
			else
			{
				AccessTools.Property(pawnStateType, "LastTalkTick")?.SetValue(obj, 0);
			}
			RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
			if (settings2 != null && settings2.enableDetailedLogging)
			{
				Log.Message("[RimTalk-ExpandActions] ✓ Reset the talk state of " + ((Entity)pawn).LabelShort + " (cooldown bypassed)");
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ResetPawnTalkState failed: " + ex.Message + "\n" + ex.StackTrace);
			return false;
		}
	}

	public static bool IsPawnGeneratingTalk(Pawn pawn)
	{
		if (pawn == null || !Initialize())
		{
			return false;
		}
		try
		{
			object obj = getCacheMethod.Invoke(null, new object[1] { pawn });
			if (obj == null)
			{
				return false;
			}
			if (isGeneratingTalkField != null)
			{
				return (bool)isGeneratingTalkField.GetValue(obj);
			}
			PropertyInfo propertyInfo = AccessTools.Property(pawnStateType, "IsGeneratingTalk");
			if (propertyInfo != null)
			{
				return (bool)propertyInfo.GetValue(obj);
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] IsPawnGeneratingTalk failed: " + ex.Message);
			return false;
		}
	}
}
