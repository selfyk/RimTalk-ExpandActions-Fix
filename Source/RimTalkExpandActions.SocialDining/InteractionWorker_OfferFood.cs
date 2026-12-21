using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.SocialDining;

public class InteractionWorker_OfferFood : InteractionWorker
{
	public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
	{
		if (!IsValidInteractionPair(initiator, recipient) || !CanOfferFood(initiator, recipient))
		{
			return 0f;
		}

		return 0.02f;
	}

	public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
	{
		letterText = null;
		letterLabel = null;
		letterDef = null;
		lookTargets = null;
		GiveMemories(initiator, recipient);

		if (initiator != null && recipient != null)
		{
			bool started = TryStartSocialDining(initiator, recipient);
			if (RimTalkExpandActionsMod.Settings?.enableDetailedLogging == true)
			{
				Log.Message($"[SocialDining] InteractionWorker: {initiator.LabelShort} invited {recipient.LabelShort} to eat together - {(started ? "success" : "failed")}");
			}
		}
	}

	private bool TryStartSocialDining(Pawn initiator, Pawn recipient)
	{
		Thing food = FindBestFoodForDining(initiator, recipient);
		if (food == null)
		{
			if (RimTalkExpandActionsMod.Settings?.enableDetailedLogging == true)
			{
				Log.Warning($"[SocialDining] No food found that suits both {initiator.LabelShort} and {recipient.LabelShort} for a shared meal");
			}
			return false;
		}

		if (initiator.carryTracker?.CarriedThing == food)
		{
			if (!initiator.carryTracker.TryDropCarriedThing(initiator.Position, ThingPlaceMode.Near, out Thing droppedFood, null))
			{
				Log.Warning($"[SocialDining] {initiator.LabelShort} could not put the food down");
				return false;
			}
			food = droppedFood;
		}

		if (food == null || food.Destroyed || !food.Spawned)
		{
			Log.Warning("[SocialDining] The food is invalid or was destroyed");
			return false;
		}

		if (!CanBothPawnsReserveFood(initiator, recipient, food))
		{
			if (RimTalkExpandActionsMod.Settings?.enableDetailedLogging == true)
			{
				Log.Warning("[SocialDining] Food reservation conflict; cannot start the meal");
			}
			return false;
		}

		Building table = FoodSharingUtility.TryFindTableForTwo(initiator.Map, initiator, recipient, 40f);
		Job initiatorJob = CreateDiningJob(initiator, food, table, recipient);
		Job recipientJob = CreateDiningJob(recipient, food, table, initiator);

		bool initiatorStarted = StartDiningJob(initiator, initiatorJob);
		bool recipientStarted = StartDiningJob(recipient, recipientJob);
		if (!initiatorStarted || !recipientStarted)
		{
			if (initiatorStarted)
			{
				initiator.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
			}
			if (recipientStarted)
			{
				recipient.jobs.EndCurrentJob(JobCondition.InterruptForced, true, true);
			}
			return false;
		}

		FoodSharingUtility.MarkFoodAsShared(food, initiator, recipient);
		if (RimTalkExpandActionsMod.Settings?.enableDetailedLogging == true)
		{
			Log.Message($"[SocialDining] {initiator.LabelShort} and {recipient.LabelShort} started a shared meal");
		}
		return true;
	}

	private Thing FindBestFoodForDining(Pawn pawn1, Pawn pawn2)
	{
		return FindFoodInInventory(pawn1)
			?? FindFoodInInventory(pawn2)
			?? FindFoodOnMap(pawn1, pawn2);
	}

	private Thing FindFoodInInventory(Pawn pawn)
	{
		if (pawn?.inventory?.innerContainer == null)
		{
			return null;
		}

		Thing best = null;
		float bestScore = float.MinValue;
		foreach (Thing item in pawn.inventory.innerContainer)
		{
			if (!IsFoodValidForDining(pawn, item))
			{
				continue;
			}

			float score = GetFoodQualityScore(item);
			if (score > bestScore)
			{
				bestScore = score;
				best = item;
			}
		}
		return best;
	}

	private Thing FindFoodOnMap(Pawn pawn1, Pawn pawn2)
	{
		if (pawn1?.Map == null)
		{
			return null;
		}

		IntVec3 midpoint = new IntVec3((pawn1.Position.x + pawn2.Position.x) / 2, 0, (pawn1.Position.z + pawn2.Position.z) / 2);
		ThingRequest request = ThingRequest.ForGroup(ThingRequestGroup.FoodSourceNotPlantOrTree);
		TraverseParms traverseParms = TraverseParms.For(pawn1, Danger.Deadly, TraverseMode.ByPawn, false, false, false, true);
		return GenClosest.ClosestThingReachable(
			midpoint,
			pawn1.Map,
			request,
			PathEndMode.Touch,
			traverseParms,
			45f,
			t => IsFoodValidForDining(pawn1, t) && IsFoodValidForDining(pawn2, t));
	}

	private bool IsFoodValidForDining(Pawn pawn, Thing food)
	{
		if (food?.def?.ingestible == null || !food.def.IsIngestible || !food.IngestibleNow)
		{
			return false;
		}

		if (ForbidUtility.IsForbidden(food, pawn))
		{
			return false;
		}

		SharedFoodTracker tracker = food.TryGetComp<SharedFoodTracker>();
		return tracker == null || tracker.ActiveEatersCount < 2;
	}

	private float GetFoodQualityScore(Thing food)
	{
		float nutrition = food.GetStatValue(StatDefOf.Nutrition, true, -1);
		float preferability = food.def.ingestible == null ? 4f : (float)food.def.ingestible.preferability;
		return nutrition + preferability * 10f;
	}

	private bool CanBothPawnsReserveFood(Pawn pawn1, Pawn pawn2, Thing food)
	{
		if (food == null || pawn1 == null || pawn2 == null)
		{
			return false;
		}

		if (!ReservationUtility.CanReserve(pawn1, food, 1, -1, null, false))
		{
			Pawn reserver = pawn1.Map?.reservationManager?.FirstRespectedReserver(food, pawn1, null);
			if (reserver != pawn2)
			{
				return false;
			}
		}

		if (!ReservationUtility.CanReserve(pawn2, food, 1, -1, null, false))
		{
			Pawn reserver = pawn2.Map?.reservationManager?.FirstRespectedReserver(food, pawn2, null);
			if (reserver != pawn1)
			{
				return false;
			}
		}

		return true;
	}

	private Job CreateDiningJob(Pawn eater, Thing food, Building table, Pawn diningPartner)
	{
		Job job = JobMaker.MakeJob(SocialDiningDefOf.SocialDine, food, table, diningPartner);
		job.count = 1;
		return job;
	}

	private bool StartDiningJob(Pawn pawn, Job job)
	{
		if (pawn?.jobs == null || job == null)
		{
			return false;
		}

		bool started = pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
		if (started)
		{
			if (RimTalkExpandActionsMod.Settings?.enableDetailedLogging == true)
			{
				Log.Message($"[SocialDining] {pawn.LabelShort} started the shared-meal job");
			}
		}
		else
		{
			Log.Warning($"[SocialDining] {pawn.LabelShort} could not start the shared-meal job");
		}
		return started;
	}

	private bool IsValidInteractionPair(Pawn initiator, Pawn recipient)
	{
		return initiator != null
			&& recipient != null
			&& !initiator.Dead
			&& !recipient.Dead
			&& initiator.Spawned
			&& recipient.Spawned
			&& initiator.Map == recipient.Map;
	}

	private bool CanOfferFood(Pawn initiator, Pawn recipient)
	{
		if (initiator?.needs?.food == null || recipient?.needs?.food == null)
		{
			return false;
		}

		if (initiator.needs.food.CurLevelPercentage > 0.9f && recipient.needs.food.CurLevelPercentage > 0.9f)
		{
			return false;
		}

		return FindBestFoodForDining(initiator, recipient) != null;
	}

	private void GiveMemories(Pawn initiator, Pawn recipient)
	{
		initiator?.needs?.mood?.thoughts?.memories?.TryGainMemory(SocialDiningDefOf.OfferedFood, recipient, null);
		recipient?.needs?.mood?.thoughts?.memories?.TryGainMemory(SocialDiningDefOf.ReceivedFoodOffer, initiator, null);
	}
}