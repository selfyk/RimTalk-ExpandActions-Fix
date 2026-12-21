using System;
using System.Reflection;
using HarmonyLib;
using RimTalkExpandActions.Memory;
using RimTalkExpandActions.Memory.AI;
using RimTalkExpandActions.Visual;
using Verse;

namespace RimTalkExpandActions.Patches;

[HarmonyPatch]
public static class RimTalkBridge
{
	private static Type rimTalkServiceType = null;

	private static MethodInfo targetMethod = null;

	private static bool isRimTalkAvailable = false;

	private static bool playLogHooked = false;

	private static string _lastStreamActionTag = null;

	private static object _payloadLock = new object();

	public static bool IsRimTalkAvailable => isRimTalkAvailable;

	private static bool Prepare()
	{
		try
		{
			string[] array = new string[3] { "RimTalk.Service.TalkService", "RimTalk.TalkService", "RimTalk.Services.TalkService" };
			for (int i = 0; i < array.Length; i++)
			{
				rimTalkServiceType = AccessTools.TypeByName(array[i]);
				if (rimTalkServiceType != null)
				{
					break;
				}
			}
			if (rimTalkServiceType == null)
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly in assemblies)
				{
					try
					{
						Type[] types = assembly.GetTypes();
						foreach (Type type in types)
						{
							if (type.Name == "TalkService" && type.Namespace != null && type.Namespace.Contains("RimTalk"))
							{
								rimTalkServiceType = type;
								break;
							}
						}
						if (rimTalkServiceType != null)
						{
							break;
						}
					}
					catch
					{
					}
				}
			}
			if (rimTalkServiceType == null)
			{
				Log.Message("[RimTalk-ExpandActions] RimTalk was not detected; the dialogue-to-action bridge is skipped");
				return false;
			}
			targetMethod = AccessTools.Method(rimTalkServiceType, "GetTalk", new Type[1] { typeof(Pawn) }, (Type[])null);
			if (targetMethod == null)
			{
				targetMethod = AccessTools.Method(rimTalkServiceType, "GetTalk", (Type[])null, (Type[])null);
			}
			if (targetMethod == null)
			{
				Log.Warning("[RimTalk-ExpandActions] RimTalk.TalkService.GetTalk method not found");
				return false;
			}
			isRimTalkAvailable = true;
			Log.Message("[RimTalk-ExpandActions] Hooked RimTalk dialogue method: " + targetMethod.DeclaringType.FullName + "." + targetMethod.Name);
			return true;
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] RimTalkBridge.Prepare failed: " + ex.Message + "\n" + ex.StackTrace);
			return false;
		}
	}

	private static MethodBase TargetMethod()
	{
		return targetMethod;
	}

	private static void Postfix(Pawn pawn, ref string __result)
	{
		try
		{
			if (string.IsNullOrEmpty(__result) || pawn == null)
			{
				return;
			}
			TalkingHeadAnimator.MarkSpeaking(pawn);
			SmartPreInjector.EnsureRegistered();
			string text = __result;
			bool flag = false;
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			if (settings != null && settings.enableDetailedLogging)
			{
				string[] array = new string[5] { "[RimTalkBridge] Intercepted AI reply (", null, null, null, null };
				Name name = pawn.Name;
				array[1] = ((name != null) ? name.ToStringShort : null) ?? "unknown";
				array[2] = "): ";
				array[3] = text.Substring(0, Math.Min(80, text.Length));
				array[4] = "...";
				Log.Message(string.Concat(array));
			}
			bool hasActionTag = false;
			string text2 = "none";
			bool isBlockedBySetting = false;
			bool executionSuccess = false;
			string executionMessage = "";
			LLMTagParser.ParseResult parseResult = LLMTagParser.Parse(__result);
			if ((parseResult == null || !parseResult.Success) && !string.IsNullOrEmpty(_lastStreamActionTag))
			{
				string text3 = ConsumeStreamActionTag();
				if (!string.IsNullOrEmpty(text3))
				{
					parseResult = LLMTagParser.Parse(text3);
				}
			}
			if (parseResult != null && parseResult.Success)
			{
				hasActionTag = true;
				text2 = parseResult.TagValue;
				RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
				if (settings2 != null && settings2.enableDetailedLogging)
				{
					Log.Message($"[RimTalkBridge] ★ Action tag found in the AI reply: <{parseResult.TagType}>{parseResult.TagValue}</{parseResult.TagType}>");
				}
				if (RimTalkExpandActionsMod.Settings != null && !RimTalkExpandActionsMod.Settings.IsActionEnabled(text2))
				{
					isBlockedBySetting = true;
					executionMessage = "Action '" + text2 + "' is disabled in the settings";
				}
				else
				{
					LLMActionTrigger.TriggerResult triggerResult = LLMActionTrigger.TriggerAction(parseResult, pawn, null);
					executionSuccess = triggerResult.Success;
					executionMessage = triggerResult.Message;
					if (triggerResult.Success)
					{
						Log.Message("[RimTalkBridge] ★ AI action executed: " + triggerResult.Message);
					}
					else
					{
						Log.Warning("[RimTalkBridge] AI action failed: " + triggerResult.Message);
					}
				}
				__result = LLMTagParser.RemoveTags(__result);
				flag = true;
			}
			else if (LLMTagParser.ContainsTag(__result))
			{
				__result = LLMTagParser.RemoveTags(__result);
				flag = true;
			}
			if (__result.Contains("{\"action\"") || __result.Contains("{ \"action\""))
			{
				string text4 = AIResponsePostProcessor.ProcessActionResponse(__result, pawn, null);
				__result = text4;
				flag = true;
			}
			DialogueTriggerTracker.Record(pawn, null, text, __result, hasActionTag, text2, isBlockedBySetting, executionSuccess, executionMessage);
			if (flag)
			{
				RimTalkExpandActionsSettings settings3 = RimTalkExpandActionsMod.Settings;
				if (settings3 != null && settings3.enableDetailedLogging)
				{
					Log.Message("[RimTalkBridge] Text cleaned: \"" + __result + "\"");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalkBridge] Error while handling the intercepted dialogue: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	public static void ApplyLogCleaningPatches(Harmony harmony)
	{
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Expected Obj, but got Unknown
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Expected Obj, but got Unknown
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Expected Obj, but got Unknown
		if (playLogHooked || harmony == null)
		{
			return;
		}
		try
		{
			Type type = null;
			string[] array = new string[3] { "RimTalk.PlayLogEntry_RimTalkInteraction", "RimTalk.Log.PlayLogEntry_RimTalkInteraction", "RimTalk.Interaction.PlayLogEntry_RimTalkInteraction" };
			for (int i = 0; i < array.Length; i++)
			{
				type = AccessTools.TypeByName(array[i]);
				if (type != null)
				{
					break;
				}
			}
			if (type == null)
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly in assemblies)
				{
					try
					{
						Type[] types = assembly.GetTypes();
						foreach (Type type2 in types)
						{
							if (type2.Name == "PlayLogEntry_RimTalkInteraction")
							{
								type = type2;
								break;
							}
						}
						if (type != null)
						{
							break;
						}
					}
					catch
					{
					}
				}
			}
			if (type != null)
			{
				MethodInfo methodInfo = AccessTools.Method(type, "ToGameStringFromPOV_Worker", (Type[])null, (Type[])null);
				if (methodInfo != null)
				{
					harmony.Patch((MethodBase)methodInfo, (HarmonyMethod)null, new HarmonyMethod(typeof(RimTalkBridge), "ToGameStringFromPOV_Worker_Postfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null);
					playLogHooked = true;
					Log.Message("[RimTalk-ExpandActions] Hooked the PlayLogEntry text-cleaning patch");
				}
			}
			MethodInfo methodInfo2 = AccessTools.Method(AccessTools.TypeByName("RimTalk.Data.TalkHistory"), "AddMessageHistory", (Type[])null, (Type[])null);
			if (methodInfo2 != null)
			{
				harmony.Patch((MethodBase)methodInfo2, new HarmonyMethod(typeof(RimTalkBridge), "AddMessageHistory_Prefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				Log.Message("[RimTalk-ExpandActions] Hooked the TalkHistory cleaning patch");
			}
			MethodInfo methodInfo3 = AccessTools.Method(AccessTools.TypeByName("RimTalk.Data.ApiHistory"), "UpdatePayload", (Type[])null, (Type[])null);
			if (methodInfo3 != null)
			{
				harmony.Patch((MethodBase)methodInfo3, (HarmonyMethod)null, new HarmonyMethod(typeof(RimTalkBridge), "UpdatePayload_Postfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null);
				Log.Message("[RimTalk-ExpandActions] Hooked the ApiHistory raw-payload patch");
			}
		}
		catch (Exception ex)
		{
			Log.Message("[RimTalk-ExpandActions] Skipped the cleaning/capture patches (non-fatal): " + ex.Message);
		}
	}

	private static void UpdatePayload_Postfix(object payload)
	{
		try
		{
			if (payload == null)
			{
				return;
			}
			string text = AccessTools.Property(payload.GetType(), "Response")?.GetValue(payload, null) as string;
			if (!string.IsNullOrEmpty(text) && LLMTagParser.ContainsTag(text))
			{
				lock (_payloadLock)
				{
				}
				RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
				if (settings != null && settings.enableDetailedLogging)
				{
					Log.Message("[RimTalkBridge] Action tag seen in the raw API payload (the raw-payload fallback is turned off in this English build; tags are read from each line's text)");
				}
			}
		}
		catch
		{
		}
	}

	private static string ConsumeStreamActionTag()
	{
		lock (_payloadLock)
		{
			string lastStreamActionTag = _lastStreamActionTag;
			_lastStreamActionTag = null;
			return lastStreamActionTag;
		}
	}

	private static void ToGameStringFromPOV_Worker_Postfix(ref string __result)
	{
		try
		{
			if (!string.IsNullOrEmpty(__result) && LLMTagParser.ContainsTag(__result))
			{
				__result = LLMTagParser.RemoveTags(__result);
			}
		}
		catch
		{
		}
	}

	private static void AddMessageHistory_Prefix(ref string response)
	{
		try
		{
			if (string.IsNullOrEmpty(response) || !LLMTagParser.ContainsTag(response))
			{
				return;
			}
			lock (_payloadLock)
			{
				if (string.IsNullOrEmpty(_lastStreamActionTag))
				{
					_ = response;
				}
			}
			response = LLMTagParser.RemoveTags(response);
		}
		catch
		{
		}
	}
}
