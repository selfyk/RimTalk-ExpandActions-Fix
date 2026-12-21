using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimTalkExpandActions.Memory.AI;
using RimTalkExpandActions.Patches;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimTalkExpandActions.UI;

public class Window_ActionDebug : Window
{
	private Vector2 scrollPosition = Vector2.zero;

	private Vector2 historyScrollPosition = Vector2.zero;

	private Pawn selectedSpeaker;

	private Pawn selectedListener;

	private string testDialogInput = "OK, I'll go chop some wood! <action>chop_wood</action>";

	private string lastTestResult = "No test run yet";

	private Color lastResultColor = Color.white;

	private int selectedTab;

	public override Vector2 InitialSize
	{
		get
		{
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			return new Vector2(960f, 760f);
		}
	}

	public Window_ActionDebug()
		: base((IWindowDrawing)null)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		base.doCloseX = true;
		base.doCloseButton = false;
		base.closeOnClickedOutside = false;
		base.absorbInputAroundWindow = false;
		base.draggable = true;
		base.resizeable = true;
	}

	[DebugAction(/*Could not decode attribute arguments.*/)]
	public static void OpenDebugWindow()
	{
		Find.WindowStack.Add((Window)(object)new Window_ActionDebug());
	}

	public override void DoWindowContents(Rect inRect)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		float num = inRect.width - 20f;
		float num2 = 0f;
		float num3 = 6f;
		Text.Font = (GameFont)2;
		Widgets.Label(new Rect(0f, num2, num - 200f, 30f), "RimTalk-ExpandActions - Action Debug & Trigger Log");
		Text.Font = (GameFont)1;
		if (Widgets.ButtonText(new Rect(num - 180f, num2, 180f, 28f), "Sync protocol to preset", true, true, true, null))
		{
			SmartPreInjector.RefreshInjection();
			Messages.Message("Action protocol re-synced to the active RimTalk preset.", MessageTypeDefOf.PositiveEvent, false);
		}
		num2 += 30f + num3;
		Widgets.DrawLineHorizontal(0f, num2, num);
		num2 += num3;
		Map val = Find.CurrentMap ?? Find.Maps?.FirstOrDefault();
		if (val == null)
		{
			Widgets.Label(new Rect(0f, num2, num, 30f), "No map is loaded. Open this panel while in a game.");
			return;
		}
		var (flag, text, text2) = SmartPreInjector.GetInjectionStatus();
		Widgets.DrawMenuSection(new Rect(0f, num2, num, 54f));
		GUI.color = (flag ? Color.green : Color.red);
		Widgets.Label(new Rect(10f, num2 + 6f, 180f, 22f), flag ? "● Protocol: injected" : "● Protocol: NOT injected");
		GUI.color = Color.white;
		Widgets.Label(new Rect(200f, num2 + 6f, num - 210f, 22f), "Channel: " + text);
		Widgets.Label(new Rect(10f, num2 + 28f, num - 20f, 22f), "Protocol preview: \"" + ((text2.Length > 90) ? (text2.Substring(0, 90) + "...") : text2) + "\"");
		num2 += 54f + num3;
		float num4 = 220f;
		if (Widgets.ButtonText(new Rect(0f, num2, num4, 30f), $"1. Live dialogue log ({DialogueTriggerTracker.TotalIntercepted})", selectedTab == 0, true, true, null))
		{
			selectedTab = 0;
		}
		if (Widgets.ButtonText(new Rect(num4 + 10f, num2, num4, 30f), "2. Manual actions & tests", selectedTab == 1, true, true, null))
		{
			selectedTab = 1;
		}
		num2 += 30f + num3;
		if (selectedTab == 0)
		{
			DrawTriggerHistoryTab(new Rect(0f, num2, num, inRect.height - num2 - 10f));
		}
		else
		{
			DrawManualActionsTab(new Rect(0f, num2, num, inRect.height - num2 - 10f), val);
		}
	}

	private void DrawTriggerHistoryTab(Rect rect)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0346: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03af: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ed: Unknown result type (might be due to invalid IL or missing references)
		float y = rect.y;
		float width = rect.width;
		Widgets.DrawMenuSection(new Rect(0f, y, width, 32f));
		Widgets.Label(new Rect(10f, y + 6f, width - 120f, 22f), $"Stats: {DialogueTriggerTracker.TotalIntercepted} replies seen | {DialogueTriggerTracker.TotalActionsDetected} with an action tag | {DialogueTriggerTracker.TotalExecutedSuccess} executed | {DialogueTriggerTracker.TotalBlockedBySetting} blocked by settings | {DialogueTriggerTracker.TotalNoAction} without action");
		if (Widgets.ButtonText(new Rect(width - 100f, y + 3f, 90f, 26f), "Clear", true, true, true, null))
		{
			DialogueTriggerTracker.Clear();
		}
		y += 38f;
		List<DialogueTriggerTracker.LogEntry> entries = DialogueTriggerTracker.GetEntries();
		if (entries.Count == 0)
		{
			Widgets.Label(new Rect(0f, y + 20f, width, 40f), "No dialogue intercepted yet. When pawns talk or the AI generates a reply, entries appear here showing the raw output, the extracted tag and what the action did.");
			return;
		}
		Rect val = new Rect(0f, y, width, rect.height - (y - rect.y));
		float num = (float)entries.Count * 96f;
		Rect val2 = new Rect(0f, 0f, width - 20f, num);
		Widgets.BeginScrollView(val, ref historyScrollPosition, val2, true);
		float num2 = 0f;
		foreach (DialogueTriggerTracker.LogEntry item in entries)
		{
			Widgets.DrawMenuSection(new Rect(0f, num2, width - 20f, 90f));
			Color color = Color.gray;
			string text = "[no action tag]";
			if (item.HasActionTag && item.ActionName != "none")
			{
				if (item.IsBlockedBySetting)
				{
					color = Color.yellow;
					text = "[blocked: " + item.ActionName + "]";
				}
				else if (item.ExecutionSuccess)
				{
					color = Color.green;
					text = "[OK: " + item.ActionName + "]";
				}
				else
				{
					color = Color.red;
					text = "[FAILED: " + item.ActionName + "]";
				}
			}
			GUI.color = color;
			Widgets.Label(new Rect(8f, num2 + 4f, 240f, 20f), text + " (" + item.TimeString + ")");
			GUI.color = Color.white;
			Widgets.Label(new Rect(250f, num2 + 4f, width - 280f, 20f), $"Speaker: {item.SpeakerName} -> Target: {item.ListenerName} (Tick: {item.GameTick})");
			Widgets.Label(new Rect(8f, num2 + 26f, width - 36f, 20f), "Raw AI output: \"" + ((item.RawResponse.Length > 90) ? (item.RawResponse.Substring(0, 90) + "...") : item.RawResponse) + "\"");
			Widgets.Label(new Rect(8f, num2 + 48f, width - 36f, 20f), "Displayed text: \"" + ((item.CleanedResponse.Length > 90) ? (item.CleanedResponse.Substring(0, 90) + "...") : item.CleanedResponse) + "\"");
			if (!string.IsNullOrEmpty(item.ExecutionMessage))
			{
				GUI.color = (item.ExecutionSuccess ? Color.green : Color.yellow);
				Widgets.Label(new Rect(8f, num2 + 68f, width - 36f, 18f), "Result: " + item.ExecutionMessage);
				GUI.color = Color.white;
			}
			num2 += 96f;
		}
		Widgets.EndScrollView();
	}

	private void DrawManualActionsTab(Rect rect, Map map)
	{
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02da: Expected Obj, but got Unknown
		//IL_0246: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Expected Obj, but got Unknown
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Expected Obj, but got Unknown
		//IL_0426: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Expected Obj, but got Unknown
		//IL_0381: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Expected Obj, but got Unknown
		//IL_052b: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0602: Unknown result type (might be due to invalid IL or missing references)
		//IL_060d: Unknown result type (might be due to invalid IL or missing references)
		//IL_062f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0677: Unknown result type (might be due to invalid IL or missing references)
		//IL_069f: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0726: Unknown result type (might be due to invalid IL or missing references)
		//IL_0766: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_07dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_07f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_080d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0836: Unknown result type (might be due to invalid IL or missing references)
		//IL_088b: Unknown result type (might be due to invalid IL or missing references)
		//IL_08c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_093c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0979: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a67: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ae9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b28: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b5f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b9c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bd9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c16: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c53: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c8a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cc7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d04: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d41: Unknown result type (might be due to invalid IL or missing references)
		float width = rect.width;
		float y = rect.y;
		float num = 6f;
		float num2 = 12f;
		List<Pawn> list = map.mapPawns.AllPawnsSpawned.Where((Pawn p) =>
		{
			RaceProperties raceProps = p.RaceProps;
			return raceProps != null && raceProps.Humanlike;
		}).ToList();
		if (list.Count == 0)
		{
			return;
		}
		if (selectedSpeaker == null || !((Thing)selectedSpeaker).Spawned || selectedSpeaker.Dead)
		{
			selectedSpeaker = GenCollection.FirstOrDefault<Pawn>(list, (Predicate<Pawn>)((Pawn p) => p.IsColonist)) ?? list.FirstOrDefault();
		}
		if (selectedListener == null || !((Thing)selectedListener).Spawned || selectedListener.Dead || selectedListener == selectedSpeaker)
		{
			selectedListener = GenCollection.FirstOrDefault<Pawn>(list, (Predicate<Pawn>)((Pawn p) => p != selectedSpeaker));
		}
		Widgets.DrawMenuSection(new Rect(0f, y, width, 84f));
		float num3 = (width - 20f) / 2f;
		Rect val = new Rect(10f, y + 8f, num3, 26f);
		Pawn val2 = selectedSpeaker;
		if (Widgets.ButtonText(val, "Speaker: " + (((val2 != null) ? ((Entity)val2).LabelShort : null) ?? "none selected"), true, true, true, null))
		{
			List<FloatMenuOption> list2 = new List<FloatMenuOption>();
			foreach (Pawn item in list)
			{
				Pawn localP = item;
				string labelShort = ((Entity)localP).LabelShort;
				object obj;
				if (!localP.IsColonist)
				{
					Faction faction = ((Thing)localP).Faction;
					obj = ((faction != null) ? faction.Name : null) ?? "Neutral";
				}
				else
				{
					obj = "Colonist";
				}
				list2.Add(new FloatMenuOption(labelShort + " (" + (string)obj + ")", (Action)(() =>
				{
					selectedSpeaker = localP;
				}), (MenuOptionPriority)4, (Action<Rect>)null, (Thing)null, 0f, (Func<Rect, bool>)null, (WorldObject)null, true, 0));
			}
			Find.WindowStack.Add((Window)new FloatMenu(list2));
		}
		Rect val3 = new Rect(10f + num3 + 10f, y + 8f, num3, 26f);
		Pawn val4 = selectedListener;
		if (Widgets.ButtonText(val3, "Target (listener): " + (((val4 != null) ? ((Entity)val4).LabelShort : null) ?? "none"), true, true, true, null))
		{
			List<FloatMenuOption> list3 = new List<FloatMenuOption>
			{
				new FloatMenuOption("No target (null)", (Action)(() =>
				{
					selectedListener = null;
				}), (MenuOptionPriority)4, (Action<Rect>)null, (Thing)null, 0f, (Func<Rect, bool>)null, (WorldObject)null, true, 0)
			};
			foreach (Pawn item2 in list)
			{
				if (item2 != selectedSpeaker)
				{
					Pawn localP2 = item2;
					string labelShort2 = ((Entity)localP2).LabelShort;
					object obj2;
					if (!localP2.IsColonist)
					{
						Faction faction2 = ((Thing)localP2).Faction;
						obj2 = ((faction2 != null) ? faction2.Name : null) ?? "Neutral";
					}
					else
					{
						obj2 = "Colonist";
					}
					list3.Add(new FloatMenuOption(labelShort2 + " (" + (string)obj2 + ")", (Action)(() =>
					{
						selectedListener = localP2;
					}), (MenuOptionPriority)4, (Action<Rect>)null, (Thing)null, 0f, (Func<Rect, bool>)null, (WorldObject)null, true, 0));
				}
			}
			Find.WindowStack.Add((Window)new FloatMenu(list3));
		}
		Pawn val5 = selectedSpeaker;
		string arg = ((((val5 != null) ? val5.CurJob : null) != null) ? (((Def)selectedSpeaker.CurJob.def).defName + " (" + selectedSpeaker.CurJob.def.reportString + ")") : "Idle");
		Rect val6 = new Rect(10f, y + 38f, width - 20f, 20f);
		Pawn val7 = selectedSpeaker;
		float? num4;
		if (val7 == null)
		{
			num4 = null;
		}
		else
		{
			Pawn_NeedsTracker needs = val7.needs;
			float? num5;
			if (needs == null)
			{
				num5 = null;
			}
			else
			{
				Need_Mood mood = needs.mood;
				num5 = ((mood != null) ? new float?(((Need)mood).CurLevelPercentage) : ((float?)null));
			}
			num4 = num5 * 100f;
		}
		float? num6 = num4;
		object arg2 = num6.GetValueOrDefault();
		Pawn val8 = selectedSpeaker;
		Widgets.Label(val6, $"Speaker status: job: {arg} | mood: {arg2:F0}% | downed: {val8 != null && val8.Downed}");
		Pawn val9 = selectedListener;
		string text = ((((val9 != null) ? val9.CurJob : null) != null) ? (((Def)selectedListener.CurJob.def).defName ?? "") : "Idle");
		Rect val10 = new Rect(10f, y + 58f, width - 20f, 20f);
		string[] array = new string[6] { "Target status: job: ", text, " | faction: ", null, null, null };
		Pawn val11 = selectedListener;
		object obj3;
		if (val11 == null)
		{
			obj3 = null;
		}
		else
		{
			Faction faction3 = ((Thing)val11).Faction;
			obj3 = ((faction3 != null) ? faction3.Name : null);
		}
		if (obj3 == null)
		{
			obj3 = "none";
		}
		array[3] = (string)obj3;
		array[4] = " | lovers: ";
		array[5] = ((selectedSpeaker != null && selectedListener != null && selectedSpeaker.relations.DirectRelationExists(PawnRelationDefOf.Lover, selectedListener)) ? "yes" : "no");
		Widgets.Label(val10, string.Concat(array));
		y += 84f + num;
		Rect val12 = new Rect(0f, y, width, rect.height - (y - rect.y));
		Rect val13 = new Rect(0f, 0f, width - 20f, 600f);
		Widgets.BeginScrollView(val12, ref scrollPosition, val13, true);
		float num7 = 0f;
		Text.Font = (GameFont)2;
		Widgets.Label(new Rect(0f, num7, width, 26f), "Simulate an AI Reply (runs the full tag pipeline on the speaker)");
		Text.Font = (GameFont)1;
		num7 += 26f + num;
		Widgets.DrawLineHorizontal(0f, num7, width);
		num7 += num;
		testDialogInput = Widgets.TextField(new Rect(0f, num7, width - 170f, 28f), testDialogInput);
		if (Widgets.ButtonText(new Rect(width - 160f, num7, 140f, 28f), "Parse & trigger", true, true, true, null))
		{
			RunDialogSimulation();
		}
		num7 += 28f + num;
		float num8 = (width - 50f) / 4f;
		if (Widgets.ButtonText(new Rect(0f, num7, num8, 24f), "Fill: chop wood", true, true, true, null))
		{
			testDialogInput = "OK, I'll go chop some wood. <action>chop_wood</action>";
		}
		if (Widgets.ButtonText(new Rect(num8 + 10f, num7, num8, 24f), "Fill: eat together", true, true, true, null))
		{
			testDialogInput = "Let's go grab something to eat! <action>social_dining</action>";
		}
		if (Widgets.ButtonText(new Rect((num8 + 10f) * 2f, num7, num8, 24f), "Fill: surrender", true, true, true, null))
		{
			testDialogInput = "I surrender, don't shoot! <action>drop_weapon</action>";
		}
		if (Widgets.ButtonText(new Rect((num8 + 10f) * 3f, num7, num8, 24f), "Fill: recruit", true, true, true, null))
		{
			testDialogInput = "I'm willing to join your settlement. <action>recruit_agree</action>";
		}
		num7 += 24f + num;
		GUI.color = lastResultColor;
		Widgets.Label(new Rect(0f, num7, width, 24f), "Test result: " + lastTestResult);
		GUI.color = Color.white;
		num7 += 24f + num2;
		Text.Font = (GameFont)2;
		Widgets.Label(new Rect(0f, num7, width, 26f), "Social & Interaction Actions (run IMMEDIATELY on the selected speaker)");
		Text.Font = (GameFont)1;
		num7 += 26f + num;
		Widgets.DrawLineHorizontal(0f, num7, width);
		num7 += num;
		float num9 = (width - 60f) / 5f;
		float num10 = 28f;
		if (Widgets.ButtonText(new Rect(0f, num7, num9, num10), "Recruit NPC", true, true, true, null))
		{
			ExecuteDirectAction("recruit_agree");
		}
		if (Widgets.ButtonText(new Rect(num9 + 10f, num7, num9, num10), "Drop weapon", true, true, true, null))
		{
			ExecuteDirectAction("drop_weapon");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 2f, num7, num9, num10), "Become lovers", true, true, true, null))
		{
			ExecuteDirectAction("romance_accept");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 3f, num7, num9, num10), "Break up", true, true, true, null))
		{
			ExecuteDirectAction("romance_breakup");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 4f, num7, num9, num10), "Force rest", true, true, true, null))
		{
			ExecuteDirectAction("force_rest");
		}
		num7 += num10 + num;
		if (Widgets.ButtonText(new Rect(0f, num7, num9, num10), "Combat inspiration", true, true, true, null))
		{
			ExecuteDirectAction("inspire_fight");
		}
		if (Widgets.ButtonText(new Rect(num9 + 10f, num7, num9, num10), "Work inspiration", true, true, true, null))
		{
			ExecuteDirectAction("inspire_work");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 2f, num7, num9, num10), "Give item", true, true, true, null))
		{
			ExecuteDirectAction("give_item");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 3f, num7, num9, num10), "Eat together", true, true, true, null))
		{
			ExecuteDirectAction("social_dining");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 4f, num7, num9, num10), "Relax together", true, true, true, null))
		{
			ExecuteDirectAction("social_relax");
		}
		num7 += num10 + num2;
		Text.Font = (GameFont)2;
		Widgets.Label(new Rect(0f, num7, width, 26f), "Work Actions (run IMMEDIATELY on the selected speaker)");
		Text.Font = (GameFont)1;
		num7 += 26f + num;
		Widgets.DrawLineHorizontal(0f, num7, width);
		num7 += num;
		if (Widgets.ButtonText(new Rect(0f, num7, num9, num10), "Chop wood", true, true, true, null))
		{
			ExecuteDirectAction("chop_wood");
		}
		if (Widgets.ButtonText(new Rect(num9 + 10f, num7, num9, num10), "Mine", true, true, true, null))
		{
			ExecuteDirectAction("mine_rock");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 2f, num7, num9, num10), "Clean", true, true, true, null))
		{
			ExecuteDirectAction("clean_filth");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 3f, num7, num9, num10), "Extinguish fire", true, true, true, null))
		{
			ExecuteDirectAction("extinguish_fire");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 4f, num7, num9, num10), "Haul", true, true, true, null))
		{
			ExecuteDirectAction("haul_items");
		}
		num7 += num10 + num;
		if (Widgets.ButtonText(new Rect(0f, num7, num9, num10), "Repair", true, true, true, null))
		{
			ExecuteDirectAction("repair_building");
		}
		if (Widgets.ButtonText(new Rect(num9 + 10f, num7, num9, num10), "Cook", true, true, true, null))
		{
			ExecuteDirectAction("cook_meal");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 2f, num7, num9, num10), "Harvest", true, true, true, null))
		{
			ExecuteDirectAction("harvest_crops");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 3f, num7, num9, num10), "Tend patient", true, true, true, null))
		{
			ExecuteDirectAction("tend_patient");
		}
		if (Widgets.ButtonText(new Rect((num9 + 10f) * 4f, num7, num9, num10), "Research", true, true, true, null))
		{
			ExecuteDirectAction("do_research");
		}
		num7 += num10 + num2;
		Widgets.EndScrollView();
	}

	private void ExecuteDirectAction(string intent)
	{
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		if (selectedSpeaker == null)
		{
			lastTestResult = "Error: no speaker selected";
			lastResultColor = Color.red;
			return;
		}
		try
		{
			ActionExecutor.Execute(intent, selectedSpeaker, selectedListener);
			string text = ((selectedSpeaker.CurJob != null) ? ((Def)selectedSpeaker.CurJob.def).defName : "no job");
			lastTestResult = "[Dispatched] action: " + intent + " -> " + ((Entity)selectedSpeaker).LabelShort + " (current job: " + text + ")";
			lastResultColor = Color.green;
		}
		catch (Exception ex)
		{
			lastTestResult = "[Dispatch error] action " + intent + ": " + ex.Message;
			lastResultColor = Color.red;
		}
	}

	private void RunDialogSimulation()
	{
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrWhiteSpace(testDialogInput))
		{
			lastTestResult = "Error: the simulation text is empty";
			lastResultColor = Color.red;
			return;
		}
		if (selectedSpeaker == null)
		{
			lastTestResult = "Error: no speaker selected";
			lastResultColor = Color.red;
			return;
		}
		try
		{
			LLMTagParser.ParseResult parseResult = LLMTagParser.Parse(testDialogInput);
			string text = LLMTagParser.CleanResponse(testDialogInput);
			if (!parseResult.Success)
			{
				lastTestResult = "[No tag found] cleaned text: \"" + text + "\"";
				lastResultColor = new Color(1f, 0.8f, 0.2f);
				return;
			}
			bool flag = ManualLLMTrigger.ProcessAIResponse(testDialogInput, selectedSpeaker, selectedListener);
			string text2 = ((selectedSpeaker.CurJob != null) ? ((Def)selectedSpeaker.CurJob.def).defName : "no job");
			lastTestResult = $"[Simulated] tag='{parseResult.TagValue}', triggered={flag}, cleaned=\"{text}\", pawn job={text2}";
			lastResultColor = (flag ? Color.green : Color.yellow);
		}
		catch (Exception ex)
		{
			lastTestResult = "[Simulation failed] " + ex.Message;
			lastResultColor = Color.red;
		}
	}
}
