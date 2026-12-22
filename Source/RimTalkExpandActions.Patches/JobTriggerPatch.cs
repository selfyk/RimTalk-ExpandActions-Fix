using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.Patches;

[HarmonyPatch(typeof(Pawn_JobTracker), "StartJob")]
public static class JobTriggerPatch
{
	private static bool initialized = false;

	private static bool rimTalkAvailable = false;

	private static Type talkRequestType;

	private static Type talkServiceType;

	private static Type talkTypeEnum;

	private static MethodInfo generateTalkMethod;

	private static ConstructorInfo talkRequestConstructor;

	private static object talkTypeUser;

	private static HashSet<string> cachedTriggerJobs = new HashSet<string>();

	private static int lastTriggerListHash = 0;

	private static readonly Dictionary<int, int> pawnLastTriggerTick = new Dictionary<int, int>();
	private static object lastServiceInstance;
	private static object lastTalkRequest;

	private const int TRIGGER_COOLDOWN_TICKS = 2500;
	public static bool SuppressNextTrigger = false;

	public static void ClearCooldowns()
	{
		pawnLastTriggerTick.Clear();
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
				rimTalkAvailable = false;
				return;
			}
			talkTypeUser = Enum.Parse(talkTypeEnum, "User");
			generateTalkMethod = AccessTools.Method(talkServiceType, "GenerateTalk", new Type[1] { talkRequestType }, (Type[])null);
			talkRequestConstructor = talkRequestType.GetConstructor(new Type[4]
			{
				typeof(string),
				typeof(Pawn),
				typeof(Pawn),
				talkTypeEnum
			});
			if (generateTalkMethod != null && talkRequestConstructor != null)
			{
				rimTalkAvailable = true;
				RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
				if (settings != null && settings.enableDetailedLogging)
				{
					Log.Message("[RimTalk-ExpandActions] JobTriggerPatch: initialised; job-triggered dialogue is enabled");
				}
			}
			else
			{
				rimTalkAvailable = false;
			}
		}
		catch (Exception ex)
		{
			Log.Warning("[RimTalk-ExpandActions] JobTriggerPatch initialisation failed: " + ex.Message);
			rimTalkAvailable = false;
		}
	}

	private static bool IsJobTriggerEnabled(string jobDefName)
	{
		List<string> list = RimTalkExpandActionsMod.Settings?.enabledJobTriggers;
		if (list == null || list.Count == 0)
		{
			cachedTriggerJobs.Clear();
			lastTriggerListHash = 0;
			return false;
		}

		// Compute content-based hash so in-place list edits refresh the cache.
		int contentHash = 17;
		for (int i = 0; i < list.Count; i++)
		{
			contentHash = contentHash * 31 + (list[i]?.GetHashCode() ?? 0);
		}

		if (contentHash != lastTriggerListHash || cachedTriggerJobs.Count != list.Count)
		{
			cachedTriggerJobs.Clear();
			for (int i = 0; i < list.Count; i++)
			{
				if (!string.IsNullOrEmpty(list[i]))
				{
					cachedTriggerJobs.Add(list[i]);
				}
			}
			lastTriggerListHash = contentHash;
		}

		return cachedTriggerJobs.Contains(jobDefName);
	}

	public static void Postfix(Pawn_JobTracker __instance, Job newJob, Pawn ___pawn)
	{
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (SuppressNextTrigger)
			{
				return;
			}
			if (!initialized)
			{
				Initialize();
			}
			if (!rimTalkAvailable || newJob?.def == null || !IsJobTriggerEnabled(((Def)newJob.def).defName))
			{
				return;
			}
			if (___pawn == null || ___pawn.Dead || !((Thing)___pawn).Spawned || ((Thing)___pawn).Map == null)
			{
				return;
			}
			RaceProperties raceProps = ___pawn.RaceProps;
			if (raceProps == null || !raceProps.Humanlike || (!___pawn.IsColonist && !___pawn.IsPrisonerOfColony))
			{
				return;
			}
			int thingIDNumber = ((Thing)___pawn).thingIDNumber;
			int ticksGame = GenTicks.TicksGame;
			if (pawnLastTriggerTick.TryGetValue(thingIDNumber, out var value))
			{
				if (ticksGame < value)
				{
					pawnLastTriggerTick.Remove(thingIDNumber);
				}
				else if (ticksGame - value < 2500)
				{
					return;
				}
			}
			Pawn val = null;
			Thing thing = newJob.targetA.Thing;
			Pawn val2 = (Pawn)(object)((thing is Pawn) ? thing : null);
			if (val2 != null && !val2.Dead)
			{
				val = val2;
			}
			else
			{
				Thing thing2 = newJob.targetB.Thing;
				Pawn val3 = (Pawn)(object)((thing2 is Pawn) ? thing2 : null);
				if (val3 != null && !val3.Dead)
				{
					val = val3;
				}
				else
				{
					Thing thing3 = newJob.targetC.Thing;
					Pawn val4 = (Pawn)(object)((thing3 is Pawn) ? thing3 : null);
					if (val4 != null && !val4.Dead)
					{
						val = val4;
					}
				}
			}
			if (val == null)
			{
				float num = 100f;
				IntVec3 position = ((Thing)___pawn).Position;
				Map map = ((Thing)___pawn).Map;
				foreach (IntVec3 item in GenRadial.RadialCellsAround(position, 10f, true))
				{
					if (!GenGrid.InBounds(item, map))
					{
						continue;
					}
					List<Thing> thingList = GridsUtility.GetThingList(item, map);
					for (int i = 0; i < thingList.Count; i++)
					{
						Thing val5 = thingList[i];
						Pawn val6 = (Pawn)(object)((val5 is Pawn) ? val5 : null);
						if (val6 == null || val6 == ___pawn || !((Thing)val6).Spawned || val6.Dead || val6.Downed)
						{
							continue;
						}
						RaceProperties raceProps2 = val6.RaceProps;
						if (raceProps2 != null && raceProps2.Humanlike)
						{
							IntVec3 val7 = ((Thing)val6).Position - position;
							float num2 = val7.LengthHorizontalSquared;
							if (num2 < num)
							{
								num = num2;
								val = val6;
							}
						}
					}
					if (val != null && num <= 16f)
					{
						break;
					}
				}
			}
			if (TriggerTalkViaReflection(___pawn, val, newJob))
			{
				pawnLastTriggerTick[thingIDNumber] = ticksGame;
			}
		}
		catch (Exception ex)
		{
			RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
			if (settings2 != null && settings2.enableDetailedLogging)
			{
				bool isStatic = generateTalkMethod?.IsStatic ?? false;
				string detail = ex is TargetInvocationException tie && tie.InnerException != null
					? tie.InnerException.Message
					: ex.Message;

				Log.Warning(
					$"[RimTalk-ExpandActions] Failed to trigger dialogue: {detail} " +
					$"(IsStatic={isStatic}, serviceNull={lastServiceInstance == null}, reqNull={lastTalkRequest == null})"
				);
			}
		}
	}

	private static object GetTalkServiceInstance()
	{
		if (talkServiceType == null)
		{
			return null;
		}

		PropertyInfo instanceProp = AccessTools.Property(talkServiceType, "Instance");
		if (instanceProp != null && instanceProp.GetMethod != null && instanceProp.GetMethod.IsStatic)
		{
			return instanceProp.GetValue(null);
		}

		FieldInfo instanceField = AccessTools.Field(talkServiceType, "Instance")
			?? AccessTools.Field(talkServiceType, "instance")
			?? AccessTools.Field(talkServiceType, "_instance");
		if (instanceField != null && instanceField.IsStatic)
		{
			return instanceField.GetValue(null);
		}

		return null;
	}

	private static bool TriggerTalkViaReflection(Pawn pawn, Pawn target, Job job)
	{
		try
		{
			if (talkRequestConstructor == null || generateTalkMethod == null || talkTypeUser == null)
			{
				return false;
			}

			object talkServiceInstance = generateTalkMethod.IsStatic ? null : GetTalkServiceInstance();
			object obj = talkRequestConstructor.Invoke(new object[4] { "", pawn, target, talkTypeUser });
			lastServiceInstance = talkServiceInstance;
			lastTalkRequest = obj;
			if (obj == null || (!generateTalkMethod.IsStatic && talkServiceInstance == null))
			{
				return false;
			}

			// Reset talk state only after confirming the request and service target are valid.
			RimTalkCooldownBypass.ResetPawnTalkState(pawn);
			if (target != null)
			{
				RimTalkCooldownBypass.ResetPawnTalkState(target);
			}

			generateTalkMethod.Invoke(talkServiceInstance, new object[1] { obj });
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			if (settings != null && settings.enableDetailedLogging)
			{
				Log.Message("[RimTalk-ExpandActions] Job-triggered dialogue started: " + ((Entity)pawn).LabelShort + " -> " + ((Def)job.def).defName + ((target != null) ? (" (to " + ((Entity)target).LabelShort + ")") : " (talking to self)"));
			}
			return true;
		}
		catch (Exception ex)
		{
			RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
			if (settings2 != null && settings2.enableDetailedLogging)
			{
				bool isStatic = generateTalkMethod?.IsStatic ?? false;
				string detail = ex is TargetInvocationException tie && tie.InnerException != null
					? tie.InnerException.Message
					: ex.Message;

				Log.Warning(
					$"[RimTalk-ExpandActions] Failed to trigger dialogue: {detail} " +
					$"(IsStatic={isStatic}, serviceNull={lastServiceInstance == null}, reqNull={lastTalkRequest == null})"
				);
			}
		}
		return false;
	}
}