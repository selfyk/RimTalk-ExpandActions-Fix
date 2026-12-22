using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.Memory.Actions;

public static class WorkActionsUtility
{
	private const float DefaultSearchRadius = 45f;

	public static bool ExecuteChopWood(Pawn pawn, int count = 1)
		=> ExecuteChopWood(pawn, count, out _);

	public static bool ExecuteChopWood(Pawn pawn, int count, out int queued)
	{
		queued = 0;
		// Ensure the pawn is alive, spawned, and on a valid map
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		if (pawn.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting))
		{
			Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} cannot chop wood: PlantCutting is disabled.");
			Messages.Message(
				$"{pawn.LabelShort} is incapable of cutting plants.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
			return false;
		}

		int limit = Math.Max(1, Math.Min(20,
			RimTalkExpandActionsMod.Settings?.maxQueuedTargetsPerAction ?? 10));
		int targetCount = Math.Min(Math.Max(1, count), limit);
		HashSet<Thing> pickedTrees = new HashSet<Thing>();

		for (int i = 0; i < targetCount; i++)
		{
			Thing targetTree = GenClosest.ClosestThingReachable(
				pawn.Position,
				pawn.Map,
				ThingRequest.ForGroup(ThingRequestGroup.Plant),
				PathEndMode.Touch,
				TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
				DefaultSearchRadius,
				t =>
				{
					if (t is not Plant plant || plant.def.plant == null || !plant.def.plant.IsTree)
					{
						return false;
					}

					return !pickedTrees.Contains(plant)
						&& plant.HarvestableNow
						&& !IsProtectedTree(plant.def.defName)
						&& !ForbidUtility.IsForbidden(plant, pawn)
						&& ReservationUtility.CanReserve(pawn, plant, 1, -1, null, false);
				});

			if (targetTree is not Plant validPlant || validPlant.Destroyed || !validPlant.Spawned || validPlant.Map != pawn.Map)
			{
				break;
			}

			pickedTrees.Add(validPlant);
			Job job = JobMaker.MakeJob(JobDefOf.CutPlant, validPlant);
			job.playerForced = true;

			if (i == 0)
			{
				InterruptSleepIfNeeded(pawn);
			}

			RimTalkExpandActions.Patches.JobTriggerPatch.SuppressNextTrigger = true;
			bool started;
			try
			{
				// First job starts immediately; subsequent jobs are queued
				started = pawn.jobs.TryTakeOrderedJob(job, JobTag.MiscWork, requestQueueing: i > 0);
			}
			finally
			{
				RimTalkExpandActions.Patches.JobTriggerPatch.SuppressNextTrigger = false;
			}

			if (started)
			{
				queued++;
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to chop ({queued}/{targetCount}): {validPlant.Label}");
			}
			else
			{
				Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} could not queue chopping job for {validPlant.Label}.");
				break;
			}
		}

		if (queued > 0)
		{
			return true;
		}

		Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} found no reachable harvestable tree within {DefaultSearchRadius} cells.");
		Messages.Message(
			$"{pawn.LabelShort} found no grown trees to chop nearby.",
			pawn,
			MessageTypeDefOf.RejectInput,
			false);
		return false;
	}

	public static bool ExecuteMine(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		// First search designated or general mineable buildings
		Thing targetRock = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial),
			PathEndMode.Touch,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => t.def.mineable
				&& !ForbidUtility.IsForbidden(t, pawn)
				&& ReservationUtility.CanReserve(pawn, t, 1, -1, null, false));

		// Fallback to plant/natural group if needed
		targetRock ??= GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.Plant),
			PathEndMode.Touch,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => t.def.mineable
				&& ReservationUtility.CanReserve(pawn, t, 1, -1, null, false));

		// Final radial scan for nearby mineable edifices
		if (targetRock == null)
		{
			foreach (IntVec3 cell in GenRadial.RadialCellsAround(pawn.Position, DefaultSearchRadius, true))
			{
				if (!cell.InBounds(pawn.Map))
				{
					continue;
				}

				Building edifice = cell.GetEdifice(pawn.Map);
				if (edifice != null
					&& edifice.def.mineable
					&& ReservationUtility.CanReserve(pawn, edifice, 1, -1, null, false))
				{
					targetRock = edifice;
					break;
				}
			}
		}

		if (targetRock != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.Mine, targetRock);
			job.ignoreDesignations = true;
			InterruptSleepIfNeeded(pawn);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to mine: {targetRock.Label}");
				return true;
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found no minable ore or rock nearby.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

		return false;
	}

	public static bool ExecuteClean(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		Thing targetFilth = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.Filth),
			PathEndMode.Touch,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => t is Filth
				&& !ForbidUtility.IsForbidden(t, pawn)
				&& ReservationUtility.CanReserve(pawn, t, 1, -1, null, false));

		if (targetFilth != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.Clean, targetFilth);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to clean: {targetFilth.Label}");
				return true;
			}

			// Log and notify when a valid filth target was found but the job was rejected.
			Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} could not start cleaning job for {targetFilth.Label}.");
			Messages.Message(
				$"{pawn.LabelShort} could not start cleaning {targetFilth.Label}.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found nothing to clean nearby - the area is tidy.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

		return false;
	}

	public static bool ExecuteExtinguishFire(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		Thing targetFire = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForDef(ThingDefOf.Fire),
			PathEndMode.Touch,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => t is Fire fire
				&& !ForbidUtility.IsForbidden(fire, pawn)
				&& ReservationUtility.CanReserve(pawn, fire, 1, -1, null, false));

		if (targetFire != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.BeatFire, targetFire);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to put out a fire!");
				return true;
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found no fire nearby.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

		return false;
	}

	public static bool ExecuteHaul(Pawn pawn, string targetItemName = null)
		=> ExecuteHaul(pawn, targetItemName, 1) > 0;

	public static int ExecuteHaul(Pawn pawn, string targetItemName, int targetCount)
		=> ExecuteHaul(pawn, targetItemName, targetCount, out _);

	public static int ExecuteHaul(Pawn pawn, string targetItemName, int targetCount, out string failureReason)
	{
		failureReason = null;
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			failureReason = "The pawn is not spawned on a map, so hauling could not be queued.";
			return 0;
		}

		string filter = string.IsNullOrWhiteSpace(targetItemName) ? null : targetItemName.Trim().ToLowerInvariant();
		if (filter == "wood" || filter == "logs")
		{
			filter = "woodlog";
		}
		else if (filter == "clothes" || filter == "clothing" || filter == "apparel")
		{
			filter = "apparel";
		}

		bool MatchesRequestedItem(Thing t)
		{
			if (filter == null)
			{
				return true;
			}

			string defName = t.def?.defName?.ToLowerInvariant() ?? string.Empty;
			string label = t.Label?.ToLowerInvariant() ?? string.Empty;
			if (filter == "apparel" && defName.StartsWith("apparel_", StringComparison.Ordinal))
			{
				return true;
			}
			return defName.Contains(filter) || label.Contains(filter);
		}

		bool IsHaulCandidate(Thing t)
		{
			return MatchesRequestedItem(t)
				&& !ForbidUtility.IsForbidden(t, pawn)
				&& !StoreUtility.IsInValidStorage(t)
				&& ReservationUtility.CanReserve(pawn, t, 1, -1, null, false)
				&& HaulAIUtility.PawnCanAutomaticallyHaulFast(pawn, t, true)
				&& StoreUtility.TryFindBestBetterStoreCellFor(t, pawn, pawn.Map, StoreUtility.CurrentStoragePriorityOf(t), pawn.Faction, out _, false);
		}

		int limit = Math.Max(1, Math.Min(20,
			RimTalkExpandActionsMod.Settings?.maxQueuedTargetsPerAction ?? 10));
		int requestedCount = Math.Min(Math.Max(1, targetCount), limit);
		HashSet<Thing> selectedTargets = new HashSet<Thing>();
		int queued = 0;

		for (int i = 0; i < requestedCount; i++)
		{
			Thing targetItem = GenClosest.ClosestThingReachable(
				pawn.Position,
				pawn.Map,
				ThingRequest.ForGroup(ThingRequestGroup.HaulableEver),
				PathEndMode.ClosestTouch,
				TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
				DefaultSearchRadius,
				t => !selectedTargets.Contains(t) && IsHaulCandidate(t));

			if (targetItem == null)
			{
				break;
			}

			Job job = HaulAIUtility.HaulToStorageJob(pawn, targetItem, true);
			if (job == null)
			{
				Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} found {targetItem.Label}, but HaulToStorageJob returned null.");
				break;
			}

			job.playerForced = true;
			if (queued == 0)
			{
				InterruptSleepIfNeeded(pawn);
			}

			RimTalkExpandActions.Patches.JobTriggerPatch.SuppressNextTrigger = true;
			bool started;
			try
			{
				started = pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, requestQueueing: queued > 0);
			}
			finally
			{
				RimTalkExpandActions.Patches.JobTriggerPatch.SuppressNextTrigger = false;
			}

			if (!started)
			{
				Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} could not queue hauling job for {targetItem.Label}.");
				break;
			}

			selectedTargets.Add(targetItem);
			queued++;
			Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} queued haul target ({queued}/{requestedCount}): {targetItem.Label}");
		}

		if (queued == 0)
		{
			Thing matchingTarget = GenClosest.ClosestThingReachable(
				pawn.Position,
				pawn.Map,
				ThingRequest.ForGroup(ThingRequestGroup.HaulableEver),
				PathEndMode.ClosestTouch,
				TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
				DefaultSearchRadius,
				MatchesRequestedItem);

			failureReason = matchingTarget == null
				? filter == null
					? "I couldn't find any haulable items nearby."
					: $"I couldn't find any '{targetItemName}' nearby to haul."
				: $"I found matching haul targets, but couldn't haul them; carry capacity, storage, reservations, or restrictions may be blocking the work.";
			string message = matchingTarget == null && filter != null
				? $"{pawn.LabelShort} found no '{targetItemName}' nearby to haul."
				: matchingTarget == null
					? $"{pawn.LabelShort} found nothing nearby to haul."
					: $"{pawn.LabelShort} found matching items, but could not haul them; check capacity, storage, and reservations.";
			Log.Message("[RimTalk-ExpandActions] " + message);
			Messages.Message(message, pawn, MessageTypeDefOf.RejectInput, false);
		}
		else if (queued < requestedCount)
		{
			failureReason = $"I could only queue {queued} of {requestedCount} requested haul targets.";
			string message = $"Only {queued} of {requestedCount} requested haul targets could be queued.";
			Log.Warning("[RimTalk-ExpandActions] " + message);
			Messages.Message(message, pawn, MessageTypeDefOf.RejectInput, false);
		}

		return queued;
	}

	public static bool ExecuteCraft(Pawn pawn, string requestedItem, int targetCount, out string reason)
	{
		reason = null;
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			reason = "The pawn is not spawned on a map, so crafting could not be queued.";
			return false;
		}

		if (string.IsNullOrWhiteSpace(requestedItem))
		{
			reason = "No specific item was named for crafting.";
			Messages.Message(reason, pawn, MessageTypeDefOf.RejectInput, false);
			return false;
		}

		string requestedName = requestedItem.Trim();
		string normalizedDefName = requestedName.Replace(' ', '_').Replace('-', '_');
		List<ThingDef> products = DefDatabase<RecipeDef>.AllDefsListForReading
			.Where(recipe => recipe.products != null)
			.SelectMany(recipe => recipe.products)
			.Where(product => product != null)
			.Select(product => product.thingDef)
			.Where(product => product != null &&
				(product.defName.EndsWith(normalizedDefName, StringComparison.OrdinalIgnoreCase) ||
				 string.Equals(product.label?.Replace(' ', '_'), normalizedDefName, StringComparison.OrdinalIgnoreCase)))
			.Distinct()
			.ToList();

		if (products.Count != 1)
		{
			reason = products.Count == 0
				? $"I could not find a craftable item matching '{requestedItem}'."
				: $"'{requestedItem}' matches multiple items; please name one specific item.";
			Messages.Message(reason, pawn, MessageTypeDefOf.RejectInput, false);
			return false;
		}

		int limit = Math.Max(1, Math.Min(20,
			RimTalkExpandActionsMod.Settings?.maxQueuedTargetsPerAction ?? 10));
		int billTargetCount = Math.Min(Math.Max(1, targetCount), limit);
		ThingDef productDef = products[0];
		foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
		{
			if (recipe.recipeUsers == null ||
				recipe.products == null ||
				!recipe.products.Any(product => product != null && product.thingDef == productDef))
			{
				continue;
			}

			Building_WorkTable table = GenClosest.ClosestThingReachable(
				pawn.Position,
				pawn.Map,
				ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial),
				PathEndMode.InteractionCell,
				TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
				DefaultSearchRadius,
				t => t is Building_WorkTable workTable &&
					recipe.recipeUsers.Contains(workTable.def) &&
					!ForbidUtility.IsForbidden(t, pawn) &&
					ReservationUtility.CanReserve(pawn, t, 1, -1, null, false)) as Building_WorkTable;

			if (table?.BillStack == null)
			{
				continue;
			}

			Bill_Production bill = table.BillStack.Bills
				.OfType<Bill_Production>()
				.FirstOrDefault(existing => existing.recipe == recipe);
			if (bill == null)
			{
				bill = new Bill_Production(recipe);
				table.BillStack.AddBill(bill);
			}

			bill.repeatMode = BillRepeatModeDefOf.TargetCount;
			bill.targetCount = billTargetCount;
			Log.Message($"[RimTalk-ExpandActions] Added/updated {recipe.label} bill at {table.Label} with target count {billTargetCount}.");
			return true;
		}

		reason = $"No reachable workbench with a recipe for {productDef.LabelCap} was found.";
		Messages.Message(reason, pawn, MessageTypeDefOf.RejectInput, false);
		return false;
	}

	private static void InterruptSleepIfNeeded(Pawn pawn)
	{
		Job curJob = pawn?.jobs?.curJob;
		if (curJob == null)
		{
			return;
		}

		bool isSleeping = curJob.def == JobDefOf.LayDown
			|| pawn.jobs.curDriver is JobDriver_LayDown;

		if (isSleeping)
		{
			pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, false, false);
		}
	}

	public static bool ExecuteRepair(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		Thing targetBuilding = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial),
			PathEndMode.Touch,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => t is Building building
				&& building.HitPoints < building.MaxHitPoints
				&& !ForbidUtility.IsForbidden(building, pawn)
				&& ReservationUtility.CanReserve(pawn, building, 1, -1, null, false));

		if (targetBuilding != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.Repair, targetBuilding);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to repair: {targetBuilding.Label}");
				return true;
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found nothing to repair nearby - the buildings are intact.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

		return false;
	}

	public static bool ExecuteCook(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		Thing targetThing = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial),
			PathEndMode.InteractionCell,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t =>
			{
				if (t is not Building_WorkTable table)
				{
					return false;
				}

				string defName = table.def.defName;
				bool isCookingStation = defName.Contains("Stove")
					|| defName.Contains("Campfire")
					|| (table.BillStack != null && table.BillStack.AnyShouldDoNow);

				return isCookingStation
					&& !ForbidUtility.IsForbidden(table, pawn)
					&& ReservationUtility.CanReserve(pawn, table, 1, -1, null, false);
			});

		if (targetThing is Building_WorkTable workTable && workTable.BillStack != null && workTable.BillStack.Count > 0)
		{
			Bill bill = workTable.BillStack.FirstShouldDoNow;
			if (bill != null)
			{
				Job job = JobMaker.MakeJob(JobDefOf.DoBill, workTable);
				job.bill = bill;
				if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
				{
					Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to cook at: {workTable.Label}");
					return true;
				}
			}
		}

		Messages.Message(
			$"{pawn.LabelShort} found no usable stove with a pending bill nearby.",
			pawn,
			MessageTypeDefOf.RejectInput,
			false);
		return false;
	}

	public static bool ExecuteHarvest(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		Thing targetCrop = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.Plant),
			PathEndMode.Touch,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => t is Plant plant
				&& plant.HarvestableNow
				&& !plant.def.plant.IsTree
				&& !ForbidUtility.IsForbidden(plant, pawn)
				&& ReservationUtility.CanReserve(pawn, plant, 1, -1, null, false));

		if (targetCrop != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.Harvest, targetCrop);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.MiscWork, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to harvest: {targetCrop.Label}");
				return true;
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found no ripe crops to harvest nearby.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

		return false;
	}

	public static bool ExecuteTend(Pawn pawn, Pawn patient = null)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		Pawn targetPatient = patient;
		if (targetPatient == null || targetPatient.Dead || !targetPatient.Spawned || !HealthAIUtility.ShouldBeTendedNowByPlayer(targetPatient))
		{
			Thing found = GenClosest.ClosestThingReachable(
				pawn.Position,
				pawn.Map,
				ThingRequest.ForGroup(ThingRequestGroup.Pawn),
				PathEndMode.Touch,
				TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
				DefaultSearchRadius,
				t => t is Pawn candidate
					&& candidate.RaceProps.Humanlike
					&& HealthAIUtility.ShouldBeTendedNowByPlayer(candidate)
					&& ReservationUtility.CanReserve(pawn, candidate, 1, -1, null, false));

			targetPatient = found as Pawn;
		}

		if (targetPatient != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.TendPatient, targetPatient);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to tend: {targetPatient.LabelShort}");
				return true;
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found no one nearby who needs tending.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

		return false;
	}

	public static bool ExecuteResearch(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		if (Find.ResearchManager.GetProject(null) == null)
		{
			Messages.Message(
				$"No research project is selected, so {pawn.LabelShort} cannot do research.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
			return false;
		}

		Thing targetBench = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial),
			PathEndMode.InteractionCell,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => t is Building_ResearchBench bench
				&& !ForbidUtility.IsForbidden(bench, pawn)
				&& ReservationUtility.CanReserve(pawn, bench, 1, -1, null, false));

		if (targetBench is Building researchBench)
		{
			Job job = JobMaker.MakeJob(JobDefOf.Research, researchBench);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to research at: {researchBench.Label}");
				return true;
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found no usable research bench nearby.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

		return false;
	}

	private static bool IsProtectedTree(string defName)
	{
		if (string.IsNullOrEmpty(defName))
		{
			return false;
		}

		return defName.IndexOf("Bonsai", StringComparison.OrdinalIgnoreCase) >= 0
			|| defName.IndexOf("TreeAnima", StringComparison.OrdinalIgnoreCase) >= 0
			|| defName.IndexOf("Gauranlen", StringComparison.OrdinalIgnoreCase) >= 0
			|| defName.IndexOf("Polux", StringComparison.OrdinalIgnoreCase) >= 0
			|| defName.IndexOf("Harbinger", StringComparison.OrdinalIgnoreCase) >= 0
			|| defName.IndexOf("Cocoa", StringComparison.OrdinalIgnoreCase) >= 0;
	}
}