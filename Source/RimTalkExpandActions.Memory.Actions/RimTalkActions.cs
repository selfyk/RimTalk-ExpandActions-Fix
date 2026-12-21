using System;
using System.Collections.Generic;
using RimTalkExpandActions.SocialDining;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimTalkExpandActions.Memory.Actions;

public static class RimTalkActions
{
	public static void ExecuteRecruit(Pawn pawnToRecruit, Pawn recruiter = null)
	{
		if (pawnToRecruit == null)
		{
			Log.Error("[RimTalk-ExpandActions] Recruitment failed: pawnToRecruit is null");
			return;
		}
		if (pawnToRecruit.Dead)
		{
			Log.Warning($"[RimTalk-ExpandActions] Recruitment failed: {pawnToRecruit.Name} is dead");
			return;
		}
		if (((Thing)pawnToRecruit).Faction == Faction.OfPlayer)
		{
			Log.Warning($"[RimTalk-ExpandActions] Recruitment failed: {pawnToRecruit.Name} is already a member of the player's faction");
			return;
		}
		Faction faction = ((Thing)pawnToRecruit).Faction;
		string text = ((faction != null) ? faction.Name : null) ?? "an unknown faction";
		try
		{
			Log.Message("[RimTalk-ExpandActions] Trying to recruit through dialogue: " + pawnToRecruit.Name.ToStringShort + ". Former faction: " + text);
			RecruitUtility.Recruit(pawnToRecruit, Faction.OfPlayer, recruiter);
			Lord lord = LordUtility.GetLord(pawnToRecruit);
			if (lord != null)
			{
				try
				{
					lord.Notify_PawnLost(pawnToRecruit, (PawnLostCondition)5, null);
				}
				catch (Exception ex)
				{
					Log.Warning("[RimTalk-ExpandActions] Warning while removing the pawn from its Lord: " + ex.Message);
				}
			}
			if (recruiter != null && pawnToRecruit.needs?.mood?.thoughts?.memories != null)
			{
				try
				{
					pawnToRecruit.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.RecruitedMe, recruiter, (Precept)null);
					TaleRecorder.RecordTale(TaleDefOf.Recruited, new object[2] { recruiter, pawnToRecruit });
				}
				catch
				{
				}
			}
			try
			{
				QuestUtility.SendQuestTargetSignals(((Thing)pawnToRecruit).questTags, "Recruited", NamedArgumentUtility.Named((object)pawnToRecruit, "SUBJECT"));
			}
			catch
			{
			}
			if (((Thing)pawnToRecruit).Faction == Faction.OfPlayer)
			{
				Log.Message("[RimTalk-ExpandActions] Recruited through dialogue: " + pawnToRecruit.Name.ToStringShort);
				SendRecruitmentLetter(pawnToRecruit, recruiter, text);
			}
			else
			{
				Log.Error("[RimTalk-ExpandActions] Recruitment failed: " + pawnToRecruit.Name.ToStringShort + " did not change faction");
			}
		}
		catch (Exception ex2)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteRecruit failed in the end: " + ex2.Message + "\n" + ex2.StackTrace);
		}
	}

	private static void SendRecruitmentLetter(Pawn recruited, Pawn recruiter, string oldFactionName)
	{
		try
		{
			string text = ((recruiter != null) ? recruiter.Name.ToStringShort : "A colonist");
			string text2 = "Recruited through conversation";
			string text3 = text + " talked " + recruited.Name.ToStringShort + " into joining the colony!\n\n" + recruited.Name.ToStringShort + " used to belong to " + oldFactionName + " and is now one of your colonists.";
			Find.LetterStack.ReceiveLetter(text2, text3, LetterDefOf.PositiveEvent, new LookTargets(recruited), (Faction)null, (Quest)null, (List<ThingDef>)null, (string)null, 0, true);
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] SendRecruitmentLetter failed: " + ex.Message);
		}
	}

	public static void ExecuteDropWeapon(Pawn pawn)
	{
		try
		{
			if (pawn == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteDropWeapon: pawn is null");
				return;
			}
			if (pawn.Dead)
			{
				Log.Warning($"[RimTalk-ExpandActions] ExecuteDropWeapon: {pawn.Name} is dead");
				return;
			}
			Pawn_EquipmentTracker equipment = pawn.equipment;
			if (((equipment != null) ? equipment.Primary : null) != null)
			{
				ThingWithComps primary = pawn.equipment.Primary;
				string labelShort = ((Entity)primary).LabelShort;
				if (pawn.equipment.TryDropEquipment(primary, out ThingWithComps _, ((Thing)pawn).Position, true))
				{
					Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " dropped their weapon: " + labelShort);
					Messages.Message(pawn.Name.ToStringShort + " dropped their weapon!", new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, true);
				}
				else
				{
					Log.Warning("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " could not drop their weapon");
				}
			}
			else
			{
				Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " has no weapon equipped");
			}
			if (((Thing)pawn).Faction != Faction.OfPlayer && !pawn.IsPrisoner && pawn.mindState != null && pawn.mindState.mentalStateHandler != null && pawn.RaceProps.Humanlike)
			{
				MentalStateDef panicFlee = MentalStateDefOf.PanicFlee;
				if (panicFlee != null)
				{
					pawn.mindState.mentalStateHandler.TryStartMentalState(panicFlee, (string)null, false, false, false, (Pawn)null, false, false, false);
					Log.Message($"[RimTalk-ExpandActions] {pawn.Name.ToStringShort} started fleeing in panic");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteDropWeapon failed: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	public static void ExecuteEquipWeapon(Pawn pawn)
	{
		if (pawn == null || pawn.Dead || pawn.WorkTagIsDisabled(WorkTags.Violent))
		{
			return;
		}

		Thing weapon = GenClosest.ClosestThingReachable(
			pawn.Position,
			pawn.Map,
			ThingRequest.ForGroup(ThingRequestGroup.Weapon),
			PathEndMode.OnCell,
			TraverseParms.For(pawn),
			9999f,
			t => !t.IsForbidden(pawn) && pawn.CanReserve(t)
		);

		if (weapon != null)
		{
			Job job = JobMaker.MakeJob(JobDefOf.Equip, weapon);
			pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
		}
		else
		{
			Log.Warning($"[RimTalk-ExpandActions] {pawn.LabelShort} nggak nemu senjata buat di-equip.");
		}
	}

	public static void ExecuteRomanceChange(Pawn pawn, Pawn partner, string type)
	{
		try
		{
			if (pawn == null || partner == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteRomanceChange: pawn or partner is null");
				return;
			}
			if (pawn.Dead || partner.Dead)
			{
				Log.Warning("[RimTalk-ExpandActions] ExecuteRomanceChange: one of the pawns is dead");
				return;
			}
			if (pawn == partner)
			{
				Log.Warning("[RimTalk-ExpandActions] ExecuteRomanceChange: a pawn cannot romance themself");
				return;
			}
			type = type?.ToLower() ?? "";
			if (type == "new_lover")
			{
				if (pawn.relations.DirectRelationExists(PawnRelationDefOf.Lover, partner))
				{
					Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " and " + partner.Name.ToStringShort + " are already lovers");
					return;
				}
				pawn.relations.AddDirectRelation(PawnRelationDefOf.Lover, partner);
				if (pawn.needs?.mood?.thoughts?.memories != null)
				{
					pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.GotSomeLovin, partner, (Precept)null);
				}
				if (partner.needs?.mood?.thoughts?.memories != null)
				{
					partner.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.GotSomeLovin, pawn, (Precept)null);
				}
				Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " and " + partner.Name.ToStringShort + " became lovers");
				Messages.Message(pawn.Name.ToStringShort + " and " + partner.Name.ToStringShort + " are now lovers!", new LookTargets((IEnumerable<Pawn>)new Pawn[2] { pawn, partner }), MessageTypeDefOf.PositiveEvent, true);
			}
			else if (type == "breakup")
			{
				if (!pawn.relations.DirectRelationExists(PawnRelationDefOf.Lover, partner))
				{
					Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " and " + partner.Name.ToStringShort + " were not lovers in the first place");
					return;
				}
				pawn.relations.RemoveDirectRelation(PawnRelationDefOf.Lover, partner);
				if (pawn.needs?.mood?.thoughts?.memories != null)
				{
					pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.DivorcedMe, partner, (Precept)null);
				}
				if (partner.needs?.mood?.thoughts?.memories != null)
				{
					partner.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.DivorcedMe, pawn, (Precept)null);
				}
				Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " and " + partner.Name.ToStringShort + " broke up");
				Messages.Message(pawn.Name.ToStringShort + " and " + partner.Name.ToStringShort + " ended their relationship...", new LookTargets((IEnumerable<Pawn>)new Pawn[2] { pawn, partner }), MessageTypeDefOf.NegativeEvent, true);
			}
			else
			{
				Log.Warning("[RimTalk-ExpandActions] ExecuteRomanceChange: unknown type '" + type + "'");
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteRomanceChange failed: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	public static void ExecuteInspiration(Pawn pawn, string type)
	{
		try
		{
			if (pawn == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteInspiration: pawn is null");
				return;
			}
			if (pawn.Dead)
			{
				Log.Warning($"[RimTalk-ExpandActions] ExecuteInspiration: {pawn.Name} is dead");
				return;
			}
			if (!pawn.RaceProps.Humanlike)
			{
				Log.Warning($"[RimTalk-ExpandActions] ExecuteInspiration: {pawn.Name} is not humanlike and cannot be inspired");
				return;
			}
			InspirationDef val = null;
			type = ((type != null) ? type.ToLower() : "");
			switch (type)
			{
				case "frenzy_shoot":
					val = DefDatabase<InspirationDef>.GetNamedSilentFail("Frenzy_Shoot");
					break;
				case "frenzy_work":
					val = DefDatabase<InspirationDef>.GetNamedSilentFail("Frenzy_Work");
					break;
				case "inspired_trade":
					val = DefDatabase<InspirationDef>.GetNamedSilentFail("Inspired_Trade");
					if (val == null)
					{
						val = DefDatabase<InspirationDef>.GetNamedSilentFail("InspiredTrade");
					}
					break;
				default:
					Log.Warning($"[RimTalk-ExpandActions] ExecuteInspiration: unknown inspiration type '{type}'");
					return;
			}
			if (val == null)
			{
				Log.Warning($"[RimTalk-ExpandActions] ExecuteInspiration: no inspiration def found for '{type}'");
			}
			else if (pawn.mindState != null && pawn.mindState.inspirationHandler != null)
			{
				if (pawn.mindState.inspirationHandler.TryStartInspiration(val, (string)null, true))
				{
					Log.Message($"[RimTalk-ExpandActions] {pawn.Name.ToStringShort} gained an inspiration: {((Def)val).LabelCap}");
					Messages.Message($"{pawn.Name.ToStringShort} is suddenly inspired! ({((Def)val).LabelCap})", new LookTargets(pawn), MessageTypeDefOf.PositiveEvent, true);
				}
				else
				{
					Log.Warning($"[RimTalk-ExpandActions] {pawn.Name.ToStringShort} could not be inspired (they may already have an inspiration)");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error($"[RimTalk-ExpandActions] ExecuteInspiration failed: {ex.Message}\n{ex.StackTrace}");
		}
	}

	public static void ExecuteRest(Pawn pawn, bool immediate)
	{
		try
		{
			if (pawn == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteRest: pawn is null");
			}
			else if (pawn.Dead)
			{
				Log.Warning($"[RimTalk-ExpandActions] ExecuteRest: {pawn.Name} is dead");
			}
			else if (immediate)
			{
				if (pawn.needs?.rest != null)
				{
					((Need)pawn.needs.rest).CurLevel = 0f;
					Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " passed out from extreme exhaustion");
					Messages.Message(pawn.Name.ToStringShort + " suddenly collapsed!", new LookTargets(pawn), MessageTypeDefOf.NegativeEvent, true);
				}
			}
			else if (pawn.jobs != null)
			{
				pawn.jobs.EndCurrentJob((JobCondition)16, true, true);
				Building_Bed val = RestUtility.FindBedFor(pawn);
				if (val != null)
				{
					Job val2 = JobMaker.MakeJob(JobDefOf.LayDown, val);
					pawn.jobs.TryTakeOrderedJob(val2, (JobTag?)JobTag.Misc, false);
					Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " is heading to bed to rest");
				}
				else
				{
					Job val3 = JobMaker.MakeJob(JobDefOf.LayDown, ((Thing)pawn).Position);
					pawn.jobs.TryTakeOrderedJob(val3, (JobTag?)JobTag.Misc, false);
					Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " is resting on the ground");
				}
				Messages.Message(pawn.Name.ToStringShort + " went to rest.", new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, true);
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteRest failed: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	public static void ExecuteGift(Pawn pawn, string itemKeyword)
	{
		try
		{
			if (pawn == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteGift: pawn is null");
			}
			else if (pawn.Dead)
			{
				Log.Warning($"[RimTalk-ExpandActions] ExecuteGift: {pawn.Name} is dead");
			}
			else if (pawn.inventory?.innerContainer != null && ((ThingOwner)pawn.inventory.innerContainer).Count > 0)
			{
				string value = itemKeyword?.ToLower()?.Trim() ?? "";
				Thing val = null;
				if (!string.IsNullOrEmpty(value))
				{
					foreach (Thing item in pawn.inventory.innerContainer)
					{
						string text = ((Entity)item).LabelShort?.ToLower() ?? "";
						string text2 = item.def?.defName?.ToLower() ?? "";
						if (text.Contains(value) || text2.Contains(value))
						{
							val = item;
							break;
						}
					}
				}
				if (val == null)
				{
					val = pawn.inventory.innerContainer[0];
				}
				if (val != null)
				{
					int stackCount = val.stackCount;
					string labelShort = ((Entity)val).LabelShort;
					if (pawn.inventory.innerContainer.TryDrop(val, ((Thing)pawn).Position, ((Thing)pawn).Map, (ThingPlaceMode)1, out Thing val2, (Action<Thing, int>)null, (Predicate<IntVec3>)null))
					{
						Log.Message($"[RimTalk-ExpandActions] {pawn.Name.ToStringShort} gave away {labelShort} x{stackCount}");
						Messages.Message(pawn.Name.ToStringShort + " gave away " + labelShort + "!", new LookTargets(val2), MessageTypeDefOf.PositiveEvent, true);
					}
					else
					{
						Log.Warning("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " could not drop the item");
					}
				}
				else
				{
					Log.Message("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " has nothing in their inventory matching '" + itemKeyword + "'");
					Messages.Message(pawn.Name.ToStringShort + " isn't carrying anything like that.", new LookTargets(pawn), MessageTypeDefOf.RejectInput, true);
				}
			}
			else
			{
				Log.Warning("[RimTalk-ExpandActions] " + pawn.Name.ToStringShort + " has nothing in their inventory");
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteGift failed: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	public static void ExecuteSocialDining(Pawn initiator, Pawn target)
	{
		try
		{
			if (initiator == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteSocialDining: initiator is null");
				return;
			}
			if (target == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteSocialDining: target is null");
				return;
			}
			if (initiator.Dead || target.Dead)
			{
				Log.Warning("[RimTalk-ExpandActions] ExecuteSocialDining: a pawn is dead");
				return;
			}
			if (!((Thing)initiator).Spawned || !((Thing)target).Spawned)
			{
				Log.Warning("[RimTalk-ExpandActions] ExecuteSocialDining: a pawn is not on the map");
				return;
			}
			if (((Thing)initiator).Map != ((Thing)target).Map)
			{
				Log.Warning("[RimTalk-ExpandActions] ExecuteSocialDining: " + initiator.Name.ToStringShort + " and " + target.Name.ToStringShort + " are not on the same map");
				return;
			}
			if (initiator.Downed || target.Downed)
			{
				Log.Warning("[RimTalk-ExpandActions] ExecuteSocialDining: a pawn is downed and cannot eat");
				return;
			}
			if (!FoodSharingUtility.IsSafeToDisturb(initiator))
			{
				Log.Message("[RimTalk-ExpandActions] " + initiator.Name.ToStringShort + " cannot eat right now (busy or in combat)");
				return;
			}
			if (!FoodSharingUtility.IsSafeToDisturb(target))
			{
				Log.Message("[RimTalk-ExpandActions] " + target.Name.ToStringShort + " cannot eat right now (busy or in combat)");
				return;
			}
			Thing val = FoodSharingUtility.FindFoodForSharing(initiator, target);
			if (val == null)
			{
				Log.Message("[RimTalk-ExpandActions] " + initiator.Name.ToStringShort + " could not find any food to share");
				if (!Prefs.DevMode)
				{
					RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
					if (settings == null || !settings.showActionMessages)
					{
						return;
					}
				}
				Messages.Message(initiator.Name.ToStringShort + " wanted to invite " + target.Name.ToStringShort + " to eat together, but could not find suitable food.", new LookTargets(initiator), MessageTypeDefOf.RejectInput, true);
			}
			else if (FoodSharingUtility.TryTriggerShareFood(initiator, target, val))
			{
				Log.Message("[RimTalk-ExpandActions] " + initiator.Name.ToStringShort + " invited " + target.Name.ToStringShort + " to share a meal");
				RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
				if (settings2 != null && settings2.showActionMessages)
				{
					Messages.Message(initiator.Name.ToStringShort + " invited " + target.Name.ToStringShort + " to eat together.", new LookTargets((IEnumerable<Pawn>)new Pawn[2] { initiator, target }), MessageTypeDefOf.PositiveEvent, true);
				}
			}
			else
			{
				Log.Warning("[RimTalk-ExpandActions] " + initiator.Name.ToStringShort + " invited " + target.Name.ToStringShort + " to share a meal, but it failed");
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteSocialDining failed: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	public static bool ExecuteSocialRelax(Pawn initiator, List<Pawn> participants)
	{
		try
		{
			if (initiator == null)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteSocialRelax: initiator is null");
				return false;
			}
			if (participants == null || participants.Count == 0)
			{
				Log.Error("[RimTalk-ExpandActions] ExecuteSocialRelax: the participant list is empty");
				return false;
			}
			Log.Message($"[RimTalk-ExpandActions] Starting social relaxation; participants: {participants.Count}");
			int num = 0;
			foreach (Pawn participant in participants)
			{
				if (participant == null || participant.Dead || !((Thing)participant).Spawned)
				{
					continue;
				}
				try
				{
					if (participant.needs?.mood != null)
					{
						Thought_Memory val = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.Catharsis);
						if (val != null)
						{
							participant.needs.mood.thoughts.memories.TryGainMemory(val, (Pawn)null);
						}
					}
					if (participant.timetable != null)
					{
						participant.timetable.SetAssignment(GenLocalDate.HourOfDay((Thing)(object)participant), TimeAssignmentDefOf.Joy);
					}
					if (participant.mindState != null)
					{
						participant.mindState.lastInventoryRawFoodUseTick = 0;
					}
					num++;
					Log.Message("[RimTalk-ExpandActions]   " + ((Entity)participant).LabelShort + " starts relaxing socially");
				}
				catch (Exception ex)
				{
					Log.Error("[RimTalk-ExpandActions] ExecuteSocialRelax: error while handling " + ((Entity)participant).LabelShort + ": " + ex.Message);
				}
			}
			if (num > 0)
			{
				string text = $"{num} pawn(s) started relaxing socially";
				Messages.Message(text, MessageTypeDefOf.PositiveEvent, true);
				Log.Message("[RimTalk-ExpandActions] Success: " + text);
				return true;
			}
			Log.Warning("[RimTalk-ExpandActions] ExecuteSocialRelax: no pawn managed to start relaxing socially");
			return false;
		}
		catch (Exception ex2)
		{
			Log.Error("[RimTalk-ExpandActions] ExecuteSocialRelax threw an exception: " + ex2.Message + "\n" + ex2.StackTrace);
			return false;
		}
	}
}