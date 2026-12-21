using System.Collections.Generic;

namespace RimTalkExpandActions.Memory.Utils;

public static class BehaviorRuleContents
{
	private static Dictionary<string, RuleDefinition> _rules;

	public static Dictionary<string, RuleDefinition> GetAllRules()
	{
		if (_rules == null)
		{
			_rules = new Dictionary<string, RuleDefinition>
			{
				{
					"expand-action-recruit",
					new RuleDefinition("expand-action-recruit", "RimTalk_ExpandActions_Rule_Recruit", "[Rule-Recruit] When you reach an agreement and clearly agree to join the colony, append <action>recruit_agree</action> at the end of your reply. If you refuse, do not add any action tag.", 0.95f, "recruit_agree")
				},
				{
					"expand-action-romance",
					new RuleDefinition("expand-action-romance", "RimTalk_ExpandActions_Rule_Romance", "[Rule-Romance] When you accept a confession or become lovers, append <action>romance_accept</action> at the end of your reply. If you break up, append <action>romance_breakup</action>.", 0.9f, "romance_accept")
				},
				{
					"expand-action-surrender",
					new RuleDefinition("expand-action-surrender", "RimTalk_ExpandActions_Rule_Surrender", "[Rule-Surrender] When you decide to stop resisting or hand over your weapon, append <action>drop_weapon</action> at the end of your reply.", 0.85f, "drop_weapon")
				},
				{
					"expand-action-social-dining",
					new RuleDefinition("expand-action-social-dining", "RimTalk_ExpandActions_Rule_SocialDining", "[Rule-SocialDining] Only when both sides clearly agree to eat together (one invites and the other accepts) append <action>social_dining</action> at the end of your reply. Merely talking about food without an agreement must never produce this tag.", 0.8f, "social_dining")
				},
				{
					"expand-action-social-relax",
					new RuleDefinition("expand-action-social-relax", "RimTalk_ExpandActions_Rule_SocialRelax", "[Rule-SocialRelax] Only when both sides clearly agree on a specific leisure activity together (watching TV, having a drink, playing music, chess, a party) append <action>social_relax</action> at the end of your reply. Ordinary small talk, greetings, daily conversation or talk about work must never produce this tag.", 0.8f, "social_relax")
				},
				{
					"expand-action-rest",
					new RuleDefinition("expand-action-rest", "RimTalk_ExpandActions_Rule_Rest", "[Rule-Rest] When you are exhausted and need to lie down and rest right away, append <action>force_rest</action> at the end of your reply.", 0.75f, "force_rest")
				},
				{
					"expand-action-inspiration-fight",
					new RuleDefinition("expand-action-inspiration-fight", "RimTalk_ExpandActions_Rule_InspirationFight", "[Rule-FightInspiration] When you are roused into a fighting spirit, append <action>inspire_fight</action> at the end of your reply.", 0.75f, "inspire_fight")
				},
				{
					"expand-action-inspiration-work",
					new RuleDefinition("expand-action-inspiration-work", "RimTalk_ExpandActions_Rule_InspirationWork", "[Rule-WorkInspiration] When you are encouraged into working harder, append <action>inspire_work</action> at the end of your reply.", 0.75f, "inspire_work")
				},
				{
					"expand-action-gift",
					new RuleDefinition("expand-action-gift", "RimTalk_ExpandActions_Rule_Gift", "[Rule-Gift] When you decide to give the other person an item you carry, append <action>give_item</action> at the end of your reply.", 0.7f, "give_item")
				},
				{
					"expand-action-chop-wood",
					new RuleDefinition("expand-action-chop-wood", "RimTalk_ExpandActions_Rule_ChopWood", "[Rule-ChopWood] When you agree to go chop trees / cut wood, append <action>chop_wood</action> at the end of your reply.", 0.7f, "chop_wood")
				},
				{
					"expand-action-mine",
					new RuleDefinition("expand-action-mine", "RimTalk_ExpandActions_Rule_Mine", "[Rule-Mine] When you agree to go mining / quarrying, append <action>mine_rock</action> at the end of your reply.", 0.7f, "mine_rock")
				},
				{
					"expand-action-clean",
					new RuleDefinition("expand-action-clean", "RimTalk_ExpandActions_Rule_Clean", "[Rule-Clean] When you agree to go clean up filth, append <action>clean_filth</action> at the end of your reply.", 0.7f, "clean_filth")
				},
				{
					"expand-action-firefight",
					new RuleDefinition("expand-action-firefight", "RimTalk_ExpandActions_Rule_ExtinguishFire", "[Rule-Firefight] When you go to put out a fire, append <action>extinguish_fire</action> at the end of your reply.", 0.85f, "extinguish_fire")
				},
				{
					"expand-action-haul",
					new RuleDefinition("expand-action-haul", "RimTalk_ExpandActions_Rule_Haul", "[Rule-Haul] When you agree to go haul items / tidy supplies, append <action>haul_items</action> at the end of your reply.", 0.7f, "haul_items")
				},
				{
					"expand-action-repair",
					new RuleDefinition("expand-action-repair", "RimTalk_ExpandActions_Rule_Repair", "[Rule-Repair] When you agree to go repair buildings / fix structures, append <action>repair_building</action> at the end of your reply.", 0.7f, "repair_building")
				},
				{
					"expand-action-cook",
					new RuleDefinition("expand-action-cook", "RimTalk_ExpandActions_Rule_Cook", "[Rule-Cook] When you agree to go cook at a stove, append <action>cook_meal</action> at the end of your reply.", 0.7f, "cook_meal")
				},
				{
					"expand-action-harvest",
					new RuleDefinition("expand-action-harvest", "RimTalk_ExpandActions_Rule_Harvest", "[Rule-Harvest] When you agree to go harvest crops, append <action>harvest_crops</action> at the end of your reply.", 0.7f, "harvest_crops")
				},
				{
					"expand-action-tend",
					new RuleDefinition("expand-action-tend", "RimTalk_ExpandActions_Rule_Tend", "[Rule-Tend] When you agree to go tend / treat the wounded, append <action>tend_patient</action> at the end of your reply.", 0.8f, "tend_patient")
				},
				{
					"expand-action-research",
					new RuleDefinition("expand-action-research", "RimTalk_ExpandActions_Rule_Research", "[Rule-Research] When you agree to go do research at a research bench, append <action>do_research</action> at the end of your reply.", 0.7f, "do_research")
				}
			};
		}
		return _rules;
	}

	public static RuleDefinition GetRule(string ruleId)
	{
		if (!GetAllRules().TryGetValue(ruleId, out var value))
		{
			return null;
		}
		return value;
	}
}
