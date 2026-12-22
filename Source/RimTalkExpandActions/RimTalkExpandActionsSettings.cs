using System;
using System.Collections.Generic;
using Verse;

namespace RimTalkExpandActions;

public class RimTalkExpandActionsSettings : ModSettings
{
	public bool showActionMessages = true;

	public bool enableDetailedLogging;

	public List<string> enabledJobTriggers = new List<string>();

	public bool enableRecruit = true;

	public bool enableDropWeapon = true;

	public bool enableRomance = true;

	public bool enableInspiration = true;

	public bool enableRest = true;

	public bool enableGift = true;

	public bool enableSocialDining = true;

	public bool enableSocialRelax = true;

	public bool enableWork = true;

	public bool enableTalkingHeadAnimation = true;

	public int maxQueuedTargetsPerAction = 10;

	private static readonly HashSet<string> WorkIntentTags = new HashSet<string>
	{
		"chop_wood", "cut_plants", "cut_tree", "mine_rock", "mine", "mining", "clean_filth", "clean", "cleaning", "extinguish_fire",
		"firefight", "haul_items", "haul", "hauling", "repair_building", "repair", "cook_meal", "cook", "cooking", "harvest_crops",
		"harvest", "tend_patient", "doctor", "tend", "do_research", "research", "work", "do_work", "go_work"
	};

	public bool IsActionEnabled(string intentTag)
	{
		switch (intentTag)
		{
			case "recruit_agree":
				return enableRecruit;
			case "drop_weapon":
				return enableDropWeapon;
			case "romance_accept":
			case "romance_breakup":
				return enableRomance;
			case "inspire_fight":
			case "inspire_work":
				return enableInspiration;
			case "force_rest":
				return enableRest;
			case "give_item":
				return enableGift;
			case "social_dining":
				return enableSocialDining;
			case "social_relax":
				return enableSocialRelax;
			default:
				return enableWork;
		}
	}

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref showActionMessages, "showActionMessages", true, false);
		Scribe_Values.Look(ref enableDetailedLogging, "enableDetailedLogging", false, false);
		Scribe_Values.Look(ref enableRecruit, "enableRecruit", true, false);
		Scribe_Values.Look(ref enableDropWeapon, "enableDropWeapon", true, false);
		Scribe_Values.Look(ref enableRomance, "enableRomance", true, false);
		Scribe_Values.Look(ref enableInspiration, "enableInspiration", true, false);
		Scribe_Values.Look(ref enableRest, "enableRest", true, false);
		Scribe_Values.Look(ref enableGift, "enableGift", true, false);
		Scribe_Values.Look(ref enableSocialDining, "enableSocialDining", true, false);
		Scribe_Values.Look(ref enableSocialRelax, "enableSocialRelax", true, false);
		Scribe_Values.Look(ref enableWork, "enableWork", true, false);
		Scribe_Values.Look(ref enableTalkingHeadAnimation, "enableTalkingHeadAnimation", true, false);
		Scribe_Collections.Look(ref enabledJobTriggers, "enabledJobTriggers", LookMode.Value);
		Scribe_Values.Look(ref maxQueuedTargetsPerAction, "maxQueuedTargetsPerAction", 10);
		if (Scribe.mode == LoadSaveMode.PostLoadInit)
			maxQueuedTargetsPerAction = Math.Max(1, Math.Min(20, maxQueuedTargetsPerAction));
		if (Scribe.mode == LoadSaveMode.PostLoadInit && enabledJobTriggers == null)
		{
			enabledJobTriggers = new List<string>();
		}
	}

	public void ResetToDefault()
	{
		showActionMessages = true;
		enableDetailedLogging = false;
		enableRecruit = true;
		enableDropWeapon = true;
		enableRomance = true;
		enableInspiration = true;
		enableRest = true;
		enableGift = true;
		enableSocialDining = true;
		enableSocialRelax = true;
		enableWork = true;
		enableTalkingHeadAnimation = true;
		maxQueuedTargetsPerAction = 10;
		if (enabledJobTriggers == null)
		{
			enabledJobTriggers = new List<string>();
		}
		else
		{
			enabledJobTriggers.Clear();
		}
	}
}
