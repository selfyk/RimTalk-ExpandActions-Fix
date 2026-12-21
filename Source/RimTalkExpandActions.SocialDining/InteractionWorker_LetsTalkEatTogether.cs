using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.SocialDining;

public class InteractionWorker_LetsTalkEatTogether : InteractionWorker
{
	public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
	{
		return 0f;
	}

	public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
	{
		letterText = null;
		letterLabel = null;
		letterDef = null;
		lookTargets = null;
		if (!ArePawnsValidForEating(initiator, recipient))
		{
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			if (settings != null && settings.enableDetailedLogging)
			{
				Log.Warning("[LetsTalkEatTogether] Invalid pawns - cannot start eating");
			}
			return;
		}
		if (!ArePawnsHungry(initiator, recipient))
		{
			RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
			if (settings2 != null && settings2.enableDetailedLogging)
			{
				Log.Message("[LetsTalkEatTogether] Pawns are not hungry enough");
			}
			return;
		}
		Thing val = FindFoodForPawn(initiator);
		if (val == null)
		{
			RimTalkExpandActionsSettings settings3 = RimTalkExpandActionsMod.Settings;
			if (settings3 != null && settings3.enableDetailedLogging)
			{
				Log.Warning("[LetsTalkEatTogether] No valid food found for " + initiator.LabelShort);
			}
			return;
		}
		Thing val2 = FindFoodForPawn(recipient);
		if (val2 == null)
		{
			RimTalkExpandActionsSettings settings4 = RimTalkExpandActionsMod.Settings;
			if (settings4 != null && settings4.enableDetailedLogging)
			{
				Log.Warning("[LetsTalkEatTogether] No valid food found for " + recipient.LabelShort);
			}
			return;
		}
		bool flag = StartEating(initiator, val);
		bool flag2 = StartEating(recipient, val2);
		RimTalkExpandActionsSettings settings5 = RimTalkExpandActionsMod.Settings;
		if (settings5 != null && settings5.enableDetailedLogging)
		{
			if (flag && flag2)
			{
				Log.Message("[LetsTalkEatTogether] " + initiator.LabelShort + " and " + recipient.LabelShort + " started eating together");
			}
			else
			{
				Log.Warning($"[LetsTalkEatTogether] Partial failure - Initiator: {flag}, Recipient: {flag2}");
			}
		}
		TryAddSocialThoughts(initiator, recipient);
	}

	private bool ArePawnsValidForEating(Pawn pawn1, Pawn pawn2)
	{
		if (pawn1 == null || pawn2 == null)
		{
			return false;
		}
		if (!pawn1.Spawned || !pawn2.Spawned)
		{
			return false;
		}
		if (pawn1.Dead || pawn2.Dead)
		{
			return false;
		}
		if (pawn1.Downed || pawn2.Downed)
		{
			return false;
		}
		if (pawn1.Map != pawn2.Map || pawn1.Map == null)
		{
			return false;
		}
		if (pawn1.InMentalState || pawn2.InMentalState)
		{
			return false;
		}
		return true;
	}

	private bool ArePawnsHungry(Pawn pawn1, Pawn pawn2)
	{
		if (pawn1?.needs?.food == null || pawn2?.needs?.food == null)
		{
			return false;
		}
		bool flag = pawn1.needs.food.CurLevelPercentage < 0.9f;
		bool flag2 = pawn2.needs.food.CurLevelPercentage < 0.9f;
		return flag || flag2;
	}

	private Thing FindFoodForPawn(Pawn pawn)
	{
		if (pawn?.Map == null || pawn.needs?.food == null)
		{
			return null;
		}
		ThingDef bestFoodDef;
		Thing val = FoodUtility.BestFoodSourceOnMap(
			pawn,
			pawn,
			false,
			out bestFoodDef,
			(FoodPreferability)10,
			true,
			false,
			!pawn.RaceProps.Humanlike,
			true,
			false,
			false,
			false,
			false,
			false,
			false,
			false,
			(FoodPreferability)0,
			(float?)null,
			false);
		if (val != null && val.Destroyed)
		{
			return null;
		}
		return val;
	}

	private bool StartEating(Pawn pawn, Thing food)
	{
		if (pawn?.jobs == null || food == null)
		{
			return false;
		}
		Job val = JobMaker.MakeJob(JobDefOf.Ingest, food);
		val.count = FoodUtility.WillIngestStackCountOf(pawn, food.def, StatExtension.GetStatValue(food, StatDefOf.Nutrition, true, -1));
		bool flag = pawn.jobs.TryTakeOrderedJob(val, (JobTag?)JobTag.Misc, false);
		if (!flag)
		{
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			if (settings != null && settings.enableDetailedLogging)
			{
				Log.Warning("[LetsTalkEatTogether] " + pawn.LabelShort + " failed to accept Ingest job");
			}
		}
		return flag;
	}

	private void TryAddSocialThoughts(Pawn initiator, Pawn recipient)
	{
		if (initiator?.needs?.mood != null && SocialDiningDefOf.OfferedFood != null)
		{
			initiator.needs.mood.thoughts.memories.TryGainMemory(SocialDiningDefOf.OfferedFood, recipient, null);
		}
		if (recipient?.needs?.mood != null && SocialDiningDefOf.ReceivedFoodOffer != null)
		{
			recipient.needs.mood.thoughts.memories.TryGainMemory(SocialDiningDefOf.ReceivedFoodOffer, initiator, null);
		}
	}
}