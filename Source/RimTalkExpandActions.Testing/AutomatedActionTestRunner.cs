using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimTalkExpandActions.Memory.Actions;
using RimTalkExpandActions.Memory.AI;
using RimTalkExpandActions.SocialDining;
using RimWorld;
using Verse;

namespace RimTalkExpandActions.Testing;

public static class AutomatedActionTestRunner
{
	public class TestReport
	{
		public int TotalTests;

		public int PassedTests;

		public int FailedTests;

		public List<string> Results = new List<string>();
	}

	[DebugAction(/*Could not decode attribute arguments.*/)]
	public static void RunAllTestsFromDebugAction()
	{
		RunAllAutomatedTests();
	}

	public static TestReport RunAllAutomatedTests()
	{
		TestReport testReport = new TestReport();
		Log.Message("[GABS_TEST] ================= Starting the full automated test run =================");
		TestTagParsingAndCleaning(testReport);
		Map val = Find.CurrentMap ?? Find.Maps?.FirstOrDefault();
		if (val == null)
		{
			Log.Error("[GABS_TEST] Failed: the current map is null; cannot run the in-world action tests");
			testReport.FailedTests++;
			return testReport;
		}
		var (val2, val3) = SetupTwoDistinctColonists(val);
		if (val2 == null || val3 == null || val2 == val3)
		{
			Log.Error("[GABS_TEST] Failed: could not prepare two separate test colonists");
			testReport.FailedTests++;
			return testReport;
		}
		Log.Message("[GABS_TEST] Test pawns ready: Actor=" + ((Entity)val2).LabelShort + ", Partner=" + ((Entity)val3).LabelShort);
		TestSocialAndSpecialActions(val2, val3, val, testReport);
		TestWorkActions(val2, val3, val, testReport);
		TestSocialDiningJobDriver(val2, val3, val, testReport);
		Log.Message($"[GABS_TEST] ================= Tests finished: passed {testReport.PassedTests}/{testReport.TotalTests}, failed {testReport.FailedTests} =================");
		Messages.Message($"[GABS] Automated tests finished: {testReport.PassedTests}/{testReport.TotalTests} passed", MessageTypeDefOf.PositiveEvent, false);
		return testReport;
	}

	private static void TestTagParsingAndCleaning(TestReport report)
	{
		Log.Message("[GABS_TEST] --- Stage 1: tag parsing and cleaning ---");
		(string, string, string)[] array = new (string, string, string)[11]
		{
			("OK, I'll go chop some wood right now!<action name=\"chop_wood\"/>", "chop_wood", "OK, I'll go chop some wood right now!"),
			("I'll chop 3 woods now.<action>chop_wood</action>", "chop_wood:3", "I'll chop 3 woods now."),
			("I'll chop trees now.<action>chop_wood:3</action>", "chop_wood:3", "I'll chop trees now."),
			("I'll haul wood now.<action>haul_items:wood:3</action>", "haul_items:wood:3", "I'll haul wood now."),
			("I can't find any clothes.<action>haul_items:clothes</action>", "haul_items:clothes", "I can't find any clothes."),
			("I'll craft rifles.<action>craft_item:assault_rifle:4</action>", "craft_item:assault_rifle:4", "I'll craft rifles."),
			("I agree to join you.<action>recruit_agree</action>", "recruit_agree", "I agree to join you."),
			("Let's go have a drink!<act name=\"social_relax\"/>", "social_relax", "Let's go have a drink!"),
			("I accept your confession.<intent>romance_accept</intent>", "romance_accept", "I accept your confession."),
			("Going to rest now{\"action\": \"force_rest\"}", "force_rest", "Going to rest now"),
			("Lovely weather today, let's go for a walk!", "none", "Lovely weather today, let's go for a walk!")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, string) tuple = array[i];
			report.TotalTests++;
			LLMTagParser.ParseResult parseResult = LLMTagParser.Parse(tuple.Item1);
			string text = LLMTagParser.CleanResponse(tuple.Item1);
			bool num = (tuple.Item2 == "none" && !parseResult.Success) || (parseResult.Success && parseResult.TagValue.Equals(tuple.Item2, StringComparison.OrdinalIgnoreCase));
			bool flag = text.Trim() == tuple.Item3.Trim() && !text.Contains("<action") && !text.Contains("<act") && !text.Contains("<intent");
			if (num & flag)
			{
				report.PassedTests++;
				Log.Message("[GABS_TEST] PASS: parsed [" + tuple.Item2 + "] correctly; cleaned text -> \"" + text + "\"");
			}
			else
			{
				report.FailedTests++;
				Log.Error("[GABS_TEST] FAIL: input \"" + tuple.Item1 + "\" -> parsed value: '" + parseResult.TagValue + "' (expected: '" + tuple.Item2 + "'), cleaned: \"" + text + "\"");
			}
		}
	}

	private static void TestSocialAndSpecialActions(Pawn actor, Pawn partner, Map map, TestReport report)
	{
		Log.Message("[GABS_TEST] --- Stage 2: social and special interactions ---");
		RunActionTest("drop_weapon", report, () =>
		{
			if (actor.equipment.Primary == null)
			{
				ThingWithComps val = (ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamedSilentFail("Gun_Autopistol") ?? ThingDefOf.WoodLog, (ThingDef)null);
				actor.equipment.AddEquipment(val);
			}
			ActionExecutor.Execute("drop_weapon", actor, partner);
			return actor.equipment.Primary == null;
		});
		RunActionTest("romance_accept", report, () =>
		{
			if (actor.relations.DirectRelationExists(PawnRelationDefOf.Lover, partner))
			{
				actor.relations.RemoveDirectRelation(PawnRelationDefOf.Lover, partner);
			}
			ActionExecutor.Execute("romance_accept", actor, partner);
			return actor.relations.DirectRelationExists(PawnRelationDefOf.Lover, partner);
		});
		RunActionTest("romance_breakup", report, () =>
		{
			if (!actor.relations.DirectRelationExists(PawnRelationDefOf.Lover, partner))
			{
				actor.relations.AddDirectRelation(PawnRelationDefOf.Lover, partner);
			}
			ActionExecutor.Execute("romance_breakup", actor, partner);
			return !actor.relations.DirectRelationExists(PawnRelationDefOf.Lover, partner);
		});
		RunActionTest("inspire_fight", report, () =>
		{
			InspirationHandler inspirationHandler = actor.mindState.inspirationHandler;
			if (inspirationHandler != null)
			{
				inspirationHandler.Reset();
			}
			ActionExecutor.Execute("inspire_fight", actor, partner);
			return actor.Inspired;
		});
		RunActionTest("inspire_work", report, () =>
		{
			InspirationHandler inspirationHandler = actor.mindState.inspirationHandler;
			if (inspirationHandler != null)
			{
				inspirationHandler.Reset();
			}
			ActionExecutor.Execute("inspire_work", actor, partner);
			return actor.Inspired;
		});
		RunActionTest("force_rest", report, () =>
		{
			actor.jobs.StopAll(true, true);
			ActionExecutor.Execute("force_rest", actor, partner);
			return actor.CurJob != null;
		});
		RunActionTest("recruit_agree", report, () =>
		{
			Pawn val = SetupTestNonColonist(map);
			if (val == null)
			{
				return false;
			}
			ActionExecutor.Execute("recruit_agree", val, actor);
			return ((Thing)val).Faction == Faction.OfPlayer;
		});
	}

	private static void TestWorkActions(Pawn actor, Pawn partner, Map map, TestReport report)
	{
		Log.Message("[GABS_TEST] --- Stage 3: everyday work actions (10 kinds) ---");
		RunActionTest("chop_wood", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsurePlantTarget(actor, map, ThingDefOf.Plant_TreeOak);
			return WorkActionsUtility.ExecuteChopWood(actor);
		});
		RunActionTest("mine_rock", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureMineableTarget(actor, map);
			return WorkActionsUtility.ExecuteMine(actor);
		});
		RunActionTest("clean_filth", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureFilthTarget(actor, map);
			return WorkActionsUtility.ExecuteClean(actor);
		});
		RunActionTest("extinguish_fire", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureFireTarget(actor, map);
			bool result = WorkActionsUtility.ExecuteExtinguishFire(actor);
			ClearTestFires(((Thing)actor).Position, map);
			return result;
		});
		RunActionTest("haul_items", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureHaulableTarget(actor, map);
			return WorkActionsUtility.ExecuteHaul(actor);
		});
		RunActionTest("repair_building", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureDamagedBuildingTarget(actor, map);
			return WorkActionsUtility.ExecuteRepair(actor);
		});
		RunActionTest("cook_meal", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureStoveWithBill(actor, map);
			return WorkActionsUtility.ExecuteCook(actor);
		});
		RunActionTest("harvest_crops", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureHarvestableCropTarget(actor, map);
			return WorkActionsUtility.ExecuteHarvest(actor);
		});
		RunActionTest("tend_patient", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureWoundedPatient(partner);
			return WorkActionsUtility.ExecuteTend(actor, partner);
		});
		RunActionTest("do_research", report, () =>
		{
			actor.jobs.StopAll(true, true);
			EnsureResearchBench(actor, map);
			return WorkActionsUtility.ExecuteResearch(actor);
		});
	}

	private static void TestSocialDiningJobDriver(Pawn actor, Pawn partner, Map map, TestReport report)
	{
		Log.Message("[GABS_TEST] --- Stage 4: social dining JobDriver and two-pawn reservation ---");
		RunActionTest("social_dining_jobdriver", report, () =>
		{
			actor.jobs.StopAll(true, true);
			partner.jobs.StopAll(true, true);
			Thing val = ThingMaker.MakeThing(ThingDefOf.MealSimple, (ThingDef)null);
			GenPlace.TryPlaceThing(val, ((Thing)actor).Position, map, (ThingPlaceMode)1, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
			bool flag = FoodSharingUtility.TryTriggerShareFood(actor, partner, val);
			Log.Message($"[GABS_TEST] Shared-meal dispatch result: TriggerOk={flag}");
			return flag;
		});
	}

	private static void RunActionTest(string testName, TestReport report, Func<bool> testFunc)
	{
		report.TotalTests++;
		try
		{
			if (testFunc())
			{
				report.PassedTests++;
				Log.Message("[GABS_TEST] PASS: [" + testName + "] executed and the state / job assignment is correct");
			}
			else
			{
				report.FailedTests++;
				Log.Error("[GABS_TEST] FAIL: [" + testName + "] returned false or the post-condition check failed");
			}
		}
		catch (Exception ex)
		{
			report.FailedTests++;
			Log.Error("[GABS_TEST] EXCEPTION: [" + testName + "] threw an unhandled exception: " + ex.Message + "\n" + ex.StackTrace);
		}
	}

	private static (Pawn actor, Pawn partner) SetupTwoDistinctColonists(Map map)
	{
		List<Pawn> list = map.mapPawns.FreeColonistsSpawned.ToList();
		Pawn val = ((list.Count > 0) ? list[0] : null);
		Pawn val2 = ((list.Count > 1) ? list[1] : null);
		if (val == null)
		{
			val = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer, null);
			GenSpawn.Spawn((Thing)(object)val, map.Center, map, (WipeMode)0);
		}
		if (val2 == null || val2 == val)
		{
			val2 = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer, null);
			GenSpawn.Spawn((Thing)(object)val2, map.Center + new IntVec3(2, 0, 0), map, (WipeMode)0);
		}
		return (actor: val, partner: val2);
	}

	private static Pawn SetupTestNonColonist(Map map)
	{
		Faction val = GenCollection.FirstOrDefault<Faction>(Find.FactionManager.AllFactionsListForReading, (Predicate<Faction>)((Faction f) => f != Faction.OfPlayer && !FactionUtility.HostileTo(f, Faction.OfPlayer))) ?? Faction.OfAncients;
		Pawn val2 = PawnGenerator.GeneratePawn(PawnKindDefOf.AncientSoldier, val, null);
		GenSpawn.Spawn((Thing)(object)val2, map.Center + new IntVec3(3, 0, 3), map, (WipeMode)0);
		return val2;
	}

	private static void EnsurePlantTarget(Pawn pawn, Map map, ThingDef treeDef)
	{
		Plant val = (Plant)ThingMaker.MakeThing(treeDef ?? ThingDefOf.Plant_TreeOak, (ThingDef)null);
		val.Growth = 1f;
		GenPlace.TryPlaceThing((Thing)val, ((Thing)pawn).Position + new IntVec3(2, 0, 2), map, (ThingPlaceMode)1, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
	}

	private static void EnsureMineableTarget(Pawn pawn, Map map)
	{
		IntVec3 val = ((Thing)pawn).Position + new IntVec3(2, 0, 0);
		if (GenGrid.InBounds(val, map))
		{
			GenPlace.TryPlaceThing((Thing)(Building)ThingMaker.MakeThing(ThingDefOf.MineableSteel, (ThingDef)null), val, map, (ThingPlaceMode)0, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
		}
	}

	private static void EnsureFilthTarget(Pawn pawn, Map map)
	{
		FilthMaker.TryMakeFilth(((Thing)pawn).Position + new IntVec3(1, 0, 0), map, ThingDefOf.Filth_Trash, 1, (FilthSourceFlags)0, true);
	}

	private static void EnsureFireTarget(Pawn pawn, Map map)
	{
		IntVec3 val = ((Thing)pawn).Position + new IntVec3(2, 0, 1);
		if (GenGrid.InBounds(val, map))
		{
			GenPlace.TryPlaceThing(ThingMaker.MakeThing(ThingDefOf.WoodLog, (ThingDef)null), val, map, (ThingPlaceMode)0, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
			FireUtility.TryStartFireIn(val, map, 0.8f, (Thing)null, (SimpleCurve)null);
		}
	}

	private static void ClearTestFires(IntVec3 pos, Map map)
	{
		foreach (IntVec3 item in GenRadial.RadialCellsAround(pos, 8f, true))
		{
			if (GenGrid.InBounds(item, map))
			{
				Thing firstThing = GridsUtility.GetFirstThing(item, map, ThingDefOf.Fire);
				if (firstThing != null)
				{
					firstThing.Destroy((DestroyMode)0);
				}
			}
		}
	}

	private static void EnsureHaulableTarget(Pawn pawn, Map map)
	{
		IntVec3 val = ((Thing)pawn).Position + new IntVec3(6, 0, 6);
		if (GenGrid.InBounds(val, map) && map.zoneManager.ZoneAt(val) == null)
		{
			Zone_Stockpile val2 = new Zone_Stockpile((StorageSettingsPreset)0, map.zoneManager);
			map.zoneManager.RegisterZone((Zone)(object)val2);
			((Zone)val2).AddCell(val);
		}
		IntVec3 val3 = ((Thing)pawn).Position + new IntVec3(2, 0, 2);
		if (map.zoneManager.ZoneAt(val3) != null)
		{
			map.zoneManager.DeregisterZone(map.zoneManager.ZoneAt(val3));
		}
		Thing val4 = ThingMaker.MakeThing(ThingDefOf.WoodLog, (ThingDef)null);
		val4.stackCount = 20;
		GenPlace.TryPlaceThing(val4, val3, map, (ThingPlaceMode)1, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
	}

	private static void EnsureDamagedBuildingTarget(Pawn pawn, Map map)
	{
		IntVec3 val = ((Thing)pawn).Position + new IntVec3(1, 0, 2);
		Building_Door val2 = (Building_Door)ThingMaker.MakeThing(ThingDefOf.Door, ThingDefOf.WoodLog);
		((Thing)val2).SetFaction(Faction.OfPlayer, (Pawn)null);
		((Thing)val2).HitPoints = 50;
		GenPlace.TryPlaceThing((Thing)val2, val, map, (ThingPlaceMode)0, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
	}

	private static void EnsureStoveWithBill(Pawn pawn, Map map)
	{
		ThingDef val = DefDatabase<ThingDef>.GetNamedSilentFail("ElectricStove") ?? DefDatabase<ThingDef>.GetNamedSilentFail("FueledStove");
		if (val != null)
		{
			Building_WorkTable val2 = (Building_WorkTable)ThingMaker.MakeThing(val, (ThingDef)null);
			((Thing)val2).SetFaction(Faction.OfPlayer, (Pawn)null);
			GenPlace.TryPlaceThing((Thing)(object)val2, ((Thing)pawn).Position + new IntVec3(3, 0, 0), map, (ThingPlaceMode)1, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
			RecipeDef namedSilentFail = DefDatabase<RecipeDef>.GetNamedSilentFail("CookMealSimple");
			if (namedSilentFail != null && (val2.BillStack == null || val2.BillStack.Count == 0))
			{
				Bill val3 = BillUtility.MakeNewBill(namedSilentFail, (Precept_ThingStyle)null);
				val2.BillStack.AddBill(val3);
			}
		}
	}

	private static void EnsureHarvestableCropTarget(Pawn pawn, Map map)
	{
		Plant val = (Plant)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamedSilentFail("Plant_Rice") ?? ThingDefOf.Plant_TreeOak, (ThingDef)null);
		val.Growth = 1f;
		GenPlace.TryPlaceThing((Thing)val, ((Thing)pawn).Position + new IntVec3(1, 0, 3), map, (ThingPlaceMode)1, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
	}

	private static void EnsureWoundedPatient(Pawn patient)
	{
		if (patient != null)
		{
			BodyPartRecord part = patient.health.hediffSet
				.GetNotMissingParts((BodyPartHeight)0, (BodyPartDepth)0, (BodyPartTagDef)null, (BodyPartRecord)null)
				.FirstOrDefault();

			DamageInfo val = new DamageInfo(
				DamageDefOf.Cut,
				5f,
				0f,
				-1f,
				(Thing)null,
				part,
				(ThingDef)null,
				DamageInfo.SourceCategory.ThingOrUnknown,
				(Thing)null,
				true,
				true,
				(QualityCategory)2,
				true,
				false);
			((Thing)patient).TakeDamage(val);
		}
	}

	private static void EnsureResearchBench(Pawn pawn, Map map)
	{
		Building_ResearchBench val = (Building_ResearchBench)ThingMaker.MakeThing(ThingDefOf.SimpleResearchBench, ThingDefOf.WoodLog);
		((Thing)val).SetFaction(Faction.OfPlayer, (Pawn)null);
		GenPlace.TryPlaceThing((Thing)val, ((Thing)pawn).Position + new IntVec3(4, 0, 0), map, (ThingPlaceMode)1, (Action<Thing, int>)null, (Predicate<IntVec3>)null, (Rot4?)null, 1);
		if (Find.ResearchManager.GetProject((KnowledgeCategoryDef)null) == null)
		{
			ResearchProjectDef currentProject = DefDatabase<ResearchProjectDef>.AllDefsListForReading.FirstOrDefault();
			Find.ResearchManager.SetCurrentProject(currentProject);
		}
	}
}