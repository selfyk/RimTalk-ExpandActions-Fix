using System;
using System.Collections.Generic;
using RimTalkExpandActions.Memory.Actions;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.Memory.AI;

public static class ActionExecutor
{

	private static readonly Dictionary<int, int> _lastInspireFightTickByPawn = new Dictionary<int, int>();
	private const int InspireFightCooldownTicks = 60000;

	private static readonly Dictionary<string, int> _lastIntentTickByPawn = new Dictionary<string, int>();
	private const int ActionIntentCooldownTicks = 900; // ~15 seconds at 1x speed
	private const int HaulCooldownTicks = 300; // ~5 seconds per haul target

	public static void ResetCooldowns()
	{
		_lastIntentTickByPawn.Clear();
		_lastInspireFightTickByPawn.Clear();
	}

	private static string NormalizeCooldownKey(Pawn pawn, string intentGroup, string targetArg = null)
	{
		string normalizedGroup = string.IsNullOrWhiteSpace(intentGroup) ? "generic" : intentGroup.Trim().ToLowerInvariant();
		string normalizedArg = string.IsNullOrWhiteSpace(targetArg) ? "any" : targetArg.Trim().ToLowerInvariant();
		return $"{pawn.thingIDNumber}:{normalizedGroup}:{normalizedArg}";
	}

	private static bool IsIntentOnCooldown(Pawn pawn, string intentGroup, int cooldownTicks = ActionIntentCooldownTicks, string targetArg = null)
	{
		return IsIntentOnCooldown(pawn, intentGroup, out _, cooldownTicks, targetArg);
	}

	private static bool IsIntentOnCooldown(Pawn pawn, string intentGroup, out int remainingTicks, int cooldownTicks = ActionIntentCooldownTicks, string targetArg = null)
	{
		remainingTicks = 0;
		if (pawn == null || Find.TickManager == null)
		{
			return false;
		}

		int now = Find.TickManager.TicksGame;
		string key = NormalizeCooldownKey(pawn, intentGroup, targetArg);
		if (_lastIntentTickByPawn.TryGetValue(key, out int lastTick))
		{
			int elapsed = now - lastTick;
			if (elapsed >= 0 && elapsed < cooldownTicks)
			{
				remainingTicks = cooldownTicks - elapsed;
				return true;
			}
		}

		return false;
	}

	private static void StampIntentCooldown(Pawn pawn, string intentGroup, string targetArg = null)
	{
		if (pawn == null || Find.TickManager == null)
		{
			return;
		}

		string key = NormalizeCooldownKey(pawn, intentGroup, targetArg);
		_lastIntentTickByPawn[key] = Find.TickManager.TicksGame;
	}

	public static void Execute(string intentName, Pawn speaker, Pawn listener)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(intentName))
			{
				Log.Error("[RimTalk-ExpandActions] ActionExecutor: intentName is empty");
				return;
			}
			if (speaker == null)
			{
				Log.Error("[RimTalk-ExpandActions] ActionExecutor: speaker is null");
				return;
			}
			string[] array = new string[6]
			{
				"[RimTalk-ExpandActions] ActionExecutor: executing intent '",
				intentName,
				"', speaker=",
				speaker.Name.ToStringShort,
				", listener=",
				null
			};
			object obj;
			if (listener == null)
			{
				obj = null;
			}
			else
			{
				Name name = listener.Name;
				obj = ((name != null) ? name.ToStringShort : null);
			}
			if (obj == null)
			{
				obj = "null (will be picked automatically)";
			}
			array[5] = (string)obj;
			Log.Message(string.Concat(array));
			string baseIntent = intentName.ToLower().Trim();
			string intentArg = null;
			int intentCount = 1;
			int colonIndex = baseIntent.IndexOf(':');
			if (colonIndex > 0)
			{
				intentArg = baseIntent.Substring(colonIndex + 1).Trim();
				if (int.TryParse(intentArg, out int parsedCount) && parsedCount > 0)
				{
					intentCount = parsedCount;
					intentArg = null; // chop_wood:3, or haul_items:3 (all items)
				}
				else
				{
					int countSeparator = intentArg.LastIndexOf(':');
					if (countSeparator > 0 &&
						int.TryParse(intentArg.Substring(countSeparator + 1), out int parsedSuffixCount) &&
						parsedSuffixCount > 0)
					{
						intentCount = parsedSuffixCount;
						intentArg = intentArg.Substring(0, countSeparator).Trim(); // wood:3 -> wood
					}
				}
				baseIntent = baseIntent.Substring(0, colonIndex).Trim();
			}

			int requestedCount = intentCount;
			int limit = Math.Max(1, Math.Min(20,
				RimTalkExpandActionsMod.Settings?.maxQueuedTargetsPerAction ?? 10));
			if (intentCount > limit)
			{
				Log.Warning($"[RimTalk-ExpandActions] {baseIntent} request capped: {intentCount} -> {limit}");
				Messages.Message($"Action quantity limited to {limit} (requested {requestedCount}).",
					speaker, MessageTypeDefOf.RejectInput, false);
				intentCount = limit;
			}

			switch (baseIntent)
			{
				case "recruit_agree":
				case "recruit":
					ExecuteRecruitAgree(speaker, listener);
					break;
				case "drop_weapon":
				case "surrender":
					ExecuteDropWeapon(speaker, listener);
					break;
				case "romance":
				case "romance_accept":
					ExecuteRomanceAccept(speaker, listener);
					break;
				case "romance_breakup":
					ExecuteRomanceBreakup(speaker, listener);
					break;
				case "force_rest":
					ExecuteForceRest(speaker, listener);
					break;
				case "inspire_fight":
					ExecuteInspireFight(speaker, listener);
					break;
				case "inspire_work":
					ExecuteInspireWork(speaker, listener);
					break;
				case "give_item":
					ExecuteGiveItem(speaker, listener);
					break;
				case "social_dining":
					ExecuteSocialDining(speaker, listener);
					break;
				case "social_relax":
				case "relax":
					ExecuteSocialRelax(speaker, listener);
					break;
				case "chop_wood":
				case "cut_plants":
				case "cut_tree":
					ExecuteChopWood(speaker, intentCount);
					break;
				case "mine_rock":
				case "mine":
				case "mining":
					ExecuteMine(speaker);
					break;
				case "clean_filth":
				case "clean":
				case "cleaning":
					ExecuteClean(speaker);
					break;
				case "firefight":
				case "extinguish_fire":
					ExecuteExtinguishFire(speaker);
					break;
				case "hauling":
				case "haul_items":
				case "haul":
					ExecuteHaul(speaker, intentArg, intentCount);
					break;
				case "repair_building":
				case "repair":
					ExecuteRepair(speaker);
					break;
				case "cooking":
				case "cook_meal":
				case "cook":
					ExecuteCook(speaker);
					break;
				case "harvest_crops":
				case "harvest":
					ExecuteHarvest(speaker);
					break;
				case "tend_patient":
				case "tend":
				case "doctor":
					ExecuteTend(speaker, listener);
					break;
				case "do_research":
				case "research":
					ExecuteResearch(speaker);
					break;
				case "craft_item":
					ExecuteCraft(speaker, intentArg, intentCount);
					break;
				default:
					Log.Warning("[RimTalk-ExpandActions] ActionExecutor: unknown intent name '" + intentName + "'");
					break;
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ActionExecutor.Execute failed: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	private static void ExecuteDropWeapon(Pawn speaker, Pawn listener)
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Name name = speaker.Name;
			Log.Message("[RimTalk-ExpandActions] ★ Triggering disarm: " + (((name != null) ? name.ToStringShort : null) ?? ((Entity)speaker).LabelShort) + " drops their weapon");
			RimTalkActions.ExecuteDropWeapon(speaker);
			ShowVisualFeedback(speaker, "[Drops weapon]", new Color(1f, 0.8f, 0.4f));
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteDropWeapon failed: " + ex.Message);
		}
	}

	private static void ExecuteRecruitAgree(Pawn speaker, Pawn listener)
	{
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (((Thing)speaker).Faction == Faction.OfPlayer)
			{
				Log.Message("[RimTalk-ExpandActions] " + speaker.Name.ToStringShort + " already belongs to the player's colony; no need to recruit");
				return;
			}
			if (listener == null)
			{
				listener = FindAnyColonist(speaker);
				if (listener == null)
				{
					Log.Warning("[RimTalk-ExpandActions] No recruiter could be found; recruitment failed");
					return;
				}
				Log.Message("[RimTalk-ExpandActions] Automatically picked recruiter: " + listener.Name.ToStringShort);
			}
			Log.Message("[RimTalk-ExpandActions] ★ Triggering recruitment: " + speaker.Name.ToStringShort + " agrees to join");
			RimTalkActions.ExecuteRecruit(speaker, listener);
			ShowVisualFeedback(speaker, "[Agrees to join]", Color.green);
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteRecruitAgree failed: " + ex.Message);
		}
	}

	private static void ExecuteRomanceAccept(Pawn speaker, Pawn listener)
	{
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (listener == null)
			{
				listener = null;
				if (listener == null)
				{
					Log.Warning("[RimTalk-ExpandActions] romance_accept ignored: no partner was named (in this build romance is only applied from the debug panel, with a target chosen)");
					return;
				}
				Log.Message("[RimTalk-ExpandActions] Automatically picked romance partner: " + listener.Name.ToStringShort);
			}
			if (speaker.relations.DirectRelationExists(PawnRelationDefOf.Lover, listener))
			{
				Log.Message("[RimTalk-ExpandActions] " + speaker.Name.ToStringShort + " and " + listener.Name.ToStringShort + " are already lovers");
			}
			else
			{
				Log.Message("[RimTalk-ExpandActions] ★ Triggering romance: " + speaker.Name.ToStringShort + " accepts the confession");
				RimTalkActions.ExecuteRomanceChange(listener, speaker, "new_lover");
				ShowVisualFeedback(speaker, "[Smitten]", new Color(1f, 0.5f, 0.5f));
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteRomanceAccept failed: " + ex.Message);
		}
	}

	private static void ExecuteRomanceBreakup(Pawn speaker, Pawn listener)
	{
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (listener == null)
			{
				listener = null;
				if (listener == null)
				{
					Log.Warning("[RimTalk-ExpandActions] romance_breakup ignored: no partner was named (in this build a break-up is only applied from the debug panel, with a target chosen)");
					return;
				}
			}
			if (!speaker.relations.DirectRelationExists(PawnRelationDefOf.Lover, listener))
			{
				Log.Message("[RimTalk-ExpandActions] " + speaker.Name.ToStringShort + " and " + listener.Name.ToStringShort + " are not lovers");
			}
			else
			{
				Log.Message("[RimTalk-ExpandActions] ★ Triggering break-up: " + speaker.Name.ToStringShort + " breaks up");
				RimTalkActions.ExecuteRomanceChange(speaker, listener, "breakup");
				ShowVisualFeedback(speaker, "[Break-up]", new Color(0.7f, 0.7f, 0.7f));
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteRomanceBreakup failed: " + ex.Message);
		}
	}

	private static void ExecuteForceRest(Pawn speaker, Pawn listener)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Log.Message("[RimTalk-ExpandActions] ★ Triggering rest: " + speaker.Name.ToStringShort + " goes to rest");
			RimTalkActions.ExecuteRest(speaker, immediate: false);
			ShowVisualFeedback(speaker, "[Going to rest]", new Color(0.6f, 0.8f, 1f));
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteForceRest failed: " + ex.Message);
		}
	}

	private static void ExecuteInspireFight(Pawn speaker, Pawn listener)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			int now = Find.TickManager.TicksGame;
			int pawnId = speaker.thingIDNumber;
			if (_lastInspireFightTickByPawn.TryGetValue(pawnId, out int lastTick) && now - lastTick < InspireFightCooldownTicks)
			{
				// Notify player visually when inspire_fight is blocked by cooldown.
				Log.Message($"[RimTalk-ExpandActions] Skipped inspire_fight for {speaker.Name.ToStringShort} (on cooldown)");
				ShowVisualFeedback(speaker, "[Inspire on cooldown]", new Color(0.8f, 0.8f, 0.4f));
				return;
			}
			_lastInspireFightTickByPawn[pawnId] = now;

			Log.Message("[RimTalk-ExpandActions] ★ Triggering combat inspiration: " + speaker.Name.ToStringShort);
			RimTalkActions.ExecuteInspiration(speaker, "frenzy_shoot");
			ShowVisualFeedback(speaker, "[Fired up to fight]", new Color(1f, 0.3f, 0.3f));
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteInspireFight failed: " + ex.Message);
		}
	}

	private static void ExecuteInspireWork(Pawn speaker, Pawn listener)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Log.Message("[RimTalk-ExpandActions] ★ Triggering work inspiration: " + speaker.Name.ToStringShort);
			RimTalkActions.ExecuteInspiration(speaker, "frenzy_work");
			ShowVisualFeedback(speaker, "[Fired up to work]", new Color(1f, 0.8f, 0.2f));
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteInspireWork failed: " + ex.Message);
		}
	}

	private static void ExecuteGiveItem(Pawn speaker, Pawn listener)
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (listener == null)
			{
				listener = FindAnyColonist(speaker);
				if (listener == null)
				{
					Log.Warning("[RimTalk-ExpandActions] No recipient could be found; gift failed");
					return;
				}
			}
			Log.Message("[RimTalk-ExpandActions] ★ Triggering gift: " + speaker.Name.ToStringShort + " gives an item");
			RimTalkActions.ExecuteGift(speaker, "");
			ShowVisualFeedback(speaker, "[Gift]", new Color(1f, 0.7f, 1f));
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteGiveItem failed: " + ex.Message);
		}
	}

	private static void ExecuteSocialDining(Pawn speaker, Pawn listener)
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (listener == null)
			{
				listener = FindAnyColonist(speaker);
				if (listener == null)
				{
					Log.Warning("[RimTalk-ExpandActions] No dining partner could be found; action failed");
					return;
				}
			}
			Log.Message("[RimTalk-ExpandActions] ★ Triggering shared meal: " + speaker.Name.ToStringShort + " and " + listener.Name.ToStringShort);
			RimTalkActions.ExecuteSocialDining(speaker, listener);
			ShowVisualFeedback(speaker, "[Eating together]", new Color(1f, 0.9f, 0.5f));
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteSocialDining failed: " + ex.Message);
		}
	}

	private static void ExecuteSocialRelax(Pawn speaker, Pawn listener)
	{
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			List<Pawn> list = new List<Pawn> { speaker };
			if (listener != null)
			{
				list.Add(listener);
			}
			else
			{
				Pawn val = FindAnyColonist(speaker);
				if (val != null)
				{
					list.Add(val);
				}
			}
			if (list.Count < 2)
			{
				Log.Warning("[RimTalk-ExpandActions] Social relaxation needs at least 2 pawns");
				return;
			}
			Log.Message($"[RimTalk-ExpandActions] ★ Triggering social relaxation: {list.Count} pawn(s)");
			RimTalkActions.ExecuteSocialRelax(speaker, list);
			ShowVisualFeedback(speaker, "[Relaxing]", new Color(0.5f, 1f, 0.8f));
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteSocialRelax failed: " + ex.Message);
		}
	}

	private static void ShowVisualFeedback(Pawn pawn, string text, Color color)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (pawn != null && ((Thing)pawn).Spawned)
			{
				MoteMaker.ThrowText(((Thing)pawn).DrawPos + new Vector3(0f, 0f, 0.5f), ((Thing)pawn).Map, text, color, 3.5f);
				RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
				if (settings != null && settings.enableDetailedLogging)
				{
					Log.Message($"[RimTalk-ExpandActions] Showing visual feedback: {text} (colour: {color})");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ShowVisualFeedback failed: " + ex.Message);
		}
	}

	private static Pawn FindAnyColonist(Pawn speaker)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (((speaker != null) ? ((Thing)speaker).Map : null) == null)
			{
				return null;
			}
			Pawn result = null;
			float num = float.MaxValue;
			foreach (Pawn item in ((Thing)speaker).Map.mapPawns.FreeColonistsSpawned)
			{
				if (IsValidColonistForAction(item, speaker))
				{
					float num2 = IntVec3Utility.DistanceTo(((Thing)speaker).Position, ((Thing)item).Position);
					if (num2 < num)
					{
						num = num2;
						result = item;
					}
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] FindAnyColonist failed: " + ex.Message);
			return null;
		}
	}

	private static bool TryWakeAndClearBedJob(Pawn speaker)
	{
		if (speaker == null || speaker.Dead || speaker.Downed || !speaker.Spawned)
			return false;

		if (speaker.InBed() || speaker.jobs?.curDriver is JobDriver_LayDown || speaker.jobs?.curJob?.def == JobDefOf.LayDown)
		{
			speaker.jobs?.EndCurrentJob(JobCondition.InterruptForced, false, false);
		}
		return true;
	}

	private static void ExecuteChopWood(Pawn speaker, int count = 1)
	{
		string orderArg = count > 1 ? count.ToString() : null;
		if (PendingOrderTracker.HasActiveOrder(speaker, "chop_wood", orderArg))
		{
			Log.Message($"[RimTalk-ExpandActions] Ignored duplicate chop_wood:{count} for {speaker?.Name?.ToStringShort}; matching order is still active");
			return;
		}

		if (IsIntentOnCooldown(speaker, "chop_wood", out int remainingTicks, ActionIntentCooldownTicks, "any"))
		{
			Log.Message($"[RimTalk-ExpandActions] Skipped chop_wood:{count} for {speaker?.Name?.ToStringShort} (on cooldown: {remainingTicks} ticks left)");
			return;
		}

		// Do not force sleeping pawns awake; queue the order until they wake up naturally
		if (speaker.InBed() || speaker.jobs?.curDriver is JobDriver_LayDown || speaker.jobs?.curJob?.def == JobDefOf.LayDown)
		{
			PendingOrderTracker.SetOrder(speaker, "chop_wood", orderArg, PendingOrderTracker.OrderStatus.WaitingToWake, "sleeping");
			ShowVisualFeedback(speaker, "[Will chop after waking]", new Color(0.7f, 0.8f, 1f));
			return;
		}

		bool started = WorkActionsUtility.ExecuteChopWood(speaker, count, out int queued);
		if (started)
		{
			StampIntentCooldown(speaker, "chop_wood", "any");
			PendingOrderTracker.SetOrder(speaker, "chop_wood", orderArg, PendingOrderTracker.OrderStatus.Active);
			ShowVisualFeedback(speaker, count > 1 ? $"[Chopping {queued}/{count} trees]" : "[Off to chop wood]", new Color(0.3f, 0.9f, 0.3f));
			if (queued < count)
			{
				TryQueueFollowUpNote(speaker, $"I could only queue {queued} of the {count} requested trees to chop.");
			}
		}
		else
		{
			PendingOrderTracker.SetOrder(speaker, "chop_wood", orderArg, PendingOrderTracker.OrderStatus.FailedNotFound, "no valid target");
			Log.Warning($"[RimTalk-ExpandActions] ExecuteChopWood failed: WorkActionsUtility.ExecuteChopWood returned false for {speaker.Name.ToStringShort}");
			ShowVisualFeedback(speaker, "[Chop skipped: no valid target]", new Color(1f, 0.4f, 0.4f));
			TryQueueFollowUpNote(speaker, "I couldn't find a reachable grown tree to chop nearby.");
		}
	}

	private static void ExecuteMine(Pawn speaker)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (WorkActionsUtility.ExecuteMine(speaker))
		{
			ShowVisualFeedback(speaker, "[Off to mine]", new Color(0.8f, 0.6f, 0.4f));
		}
	}

	private static void ExecuteClean(Pawn speaker)
	{
		if (IsIntentOnCooldown(speaker, "clean_filth"))
		{
			Log.Message($"[RimTalk-ExpandActions] Skipped clean_filth for {speaker?.Name?.ToStringShort} (on cooldown)");
			return;
		}

		if (!TryWakeAndClearBedJob(speaker))
		{
			return;
		}

		if (WorkActionsUtility.ExecuteClean(speaker))
		{
			PendingOrderTracker.SetOrder(speaker, "clean_filth", null, PendingOrderTracker.OrderStatus.Active);
			ShowVisualFeedback(speaker, "[Off to clean]", new Color(0.5f, 0.9f, 0.9f));
		}
	}

	private static void ExecuteExtinguishFire(Pawn speaker)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (WorkActionsUtility.ExecuteExtinguishFire(speaker))
		{
			ShowVisualFeedback(speaker, "[Off to fight the fire]", new Color(1f, 0.3f, 0.2f));
		}
	}

	private static void ExecuteHaul(Pawn speaker, string targetItemName = null, int targetCount = 1)
	{
		string haulArg = string.IsNullOrWhiteSpace(targetItemName) ? "any" : targetItemName.Trim();
		string orderArg = targetCount > 1
			? $"{targetItemName ?? string.Empty}:{targetCount}".TrimStart(':')
			: targetItemName;
		if (IsIntentOnCooldown(speaker, "haul_items", out int remainingTicks, HaulCooldownTicks, haulArg))
		{
			Log.Message($"[RimTalk-ExpandActions] Skipped haul_items:{haulArg} for {speaker?.Name?.ToStringShort} (on cooldown: {remainingTicks} ticks left)");
			return;
		}

		// Do not force sleeping pawns awake; queue the order until they wake up naturally
		if (speaker.InBed() || speaker.jobs?.curDriver is JobDriver_LayDown || speaker.jobs?.curJob?.def == JobDefOf.LayDown)
		{
			PendingOrderTracker.SetOrder(speaker, "haul_items", orderArg, PendingOrderTracker.OrderStatus.WaitingToWake, "sleeping");
			ShowVisualFeedback(speaker, "[Will haul after waking]", new Color(0.7f, 0.8f, 1f));
			return;
		}

		StampIntentCooldown(speaker, "haul_items", haulArg);

		// Show feedback for both success and failure so silent skips are visible.
		int queued = WorkActionsUtility.ExecuteHaul(speaker, targetItemName, targetCount, out string haulFailureReason);
		if (queued > 0)
		{
			PendingOrderTracker.SetOrder(speaker, "haul_items", orderArg, PendingOrderTracker.OrderStatus.Active);
			ShowVisualFeedback(speaker, targetCount > 1
				? $"[Hauling {queued}/{targetCount} {targetItemName ?? "items"}]"
				: string.IsNullOrWhiteSpace(targetItemName) ? "[Off to haul]" : $"[Off to haul {targetItemName}]",
				new Color(0.9f, 0.9f, 0.4f));
			if (queued < targetCount)
			{
				TryQueueFollowUpNote(speaker, haulFailureReason);
			}
		}
		else
		{
			PendingOrderTracker.SetOrder(speaker, "haul_items", orderArg, PendingOrderTracker.OrderStatus.FailedNotFound, haulFailureReason);
			ShowVisualFeedback(speaker, string.IsNullOrWhiteSpace(targetItemName) ? "[Haul skipped: no valid target]" : $"[No {targetItemName} to haul]", new Color(1f, 0.4f, 0.4f));
			TryQueueFollowUpNote(speaker, haulFailureReason);
		}
	}

	private static void ExecuteRepair(Pawn speaker)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (WorkActionsUtility.ExecuteRepair(speaker))
		{
			ShowVisualFeedback(speaker, "[Off to repair]", new Color(0.7f, 0.9f, 0.9f));
		}
	}

	private static void ExecuteCook(Pawn speaker)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (WorkActionsUtility.ExecuteCook(speaker))
		{
			ShowVisualFeedback(speaker, "[Off to cook]", new Color(1f, 0.7f, 0.3f));
		}
	}

	private static void ExecuteHarvest(Pawn speaker)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (WorkActionsUtility.ExecuteHarvest(speaker))
		{
			ShowVisualFeedback(speaker, "[Off to harvest]", new Color(0.4f, 0.9f, 0.4f));
		}
	}

	private static void ExecuteTend(Pawn speaker, Pawn listener)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		if (WorkActionsUtility.ExecuteTend(speaker, listener))
		{
			ShowVisualFeedback(speaker, "[Off to tend]", new Color(0.3f, 1f, 0.8f));
		}
	}

	private static void ExecuteResearch(Pawn speaker)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (WorkActionsUtility.ExecuteResearch(speaker))
		{
			ShowVisualFeedback(speaker, "[Off to research]", new Color(0.6f, 0.6f, 1f));
		}
	}

	private static void ExecuteCraft(Pawn speaker, string itemName, int targetCount)
	{
		if (IsIntentOnCooldown(speaker, "craft_item", targetArg: itemName))
		{
			Log.Message($"[RimTalk-ExpandActions] Skipped craft_item:{itemName} for {speaker?.Name?.ToStringShort} (on cooldown)");
			return;
		}

		if (WorkActionsUtility.ExecuteCraft(speaker, itemName, targetCount, out string reason))
		{
			StampIntentCooldown(speaker, "craft_item", itemName);
			ShowVisualFeedback(speaker, $"[Crafting {itemName} to target {targetCount}]", new Color(0.8f, 0.8f, 1f));
			return;
		}

		ShowVisualFeedback(speaker, $"[Could not craft {itemName}]", new Color(1f, 0.4f, 0.4f));
		TryQueueFollowUpNote(speaker, reason);
	}

	private static bool IsValidColonistForAction(Pawn colonist, Pawn speaker)
	{
		if (colonist == null || colonist == speaker)
		{
			return false;
		}
		if (colonist.Dead || colonist.Downed)
		{
			return false;
		}
		if (!((Thing)colonist).Spawned)
		{
			return false;
		}
		if (colonist.IsPrisoner)
		{
			return false;
		}
		if (colonist.IsSlaveOfColony)
		{
			return false;
		}
		if (colonist.InMentalState)
		{
			return false;
		}
		return true;
	}

	private static void TryQueueFollowUpNote(Pawn speaker, string note)
	{
		if (speaker == null || string.IsNullOrWhiteSpace(note)) return;
		try
		{
			var talkServiceType = HarmonyLib.AccessTools.TypeByName("RimTalk.Service.TalkService");
			var talkRequestType = HarmonyLib.AccessTools.TypeByName("RimTalk.Data.TalkRequest");
			var talkTypeEnum = HarmonyLib.AccessTools.TypeByName("RimTalk.Source.Data.TalkType");
			if (talkServiceType == null || talkRequestType == null || talkTypeEnum == null)
			{
				Log.Warning($"[RimTalk-ExpandActions] Follow-up note unavailable: " +
					$"TalkService={talkServiceType != null}, TalkRequest={talkRequestType != null}, " +
					$"TalkType={talkTypeEnum != null}");
				return;
			}

			var generateTalk = HarmonyLib.AccessTools.Method(talkServiceType, "GenerateTalk", new Type[] { talkRequestType });
			var ctor = talkRequestType.GetConstructor(new Type[] { typeof(string), typeof(Pawn), typeof(Pawn), talkTypeEnum });
			if (generateTalk == null || ctor == null)
			{
				Log.Warning($"[RimTalk-ExpandActions] Follow-up note unavailable: GenerateTalk={generateTalk != null}, TalkRequest constructor={ctor != null}");
				return;
			}

			object talkTypeUser = Enum.Parse(talkTypeEnum, "User");
			object instance = generateTalk.IsStatic
				? null
				: (HarmonyLib.AccessTools.Property(talkServiceType, "Instance")?.GetValue(null)
					?? HarmonyLib.AccessTools.Field(talkServiceType, "Instance")?.GetValue(null));
			if (!generateTalk.IsStatic && instance == null)
			{
				Log.Warning("[RimTalk-ExpandActions] Follow-up note unavailable: TalkService.Instance is null");
				return;
			}

			object req = ctor.Invoke(new object[] { note, speaker, null, talkTypeUser });
			generateTalk.Invoke(instance, new object[] { req });
			Log.Message("[RimTalk-ExpandActions] Follow-up note submitted to RimTalk for " + speaker.LabelShort);
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] Follow-up note failed: " + ex);
		}
	}

}
