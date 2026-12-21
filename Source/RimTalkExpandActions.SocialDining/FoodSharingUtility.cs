using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.SocialDining;

public static class FoodSharingUtility
{
	private const float FoodSearchRadius = 45f;

	private const float TableSearchRadius = 40f;

	public static bool TryTriggerShareFood(Pawn initiator, Pawn recipient, Thing food)
	{
		if (initiator == null || recipient == null || food == null)
		{
			Log.Warning("[SocialDining] TryTriggerShareFood: invalid arguments");
			return false;
		}

		Pawn_CarryTracker carryTracker = initiator.carryTracker;
		if (carryTracker?.CarriedThing == food)
		{
			if (initiator.carryTracker.TryDropCarriedThing(initiator.Position, ThingPlaceMode.Near, out Thing droppedCarried, null))
			{
				food = droppedCarried;
			}
		}
		else if (initiator.inventory != null && initiator.inventory.Contains(food))
		{
			// Drop from inventory onto the map using the 1.7 TryDrop signature
			if (initiator.inventory.innerContainer.TryDrop(food, initiator.Position, initiator.Map, ThingPlaceMode.Near, out Thing droppedFromInitiator, null, null))
			{
				food = droppedFromInitiator;
			}
		}
		else if (recipient.inventory != null && recipient.inventory.Contains(food))
		{
			if (recipient.inventory.innerContainer.TryDrop(food, recipient.Position, recipient.Map, ThingPlaceMode.Near, out Thing droppedFromRecipient, null, null))
			{
				food = droppedFromRecipient;
			}
		}

		if (food == null || food.Destroyed || !food.Spawned)
		{
			Log.Warning("[SocialDining] The food is invalid or not spawned on the map");
			return false;
		}

		if (!ReservationUtility.CanReserve(initiator, food, 2, -1, null, false))
		{
			Pawn currentReserver = initiator.Map?.reservationManager?.FirstRespectedReserver(food, initiator, null);
			if (currentReserver != recipient)
			{
				Log.Warning($"[SocialDining] {initiator.LabelShort} cannot reserve the food (already reserved by {currentReserver?.LabelShort ?? "unknown"})");
				return false;
			}
		}

		if (!ReservationUtility.CanReserve(recipient, food, 2, -1, null, false))
		{
			Pawn currentReserver = recipient.Map?.reservationManager?.FirstRespectedReserver(food, recipient, null);
			if (currentReserver != initiator)
			{
				Log.Warning($"[SocialDining] {recipient.LabelShort} cannot reserve the food (already reserved by {currentReserver?.LabelShort ?? "unknown"})");
				return false;
			}
		}

		Building table = TryFindTableForTwo(initiator.Map, initiator, recipient, TableSearchRadius);
		Job initiatorJob = JobMaker.MakeJob(SocialDiningDefOf.SocialDine, food, table, recipient);
		initiatorJob.count = 1;
		Job recipientJob = JobMaker.MakeJob(SocialDiningDefOf.SocialDine, food, table, initiator);
		recipientJob.count = 1;

		if (ForceStartOrderedJob(initiator, initiatorJob))
		{
			if (RimTalkExpandActionsMod.Settings?.enableDetailedLogging == true)
			{
				Log.Message($"[SocialDining] {initiator.LabelShort} started a shared meal");
			}

			if (ForceStartOrderedJob(recipient, recipientJob))
			{
				if (RimTalkExpandActionsMod.Settings?.enableDetailedLogging == true)
				{
					Log.Message($"[SocialDining] {recipient.LabelShort} joined the shared meal");
				}
				return true;
			}

			Log.Warning($"[SocialDining] {recipient.LabelShort} could not join the shared meal; cancelling the initiator's job");
			initiator.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
			return false;
		}

		Log.Warning($"[SocialDining] {initiator.LabelShort} could not start a shared meal");
		return false;
	}

	private static bool ForceStartOrderedJob(Pawn pawn, Job job)
	{
		Job curJob = pawn?.jobs?.curJob;
		if (curJob != null && (!pawn.jobs.IsCurrentJobPlayerInterruptible() || curJob.def.forceCompleteBeforeNextJob))
		{
			pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
		}

		return pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
	}

	public static Building TryFindTableForTwo(Map map, Pawn pawn1, Pawn pawn2, float maxDistance)
	{
		if (map == null || pawn1 == null || pawn2 == null)
		{
			return null;
		}

		IntVec3 midpoint = new IntVec3((pawn1.Position.x + pawn2.Position.x) / 2, 0, (pawn1.Position.z + pawn2.Position.z) / 2);
		Building bestTable = null;
		float bestScore = float.MinValue;

		List<Building> candidates = map.listerBuildings.allBuildingsColonist
			.Where(b =>
			{
				BuildingProperties props = b.def.building;
				return (props != null && props.isMealSource) || b.def.surfaceType == SurfaceType.Eat;
			})
			.ToList();

		foreach (Building building in candidates)
		{
			if (building.Position.DistanceTo(midpoint) > maxDistance)
			{
				continue;
			}

			int openSeats = 0;
			foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(building))
			{
				Building edifice = cell.GetEdifice(map);
				if (edifice?.def.building?.isSittable != true)
				{
					continue;
				}

				Pawn occupant = cell.GetFirstPawn(map);
				if (occupant == null || occupant == pawn1 || occupant == pawn2)
				{
					openSeats++;
				}
			}

			if (openSeats >= 2)
			{
				float score = 100f - building.Position.DistanceTo(midpoint) + openSeats * 5f;
				if (score > bestScore)
				{
					bestScore = score;
					bestTable = building;
				}
			}
		}

		return bestTable;
	}

	public static bool IsSafeToDisturb(Pawn pawn)
	{
		if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Drafted || pawn.InMentalState)
		{
			return false;
		}

		if (pawn.mindState?.enemyTarget != null)
		{
			return false;
		}

		JobDef curJobDef = pawn.jobs?.curJob?.def;
		if (curJobDef == JobDefOf.AttackMelee || curJobDef == JobDefOf.AttackStatic || curJobDef == JobDefOf.FleeAndCower)
		{
			return false;
		}

		return true;
	}

	public static Thing FindFoodForSharing(Pawn pawn1, Pawn pawn2)
	{
		if (pawn1 == null || pawn2 == null)
		{
			return null;
		}

		if (TryFindFoodInInventory(pawn1, out Thing food))
		{
			return food;
		}

		if (TryFindFoodInInventory(pawn2, out food))
		{
			return food;
		}

		if (TryFindFoodOnMap(pawn1, out food))
		{
			return food;
		}

		return null;
	}

	public static SharedFoodTracker TryGetFoodTracker(Thing food)
	{
		return food == null ? null : food.TryGetComp<SharedFoodTracker>();
	}

	public static void MarkFoodAsShared(Thing food, Pawn sharer, Pawn recipient)
	{
		if (food is ThingWithComps withComps)
		{
			SharedFoodTracker tracker = withComps.TryGetComp<SharedFoodTracker>();
			tracker?.RegisterEater(sharer);
			tracker?.RegisterEater(recipient);
		}
	}

	private static bool TryFindFoodInInventory(Pawn pawn, out Thing food)
	{
		food = null;
		ThingOwner<Thing> container = pawn.inventory?.innerContainer;
		if (container == null || container.Count == 0)
		{
			return false;
		}

		Thing best = null;
		float bestScore = float.MinValue;
		for (int i = 0; i < container.Count; i++)
		{
			Thing candidate = container[i];
			if (!IsValidFoodToShare(pawn, candidate))
			{
				continue;
			}

			float score = GetFoodScore(candidate);
			if (score > bestScore)
			{
				bestScore = score;
				best = candidate;
			}
		}

		if (best != null)
		{
			food = best;
			return true;
		}

		return false;
	}

	private static bool TryFindFoodOnMap(Pawn pawn, out Thing food)
	{
		food = null;
		if (pawn.Map == null)
		{
			return false;
		}

		ThingRequest request = ThingRequest.ForGroup(ThingRequestGroup.FoodSourceNotPlantOrTree);
		TraverseParms traverseParms = TraverseParms.For(pawn, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true);
		Thing found = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			request,
			PathEndMode.Touch,
			traverseParms,
			FoodSearchRadius,
			t => IsValidFoodToShare(pawn, t));

		if (found != null)
		{
			food = found;
			return true;
		}

		return false;
	}

	private static bool IsValidFoodToShare(Pawn pawn, Thing food)
	{
		if (pawn == null || food == null || food.def.ingestible == null || !food.def.IsIngestible)
		{
			return false;
		}

		if (!food.IngestibleNow || ForbidUtility.IsForbidden(food, pawn))
		{
			return false;
		}

		SharedFoodTracker tracker = TryGetFoodTracker(food);
		if (tracker != null && tracker.ActiveEatersCount >= 2)
		{
			return false;
		}

		return true;
	}

	private static float GetFoodScore(Thing food)
	{
		float nutrition = food.GetStatValue(StatDefOf.Nutrition, true, -1);
		float preferability = food.def.ingestible == null ? 4f : (float)food.def.ingestible.preferability;
		return nutrition + preferability;
	}
}