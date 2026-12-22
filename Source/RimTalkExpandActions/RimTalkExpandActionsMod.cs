using System;
using HarmonyLib;
using RimTalkExpandActions.Memory.AI;
using RimTalkExpandActions.Patches;
using RimTalkExpandActions.UI;
using UnityEngine;
using Verse;

namespace RimTalkExpandActions;

public class RimTalkExpandActionsMod : Mod
{
	private Vector2 scrollPosition = Vector2.zero;

	public static RimTalkExpandActionsSettings Settings { get; private set; }

	public RimTalkExpandActionsMod(ModContentPack content)
		: base(content)
	{
		Settings = GetSettings<RimTalkExpandActionsSettings>();
		Harmony harmony = new Harmony("sanguo.rimtalk.expandactions");
		// Explicitly pass the assembly to avoid automatic caller detection issues
		harmony.PatchAll(typeof(RimTalkExpandActionsMod).Assembly);
		try
		{
			// RimTalkBridge.ApplyLogCleaningPatches(harmony);
		}
		catch
		{
		}
	}

	public override string SettingsCategory()
	{
		return "RimTalk-ExpandActions";
	}

	public override void DoSettingsWindowContents(Rect inRect)
	{
		try
		{
			float rowHeight = 26f;
			float smallGap = 8f;
			float sectionGap = 18f;
			float contentWidth = inRect.width - 20f;
			float contentHeight = 790f;
			Rect viewRect = new Rect(0f, 0f, contentWidth, contentHeight);
			Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect, true);

			float y = 0f;
			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(0f, y, contentWidth, 30f), "General & Feedback");
			Text.Font = GameFont.Small;
			y += 30f + smallGap;
			Widgets.DrawLineHorizontal(0f, y, contentWidth);
			y += smallGap;

			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Show floating text and notification messages when an action is carried out", ref Settings.showActionMessages, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Enable detailed debug logging", ref Settings.enableDetailedLogging, false, null, null, false, false);
			y += rowHeight + sectionGap;

			Widgets.Label(new Rect(0f, y, contentWidth, rowHeight),
				$"Max action quantity (haul/chop targets, craft bill count): {Settings.maxQueuedTargetsPerAction}");
			y += rowHeight;
			Settings.maxQueuedTargetsPerAction = Mathf.RoundToInt(
				Widgets.HorizontalSlider(new Rect(0f, y, contentWidth, rowHeight),
					Settings.maxQueuedTargetsPerAction, 1f, 20f));
			y += rowHeight + smallGap;

			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(0f, y, contentWidth, 30f), "Action Switches (which actions the AI is allowed to trigger)");
			Text.Font = GameFont.Small;
			y += 30f + smallGap;
			Widgets.DrawLineHorizontal(0f, y, contentWidth);
			y += smallGap;

			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow recruiting", ref Settings.enableRecruit, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow dropping weapon / surrendering", ref Settings.enableDropWeapon, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow romance / break-up (in this build: only from the debug panel, with a target chosen)", ref Settings.enableRomance, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow combat / work inspirations", ref Settings.enableInspiration, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow forced rest", ref Settings.enableRest, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow giving items", ref Settings.enableGift, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow social dining (eating together)", ref Settings.enableSocialDining, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow social relaxation", ref Settings.enableSocialRelax, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Allow everyday work (chop wood / mine / clean / firefight / haul / repair / cook / harvest / tend / research)", ref Settings.enableWork, false, null, null, false, false);
			y += rowHeight;
			Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, rowHeight), "Talking-head animation (a pawn's head bobs slightly while they speak)", ref Settings.enableTalkingHeadAnimation, false, null, null, false, false);
			y += rowHeight + smallGap;

			if (Widgets.ButtonText(new Rect(0f, y, 200f, 26f), "Sync protocol to RimTalk", true, true, true, null))
			{
				try
				{
					SmartPreInjector.RefreshInjection();
				}
				catch (Exception ex)
				{
					Log.Error("[RimTalk-ExpandActions] Failed to sync the action protocol: " + ex.Message);
				}
			}

			if (Find.WindowStack != null && Widgets.ButtonText(new Rect(210f, y, 220f, 26f), "⚡ Open action debug panel", true, true, true, null))
			{
				Find.WindowStack.Add(new Window_ActionDebug());
			}

			y += 26f + sectionGap;
			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(0f, y, contentWidth, 30f), "Job Triggers (jobs that start a conversation)");
			Text.Font = GameFont.Small;
			y += 30f + smallGap;
			Widgets.DrawLineHorizontal(0f, y, contentWidth);
			y += smallGap;

			int watchedCount = Settings.enabledJobTriggers?.Count ?? 0;
			Widgets.Label(new Rect(0f, y, contentWidth, rowHeight), $"Watched jobs: {watchedCount}  (when a pawn starts one of these jobs, the AI generates a line about it)");
			y += rowHeight + smallGap;

			if (Find.WindowStack != null)
			{
				if (Widgets.ButtonText(new Rect(0f, y, 240f, 32f), "Select job triggers...", true, true, true, null))
				{
					try
					{
						Find.WindowStack.Add(new Window_JobTriggerSettings());
					}
					catch (Exception ex2)
					{
						Log.Error("[RimTalk-ExpandActions] Could not open the job trigger window: " + ex2.Message);
					}
				}
			}
			else
			{
				Widgets.Label(new Rect(0f, y, contentWidth, rowHeight), "(Tip: load a save first, then open the job trigger window)");
			}

			y += 32f + smallGap;
			if (Settings.enabledJobTriggers != null && Settings.enabledJobTriggers.Count > 0)
			{
				if (Widgets.ButtonText(new Rect(0f, y, 160f, 26f), "Clear job triggers", true, true, true, null))
				{
					Settings.enabledJobTriggers.Clear();
				}

				y += 26f + smallGap;
			}

			y += sectionGap;
			Widgets.DrawLineHorizontal(0f, y, contentWidth);
			y += smallGap + 4f;
			if (Widgets.ButtonText(new Rect(0f, y, 160f, 30f), "Reset to defaults", true, true, true, null))
			{
				Settings.ResetToDefault();
			}

			Widgets.EndScrollView();
		}
		catch (Exception arg)
		{
			Log.Error($"[RimTalk-ExpandActions] Error while drawing the settings page: {arg}");
		}
	}
}