using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimTalkExpandActions.Patches;

[HarmonyPatch(typeof(Pawn), "GetFloatMenuOptions")]
public static class PawnContextMenuPatch
{
	private static bool initialized;

	private static bool rimTalkAvailable;

	private static Type talkServiceType;

	private static Type talkRequestType;

	private static Type talkTypeEnum;

	private static MethodInfo generateTalkMethod;

	private static MethodInfo addToQueueFirstMethod;

	private static FieldInfo talkQueueField;

	private static object talkTypeUser;

	public static bool IsRimTalkAvailable
	{
		get
		{
			if (!initialized)
			{
				Initialize();
			}
			return rimTalkAvailable;
		}
	}

	private static void Initialize()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		try
		{
			talkServiceType = AccessTools.TypeByName("RimTalk.Service.TalkService");
			talkRequestType = AccessTools.TypeByName("RimTalk.Data.TalkRequest");
			talkTypeEnum = AccessTools.TypeByName("RimTalk.Source.Data.TalkType");
			if (talkServiceType == null || talkRequestType == null || talkTypeEnum == null)
			{
				Log.Message("[RimTalk-ExpandActions] PawnContextMenuPatch: RimTalk types not found");
				return;
			}
			talkTypeUser = Enum.Parse(talkTypeEnum, "User");
			generateTalkMethod = AccessTools.Method(talkServiceType, "GenerateTalk", new Type[1] { talkRequestType }, (Type[])null);
			string[] array = new string[7] { "AddToQueueFirst", "InsertFirst", "InsertToFront", "AddFirst", "EnqueueFirst", "PushFront", "AddPriority" };
			foreach (string text in array)
			{
				addToQueueFirstMethod = AccessTools.Method(talkServiceType, text, (Type[])null, (Type[])null);
				if (addToQueueFirstMethod != null)
				{
					Log.Message("[RimTalk-ExpandActions] Found priority-enqueue method: " + text);
					break;
				}
			}
			array = new string[8] { "_requestQueue", "_talkQueue", "requestQueue", "talkQueue", "TalkQueue", "RequestQueue", "_queue", "queue" };
			foreach (string text2 in array)
			{
				talkQueueField = AccessTools.Field(talkServiceType, text2);
				if (talkQueueField != null)
				{
					Log.Message("[RimTalk-ExpandActions] Found queue field: " + text2);
					break;
				}
			}
			rimTalkAvailable = generateTalkMethod != null;
			if (rimTalkAvailable)
			{
				Log.Message("[RimTalk-ExpandActions] PawnContextMenuPatch: initialised");
			}
		}
		catch (Exception ex)
		{
			Log.Warning("[RimTalk-ExpandActions] PawnContextMenuPatch initialisation failed: " + ex.Message);
		}
	}

	public static void Postfix(Pawn __instance, Pawn selPawn, ref IEnumerable<FloatMenuOption> __result)
	{
		try
		{
			if (!initialized)
			{
				Initialize();
			}
			if (rimTalkAvailable && __instance != null && __instance.RaceProps != null && __instance.RaceProps.Humanlike && (__instance.IsColonist || __instance.IsPrisonerOfColony) && !__instance.Dead)
			{
				Pawn targetPawn = __instance;
				FloatMenuOption item = new FloatMenuOption("Talk now (RimTalk)", (Action)(() =>
				{
					TryAddToPriorityQueue(targetPawn);
				}), (MenuOptionPriority)4, (Action<Rect>)null, (Thing)null, 0f, (Func<Rect, bool>)null, (WorldObject)null, true, 0);
				List<FloatMenuOption> list = new List<FloatMenuOption>(__result);
				list.Add(item);
				__result = list;
			}
		}
		catch (Exception ex)
		{
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			if (settings != null && settings.enableDetailedLogging)
			{
				Log.Warning("[RimTalk-ExpandActions] PawnContextMenuPatch error: " + ex.Message);
			}
		}
	}

	private static Pawn FindNearbyPawn(Pawn initiator, float maxDistance = 10f)
	{
		if (((initiator != null) ? ((Thing)initiator).Map : null) == null)
		{
			return null;
		}
		Pawn result = null;
		float num = maxDistance * maxDistance;
		foreach (Pawn item in ((Thing)initiator).Map.mapPawns.AllPawnsSpawned)
		{
			if (item != initiator && item.RaceProps != null && item.RaceProps.Humanlike && !item.Dead && !item.Downed)
			{
				IntVec3 val = ((Thing)item).Position - ((Thing)initiator).Position;
				float num2 = val.LengthHorizontalSquared;
				if (num2 < num)
				{
					num = num2;
					result = item;
				}
			}
		}
		return result;
	}

	private static void TryAddToPriorityQueue(Pawn targetPawn)
	{
		try
		{
			if (!rimTalkAvailable)
			{
				Messages.Message("RimTalk is not ready", MessageTypeDefOf.RejectInput, false);
				return;
			}
			Pawn val = FindNearbyPawn(targetPawn);
			ConstructorInfo constructor = talkRequestType.GetConstructor(new Type[4]
			{
				typeof(string),
				typeof(Pawn),
				typeof(Pawn),
				talkTypeEnum
			});
			if (constructor == null)
			{
				Log.Warning("[RimTalk-ExpandActions] TalkRequest constructor not found");
				return;
			}
			string text = "";
			object obj = constructor.Invoke(new object[4] { text, targetPawn, val, talkTypeUser });
			if (val != null)
			{
				Log.Message("[RimTalk-ExpandActions] " + ((Entity)targetPawn).LabelShort + " will talk with " + ((Entity)val).LabelShort + ".");
			}
			else
			{
				Log.Message("[RimTalk-ExpandActions] " + ((Entity)targetPawn).LabelShort + " will talk to themself (nobody else is nearby)");
			}
			bool flag = false;
			if (addToQueueFirstMethod != null)
			{
				try
				{
					object obj2 = addToQueueFirstMethod.Invoke(null, new object[1] { obj });
					int num2;
					if (obj2 != null)
					{
						bool flag2 = default;
						int num;
						if (obj2 is bool)
						{
							flag2 = (bool)obj2;
							num = 1;
						}
						else
						{
							num = 0;
						}
						num2 = num & (flag2 ? 1 : 0);
					}
					else
					{
						num2 = 1;
					}
					flag = (byte)num2 != 0;
					if (flag)
					{
						Log.Message("[RimTalk-ExpandActions] " + ((Entity)targetPawn).LabelShort + " was put at the front of the talk queue (priority method)");
					}
				}
				catch (Exception ex)
				{
					Log.Warning("[RimTalk-ExpandActions] Priority-enqueue call failed: " + ex.Message);
				}
			}
			if (!flag && talkQueueField != null)
			{
				try
				{
					object value = talkQueueField.GetValue(null);
					if (value != null)
					{
						if (value is IList list)
						{
							list.Insert(0, obj);
							flag = true;
							Log.Message("[RimTalk-ExpandActions] " + ((Entity)targetPawn).LabelShort + " was inserted at the front of the talk queue (IList)");
						}
						else
						{
							MethodInfo method = value.GetType().GetMethod("Insert");
							if (method != null)
							{
								method.Invoke(value, new object[2] { 0, obj });
								flag = true;
								Log.Message("[RimTalk-ExpandActions] " + ((Entity)targetPawn).LabelShort + " was inserted at the front of the talk queue (reflection Insert)");
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Warning("[RimTalk-ExpandActions] Queue operation failed: " + ex2.Message);
				}
			}
			if (!flag && generateTalkMethod != null)
			{
				try
				{
					object obj3 = generateTalkMethod.Invoke(null, new object[1] { obj });
					bool flag3 = default;
					int num3;
					if (obj3 is bool)
					{
						flag3 = (bool)obj3;
						num3 = 1;
					}
					else
					{
						num3 = 0;
					}
					flag = (byte)((uint)num3 & (flag3 ? 1u : 0u)) != 0;
					if (flag)
					{
						Log.Message("[RimTalk-ExpandActions] Directly triggered a conversation for " + ((Entity)targetPawn).LabelShort + ".");
					}
				}
				catch (Exception ex3)
				{
					Log.Warning("[RimTalk-ExpandActions] GenerateTalk call failed: " + ex3.Message);
				}
			}
			if (flag)
			{
				string text2 = ((val != null) ? (" (with " + ((Entity)val).LabelShort + ")") : " (monologue)");
				Messages.Message(((Entity)targetPawn).LabelShort + " was added to the talk queue" + text2, new LookTargets(targetPawn), MessageTypeDefOf.SilentInput, false);
			}
			else
			{
				Messages.Message("Could not add " + ((Entity)targetPawn).LabelShort + " to the talk queue", MessageTypeDefOf.RejectInput, false);
			}
		}
		catch (Exception ex4)
		{
			Log.Error("[RimTalk-ExpandActions] TryAddToPriorityQueue failed: " + ex4.Message + "\n" + ex4.StackTrace);
			Messages.Message("Talk request failed", MessageTypeDefOf.RejectInput, false);
		}
	}
}