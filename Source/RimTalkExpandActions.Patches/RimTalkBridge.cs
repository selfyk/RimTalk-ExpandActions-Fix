using System;
using System.Reflection;
using System.Linq;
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
			targetMethod = AccessTools.Method(rimTalkServiceType, "AddResponsesToHistory", (Type[])null, (Type[])null);
			if (targetMethod == null)
			{
				Log.Warning("[RimTalk-ExpandActions] RimTalk.Service.TalkService.AddResponsesToHistory method not found");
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

	private static void Postfix(object[] __args)
	{
		try
		{
			if (__args == null || __args.Length == 0 || __args[0] is not System.Collections.IList responses)
			{
				Log.Message("[RimTalkBridge DEBUG] AddResponsesToHistory called, but __args[0] is not IList: " + (__args?[0]?.GetType().FullName ?? "null"));
				return;
			}
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			foreach (object response in responses)
			{
				if (response == null) { continue; }
				var textProp = AccessTools.Property(response.GetType(), "Text");
				string text = textProp?.GetValue(response, null) as string;
				if (string.IsNullOrEmpty(text)) { continue; }
				Type respType = response.GetType();
				string speakerName = AccessTools.Property(respType, "Name")?.GetValue(response, null) as string;
				Pawn pawn = FindPawnByName(speakerName) ??
					AccessTools.Property(respType, "Pawn")?.GetValue(response, null) as Pawn ??
					AccessTools.Property(respType, "Speaker")?.GetValue(response, null) as Pawn ??
					AccessTools.Property(respType, "Initiator")?.GetValue(response, null) as Pawn;

				Log.Message($"[RimTalkBridge DEBUG] Pawn={pawn?.LabelShort ?? "null"} | Type={respType.Name} | RawText={text}");
				if (pawn == null)
				{
					var props = string.Join(", ", respType.GetProperties().Select(p => p.Name));
					var fields = string.Join(", ", respType.GetFields().Select(f => f.Name));
					Log.Warning($"[RimTalkBridge DEBUG] Pawn is null! Props=[{props}] Fields=[{fields}]");
					continue;
				}
				TalkingHeadAnimator.MarkSpeaking(pawn);
				SmartPreInjector.EnsureRegistered();
				LLMTagParser.ParseResult parseResult = LLMTagParser.Parse(text);
				if (parseResult != null && parseResult.Success)
				{
					string actionTag = parseResult.TagValue;
					if (settings == null || settings.IsActionEnabled(actionTag))
					{
						Pawn targetPawn = AccessTools.Property(respType, "TargetPawn")?.GetValue(response, null) as Pawn;
						LLMActionTrigger.TriggerResult triggerResult = LLMActionTrigger.TriggerAction(parseResult, pawn, targetPawn); if (triggerResult.Success) { Log.Message("[RimTalkBridge] AI action executed: " + triggerResult.Message); }
						else { Log.Warning("[RimTalkBridge] AI action failed: " + triggerResult.Message); }
					}
				}
				string cleaned = LLMTagParser.RemoveTags(text);
				if (cleaned != text && textProp != null && textProp.CanWrite) { textProp.SetValue(response, cleaned, null); }
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalkBridge] Error while handling intercepted responses: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	private static Pawn FindPawnByName(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}

		string target = name.Trim();
		return Find.CurrentMap?.mapPawns?.AllPawnsSpawned?.FirstOrDefault(p =>
			p?.Name != null &&
			(string.Equals(p.Name.ToStringShort, target, StringComparison.OrdinalIgnoreCase) ||
			 string.Equals(p.LabelShort, target, StringComparison.OrdinalIgnoreCase)));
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
			MethodInfo methodInfo4 = AccessTools.Method(AccessTools.TypeByName("RimTalk.Service.CustomDialogueService"), "ExecuteDialogue", (Type[])null, (Type[])null);
			if (methodInfo4 != null)
			{
				harmony.Patch((MethodBase)methodInfo4, (HarmonyMethod)null, new HarmonyMethod(typeof(RimTalkBridge), "ExecuteDialogue_Postfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null);
				Log.Message("[RimTalk-ExpandActions] Hooked CustomDialogueService.ExecuteDialogue player-chat debug patch");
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

	private static void ExecuteDialogue_Postfix(Pawn initiator, Pawn recipient, string message)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(message))
			{
				return;
			}
			string from = initiator?.LabelShort ?? "Player";
			string to = recipient?.LabelShort ?? "None";
			Log.Message($"[RimTalkBridge DEBUG] PlayerChat | From={from} -> To={to} | RawText={message}");
		}
		catch
		{
		}
	}
}
