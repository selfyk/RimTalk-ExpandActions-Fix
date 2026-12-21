using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.Memory.Actions;

public static class WorkActionsUtility
{
	private const float DefaultSearchRadius = 45f;

	public static bool ExecuteChopWood(Pawn pawn)
	{
		// Ensure the pawn is alive, spawned, and on a valid map
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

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

				return plant.HarvestableNow
					&& !IsProtectedTree(plant.def.defName)
					&& !ForbidUtility.IsForbidden(plant, pawn)
					&& ReservationUtility.CanReserve(pawn, plant, 1, -1, null, false);
			});

		if (targetTree != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.CutPlant, targetTree);
			if (pawn.jobs.TryTakeOrderedJob(job, JobTag.MiscWork, false))
			{
				Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to chop: {targetTree.Label}");
				return true;
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found no grown trees to chop nearby.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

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
			Job job = JobMaker.MakeJob(JobDefOf.Clean);
			job.AddQueuedTarget(TargetIndex.A, targetFilth);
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

	public static bool ExecuteHaul(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.Dead || !pawn.Spawned)
		{
			return false;
		}

		Thing targetItem = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.HaulableEver),
			PathEndMode.ClosestTouch,
			TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true),
			DefaultSearchRadius,
			t => !ForbidUtility.IsForbidden(t, pawn)
				&& !StoreUtility.IsInValidStorage(t)
				&& ReservationUtility.CanReserve(pawn, t, 1, -1, null, false)
				&& HaulAIUtility.PawnCanAutomaticallyHaulFast(pawn, t, false));

		if (targetItem != null)
		{
			Job job = HaulAIUtility.HaulToStorageJob(pawn, targetItem, true);
			if (job != null)
			{
				InterruptSleepIfNeeded(pawn);
				if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false))
				{
					Log.Message($"[RimTalk-ExpandActions] {pawn.LabelShort} is going to haul: {targetItem.Label}");
					return true;
				}

				// Log and notify when the hauling job was created but rejected by the pawn's job tracker.
				Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} could not start hauling job for {targetItem.Label}.");
				Messages.Message(
					$"{pawn.LabelShort} could not start hauling {targetItem.Label}.",
					pawn,
					MessageTypeDefOf.RejectInput,
					false);
			}
			else
			{
				// Log and notify when no valid storage destination was found for the item.
				Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} found {targetItem.Label}, but HaulToStorageJob returned null (no valid storage?).");
				Messages.Message(
					$"{pawn.LabelShort} has nowhere valid to store {targetItem.Label}.",
					pawn,
					MessageTypeDefOf.RejectInput,
					false);
			}
		}
		else
		{
			Messages.Message(
				$"{pawn.LabelShort} found nothing that needs hauling nearby.",
				pawn,
				MessageTypeDefOf.RejectInput,
				false);
		}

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
			pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, false, true);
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
					|| defName.Contains("Table")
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