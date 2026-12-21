using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimTalkExpandActions.UI
{
	public class Window_JobTriggerSettings : Window
	{
		private Vector2 scrollPosition = Vector2.zero;
		private string searchFilter = string.Empty;
		private bool showEnabledOnly;
		private string selectedCategory = "all";

		private List<JobDef> allJobs;
		private List<JobDef> filteredJobs;
		private Dictionary<string, List<JobDef>> categorizedJobs;
		private bool initialized;

		private static readonly Dictionary<string, string> CategoryNames = new Dictionary<string, string>
		{
			{ "all", "All" },
			{ "social", "Social" },
			{ "work", "Work" },
			{ "combat", "Combat" },
			{ "movement", "Movement" },
			{ "basic", "Basic" },
			{ "other", "Other" }
		};

		private static readonly Dictionary<string, string[]> CategoryKeywords = new Dictionary<string, string[]>
		{
			{ "social", new[] { "Social", "Chat", "Talk", "Interact", "Romance", "Lovin", "Party" } },
			{
				"work",
				new[]
				{
					"DoBill", "Research", "Construct", "Repair", "Clean", "Haul", "Mine", "Grow", "Harvest", "Hunt",
					"Butcher", "Cook", "Craft", "Tailor", "Smith", "Art"
				}
			},
			{ "combat", new[] { "Attack", "Fight", "Kill", "Shoot", "Melee", "Flee", "Hunt" } },
			{ "movement", new[] { "Goto", "Follow", "Wait", "Stand", "Wander", "Walk" } },
			{ "basic", new[] { "Ingest", "Eat", "Drink", "Sleep", "LayDown", "Rest", "Meditate", "Pray" } }
		};

		private static readonly Dictionary<string, string> JobTranslations = new Dictionary<string, string>
		{
			{ "Wait", "wait" },
			{ "Wait_MaintainPosture", "wait, holding posture" },
			{ "Wait_Wander", "wait and wander" },
			{ "Wait_Combat", "wait in combat stance" },
			{ "Wait_Downed", "wait while downed" },
			{ "Wait_SafeTemperature", "wait for a safe temperature" },
			{ "Wait_Asleep", "wait while asleep" },
			{ "GotoWander", "go wander" },
			{ "Goto", "go to" },
			{ "Follow", "follow" },
			{ "FollowClose", "follow closely" },
			{ "SocialRelax", "social relaxation" },
			{ "StandAndBeSociallyActive", "stand around socialising" },
			{ "Chitchat", "chitchat" },
			{ "SpectateCeremony", "watch a ceremony" },
			{ "Lovin", "lovin'" },
			{ "TryRomance", "attempt romance" },
			{ "MarryAdjacentPawn", "marry the adjacent pawn" },
			{ "GiveSpeech", "give a speech" },
			{ "UsePath", "use a path" },
			{ "Ingest", "eat or drink" },
			{ "FoodDeliver", "deliver food" },
			{ "FoodFeedPatient", "feed a patient" },
			{ "DropEquipment", "drop equipment" },
			{ "LayDown", "lie down" },
			{ "LayDownResting", "lie down to rest" },
			{ "LayDownAwake", "lie down awake" },
			{ "Meditate", "meditate" },
			{ "Pray", "pray" },
			{ "Reign", "reign (sit on the throne)" },
			{ "DoBill", "do a bill (work at a bench)" },
			{ "Research", "research" },
			{ "Deconstruct", "deconstruct" },
			{ "Uninstall", "uninstall" },
			{ "FinishFrame", "finish a building frame" },
			{ "RemoveFloor", "remove floor" },
			{ "BuildRoof", "build roof" },
			{ "RemoveRoof", "remove roof" },
			{ "Mine", "mine" },
			{ "OperateDeepDrill", "operate deep drill" },
			{ "OperateScanner", "operate scanner" },
			{ "Repair", "repair" },
			{ "Smooth", "smooth floor" },
			{ "Clean", "clean" },
			{ "Haul", "haul" },
			{ "HaulToCell", "haul to a cell" },
			{ "HaulToContainer", "haul to a container" },
			{ "HaulCorpseToPublicPlace", "haul a corpse to a public place" },
			{ "Strip", "strip" },
			{ "Wear", "wear" },
			{ "RemoveApparel", "remove apparel" },
			{ "Equip", "equip" },
			{ "Reload", "reload" },
			{ "Sow", "sow" },
			{ "Harvest", "harvest" },
			{ "CutPlant", "cut plant" },
			{ "HarvestDesignated", "harvest designated plant" },
			{ "ExtinguishSelf", "extinguish self" },
			{ "BeatFire", "beat out fire" },
			{ "TendPatient", "tend a patient" },
			{ "Rescue", "rescue" },
			{ "Capture", "capture" },
			{ "CarryToCryptosleepCasket", "carry to a cryptosleep casket" },
			{ "TakeToBed", "take to bed" },
			{ "BuryCorpse", "bury a corpse" },
			{ "Open", "open" },
			{ "EnterCryptosleepCasket", "enter a cryptosleep casket" },
			{ "UseNeurotrainer", "use a neurotrainer" },
			{ "UseArtifact", "use an artifact" },
			{ "Kidnap", "kidnap" },
			{ "Steal", "steal" },
			{ "Flick", "flick a switch" },
			{ "EnterTransporter", "enter a transport pod" },
			{ "LoadTransporters", "load transport pods" },
			{ "RefuelAtomic", "refuel (atomic)" },
			{ "Refuel", "refuel" },
			{ "RearmTrap", "rearm a trap" },
			{ "Slaughter", "slaughter" },
			{ "Train", "train" },
			{ "Milk", "milk" },
			{ "Shear", "shear" },
			{ "Tame", "tame" },
			{ "ReleaseAnimals", "release animals" },
			{ "RopeToPen", "rope to a pen" },
			{ "Nuzzle", "nuzzle" },
			{ "Mate", "mate" },
			{ "LayEgg", "lay an egg" },
			{ "AttackMelee", "melee attack" },
			{ "AttackStatic", "attack from position" },
			{ "Flee", "flee" },
			{ "FleeAndCower", "flee and cower" },
			{ "Hunt", "hunt" },
			{ "PredatorHunt", "predator hunt" },
			{ "ManTurret", "man a turret" },
			{ "UseCommsConsole", "use the comms console" },
			{ "TradeWithPawn", "trade with a pawn" },
			{ "ViewArt", "view art" },
			{ "PlayBilliards", "play billiards" },
			{ "PlayChess", "play chess" },
			{ "PlayHorseshoes", "play horseshoes" },
			{ "PlayMusicalInstrument", "play a musical instrument" },
			{ "ListenToMusic", "listen to music" },
			{ "WatchTelevision", "watch television" },
			{ "Skygaze", "skygaze" },
			{ "Vomit", "vomit" },
			{ "PrepareSkylantern", "prepare a skylantern" },
			{ "ReleaseSkylantern", "release a skylantern" },
			{ "BuildSnowman", "build a snowman" },
			{ "HoldingPlatformEffigy", "holding-platform effigy" },
			{ "StudyBuilding", "study a building" },
			{ "StudyThing", "study an item" },
			{ "UseWorkbench", "use a workbench" },
			{ "PrisonerAttemptRecruit", "attempt to recruit a prisoner" },
			{ "PrisonerFriendlyChat", "friendly chat with a prisoner" },
			{ "PrisonerExecution", "execute a prisoner" },
			{ "ReleasePrisoner", "release a prisoner" },
			{ "EscortPrisonerToBed", "escort a prisoner to bed" },
			{ "Arrest", "arrest" },
			{ "VisitGrave", "visit a grave" },
			{ "Scarify", "scarification ritual" },
			{ "GetBlinding", "blinding ritual" },
			{ "BestowingCeremony", "bestowing ceremony" },
			{ "Breakdown", "mental breakdown" },
			{ "Tantrum", "tantrum" },
			{ "Binging", "binging" },
			{ "InsultingSpree", "insulting spree" },
			{ "RunWild", "run wild" },
			{ "Wander", "wander" },
			{ "EnterShuttle", "enter shuttle" },
			{ "ExitShuttle", "exit shuttle" },
			{ "BoardShuttle", "board shuttle" },
			{ "Ingest_Animal", "animal eating" },
			{ "Ingest_AnimalHunt", "animal hunting for food" }
		};

		public override Vector2 InitialSize => new Vector2(750f, 650f);

		public Window_JobTriggerSettings()
		{
			doCloseButton = true;
			doCloseX = true;
			absorbInputAroundWindow = true;
			forcePause = true;
			closeOnClickedOutside = false;
		}

		public override void PreOpen()
		{
			base.PreOpen();
			InitializeJobList();
		}

		private void InitializeJobList()
		{
			try
			{
				allJobs = DefDatabase<JobDef>.AllDefsListForReading
					.Where(j => j != null)
					.OrderBy(j => j.defName)
					.ToList();
				CategorizeJobs();
				ApplyFilter();
				initialized = true;
			}
			catch (Exception ex)
			{
				Log.Error("[RimTalk-ExpandActions] Failed to load the JobDef list: " + ex.Message);
				allJobs = new List<JobDef>();
				filteredJobs = new List<JobDef>();
				categorizedJobs = new Dictionary<string, List<JobDef>>();
			}
		}

		private void CategorizeJobs()
		{
			categorizedJobs = new Dictionary<string, List<JobDef>>();
			foreach (string key in CategoryNames.Keys)
			{
				categorizedJobs[key] = new List<JobDef>();
			}
			foreach (JobDef job in allJobs)
			{
				string key = DetermineJobCategory(job);
				categorizedJobs[key].Add(job);
				categorizedJobs["all"].Add(job);
			}
		}

		private string DetermineJobCategory(JobDef job)
		{
			string defName = job.defName;
			foreach (KeyValuePair<string, string[]> entry in CategoryKeywords)
			{
				foreach (string keyword in entry.Value)
				{
					if (defName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
					{
						return entry.Key;
					}
				}
			}
			return "other";
		}

		private void ApplyFilter()
		{
			if (allJobs == null)
			{
				filteredJobs = new List<JobDef>();
				return;
			}

			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			IEnumerable<JobDef> source = selectedCategory == "all"
				? allJobs
				: (categorizedJobs.TryGetValue(selectedCategory, out List<JobDef> catList) ? catList : allJobs);

			if (!string.IsNullOrEmpty(searchFilter))
			{
				string lowerFilter = searchFilter.ToLowerInvariant();
				source = source.Where(j =>
					j.defName.ToLowerInvariant().Contains(lowerFilter) ||
					(j.label != null && j.label.ToLowerInvariant().Contains(lowerFilter)));
			}

			if (showEnabledOnly && settings != null)
			{
				settings.enabledJobTriggers ??= new List<string>();
				source = source.Where(j => settings.enabledJobTriggers.Contains(j.defName));
			}

			filteredJobs = source.ToList();
		}

		public override void DoWindowContents(Rect inRect)
		{
			try
			{
				RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
				if (settings == null)
				{
					Widgets.Label(inRect, "Error: settings are not initialised");
					return;
				}
				settings.enabledJobTriggers ??= new List<string>();

				float y = 0f;
				float width = inRect.width;
				DrawTitle(ref y, width);
				DrawSearchAndFilter(ref y, width, settings);
				DrawCategoryTabs(ref y, width);
				DrawQuickActions(ref y, width, settings);
				DrawStatistics(ref y, width, settings);
				y += 6f;
				Widgets.DrawLineHorizontal(0f, y, width);
				y += 6f;
				DrawJobList(ref y, width, inRect.height, settings);
			}
			catch (Exception ex)
			{
				Log.Error($"[RimTalk-ExpandActions] Job trigger window error: {ex}");
			}
		}

		private void DrawTitle(ref float y, float width)
		{
			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(0f, y, width, 30f), "Job Trigger Settings");
			Text.Font = GameFont.Small;
			y += 32f;
			GUI.color = Color.gray;
			Widgets.Label(new Rect(0f, y, width, 24f), "Tick the jobs that should automatically start a RimTalk conversation when a pawn begins them");
			GUI.color = Color.white;
			y += 30f;
		}

		private void DrawSearchAndFilter(ref float y, float width, RimTalkExpandActionsSettings settings)
		{
			const float labelW = 60f;
			const float enabledW = 135f;
			const float gap = 6f;
			const float clearW = 58f;

			Widgets.Label(new Rect(0f, y, labelW, 24f), "Search:");

			bool hasQuery = !string.IsNullOrEmpty(searchFilter);
			float fieldX = labelW + 5f;
			float rightReserved = enabledW + gap + (hasQuery ? clearW + gap : 0f);
			float fieldW = Mathf.Max(80f, width - fieldX - rightReserved);

			Rect fieldRect = new Rect(fieldX, y, fieldW, 24f);

			GUI.SetNextControlName("RimTalk_JobSearchField");
			string nextFilter = Widgets.TextField(fieldRect, searchFilter ?? string.Empty);

			if (nextFilter != searchFilter)
			{
				searchFilter = nextFilter;
				scrollPosition = Vector2.zero;
				ApplyFilter();
				GUI.FocusControl("RimTalk_JobSearchField");
			}

			if (hasQuery)
			{
				Rect clearRect = new Rect(fieldRect.xMax + gap, y, clearW, 24f);
				if (Widgets.ButtonText(clearRect, "Clear"))
				{
					searchFilter = string.Empty;
					scrollPosition = Vector2.zero;
					ApplyFilter();
					GUI.FocusControl(null);
				}
			}

			Rect toggleRect = new Rect(width - enabledW, y, enabledW, 24f);
			bool prevEnabledOnly = showEnabledOnly;
			Widgets.CheckboxLabeled(toggleRect, "Enabled only", ref showEnabledOnly);
			if (prevEnabledOnly != showEnabledOnly)
			{
				scrollPosition = Vector2.zero;
				ApplyFilter();
			}

			y += 30f;
		}

		private void DrawCategoryTabs(ref float y, float width)
		{
			float tabWidth = (width - (CategoryNames.Count - 1) * 4f) / CategoryNames.Count;
			float x = 0f;
			foreach (KeyValuePair<string, string> entry in CategoryNames)
			{
				Rect tabRect = new Rect(x, y, tabWidth, 28f);
				bool active = selectedCategory == entry.Key;
				if (active)
				{
					Widgets.DrawBoxSolid(tabRect, new Color(0.2f, 0.4f, 0.6f, 0.5f));
				}

				int count = categorizedJobs != null && categorizedJobs.TryGetValue(entry.Key, out List<JobDef> list) ? list.Count : 0;
				string label = $"{entry.Value} ({count})";
				GUI.color = active ? Color.white : Color.gray;
				if (Widgets.ButtonText(tabRect, label))
				{
					selectedCategory = entry.Key;
					ApplyFilter();
				}
				GUI.color = Color.white;
				x += tabWidth + 4f;
			}
			y += 34f;
		}

		private void DrawQuickActions(ref float y, float width, RimTalkExpandActionsSettings settings)
		{
			float btnWidth = (width - 16f) / 5f;
			float x = 0f;

			if (Widgets.ButtonText(new Rect(x, y, btnWidth, 28f), "Select shown"))
			{
				SelectAllFiltered(settings);
			}
			x += btnWidth + 4f;

			if (Widgets.ButtonText(new Rect(x, y, btnWidth, 28f), "Deselect shown"))
			{
				DeselectAllFiltered(settings);
			}
			x += btnWidth + 4f;

			if (Widgets.ButtonText(new Rect(x, y, btnWidth, 28f), "Invert shown"))
			{
				InvertFiltered(settings);
			}
			x += btnWidth + 4f;

			if (Widgets.ButtonText(new Rect(x, y, btnWidth, 28f), "Clear all"))
			{
				settings.enabledJobTriggers.Clear();
			}
			x += btnWidth + 4f;

			if (Widgets.ButtonText(new Rect(x, y, btnWidth, 28f), "Recommended"))
			{
				ApplyRecommendedPreset(settings);
			}
			y += 34f;
		}

		private void SelectAllFiltered(RimTalkExpandActionsSettings settings)
		{
			if (filteredJobs == null) return;
			foreach (JobDef job in filteredJobs)
			{
				if (!settings.enabledJobTriggers.Contains(job.defName))
				{
					settings.enabledJobTriggers.Add(job.defName);
				}
			}
		}

		private void DeselectAllFiltered(RimTalkExpandActionsSettings settings)
		{
			if (filteredJobs == null) return;
			foreach (JobDef job in filteredJobs)
			{
				settings.enabledJobTriggers.Remove(job.defName);
			}
		}

		private void InvertFiltered(RimTalkExpandActionsSettings settings)
		{
			if (filteredJobs == null) return;
			foreach (JobDef job in filteredJobs)
			{
				if (settings.enabledJobTriggers.Contains(job.defName))
				{
					settings.enabledJobTriggers.Remove(job.defName);
				}
				else
				{
					settings.enabledJobTriggers.Add(job.defName);
				}
			}
		}

		private void DrawStatistics(ref float y, float width, RimTalkExpandActionsSettings settings)
		{
			int enabledCount = settings.enabledJobTriggers?.Count ?? 0;
			int shownCount = filteredJobs?.Count ?? 0;
			int totalCount = allJobs?.Count ?? 0;

			Rect barRect = new Rect(0f, y, width, 24f);
			Widgets.DrawBoxSolid(new Rect(0f, y + 8f, width, 8f), new Color(0.2f, 0.2f, 0.2f, 0.5f));
			if (totalCount > 0)
			{
				float ratio = (float)enabledCount / totalCount;
				Widgets.DrawBoxSolid(new Rect(0f, y + 8f, width * ratio, 8f), new Color(0.3f, 0.6f, 0.3f, 0.7f));
			}

			string text = $"Enabled: {enabledCount} / {totalCount} | Showing: {shownCount}";
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(barRect, text);
			Text.Anchor = TextAnchor.UpperLeft;
			y += 30f;
		}

		private void DrawJobList(ref float y, float width, float totalHeight, RimTalkExpandActionsSettings settings)
		{
			float listHeight = Mathf.Max(80f, totalHeight - y - 10f);
			Rect outRect = new Rect(0f, y, width, listHeight);

			if (!initialized)
			{
				Text.Anchor = TextAnchor.MiddleCenter;
				Widgets.Label(outRect, "Loading job list...");
				Text.Anchor = TextAnchor.UpperLeft;
				return;
			}

			if (filteredJobs == null || filteredJobs.Count == 0)
			{
				Text.Anchor = TextAnchor.MiddleCenter;
				GUI.color = Color.gray;
				Widgets.Label(outRect, showEnabledOnly ? "No jobs enabled" : "No matching jobs found");
				GUI.color = Color.white;
				Text.Anchor = TextAnchor.UpperLeft;
				return;
			}

			float contentHeight = filteredJobs.Count * 26f;
			Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, contentHeight);
			Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect, true);

			float rowY = 0f;
			for (int i = 0; i < filteredJobs.Count; i++)
			{
				JobDef job = filteredJobs[i];
				if (job != null)
				{
					DrawJobRow(job, i, viewRect.width, ref rowY, settings);
				}
			}

			Widgets.EndScrollView();
		}

		private void DrawJobRow(JobDef job, int index, float width, ref float y, RimTalkExpandActionsSettings settings)
		{
			Rect rowRect = new Rect(0f, y, width, 24f);
			if (index % 2 == 1)
			{
				Widgets.DrawBoxSolid(rowRect, new Color(0.1f, 0.1f, 0.1f, 0.3f));
			}
			if (Mouse.IsOver(rowRect))
			{
				Widgets.DrawBoxSolid(rowRect, new Color(0.3f, 0.3f, 0.5f, 0.2f));
				TooltipHandler.TipRegion(rowRect, new TipSignal(BuildJobTooltip(job)));
			}

			bool isEnabled = settings.enabledJobTriggers.Contains(job.defName);
			bool prevEnabled = isEnabled;

			Rect checkRect = new Rect(4f, y + 1f, 24f, 24f);
			Widgets.Checkbox(checkRect.position, ref isEnabled, 24f);

			float labelX = checkRect.xMax + 8f;
			Rect labelRect = new Rect(labelX, y, width - labelX - 80f, 24f);
			string label = job.defName;
			if (!string.IsNullOrEmpty(job.label))
			{
				label += $" <color=#888888>({job.label})</color>";
			}

			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(labelRect, label);
			Text.Anchor = TextAnchor.UpperLeft;

			string category = DetermineJobCategory(job);
			if (category != "other" && CategoryNames.TryGetValue(category, out string catName))
			{
				Rect catRect = new Rect(width - 70f, y + 2f, 65f, 22f);
				GUI.color = GetCategoryColor(category);
				Text.Font = GameFont.Tiny;
				Text.Anchor = TextAnchor.MiddleRight;
				Widgets.Label(catRect, catName);
				Text.Font = GameFont.Small;
				Text.Anchor = TextAnchor.UpperLeft;
				GUI.color = Color.white;
			}

			if (isEnabled != prevEnabled)
			{
				if (isEnabled)
				{
					settings.enabledJobTriggers.Add(job.defName);
				}
				else
				{
					settings.enabledJobTriggers.Remove(job.defName);
				}
			}

			y += 26f;
		}

		private string BuildJobTooltip(JobDef job)
		{
			string text = "<b>" + job.defName + "</b>";
			string meaning = GetJobMeaning(job.defName);
			if (!string.IsNullOrEmpty(meaning))
			{
				text += "\n<color=#FFDD00>Meaning: " + meaning + "</color>";
			}
			if (!string.IsNullOrEmpty(job.label))
			{
				text += "\nIn-game label: " + job.label;
			}
			if (!string.IsNullOrEmpty(job.description))
			{
				text += "\n\n" + job.description;
			}
			string category = DetermineJobCategory(job);
			if (CategoryNames.TryGetValue(category, out string catName))
			{
				text += "\n\nCategory: " + catName;
			}
			return text;
		}

		private string GetJobMeaning(string defName)
		{
			if (JobTranslations.TryGetValue(defName, out string value))
			{
				return value;
			}
			foreach (KeyValuePair<string, string> kv in JobTranslations)
			{
				if (defName.Contains(kv.Key) || kv.Key.Contains(defName))
				{
					return kv.Value + " (guess)";
				}
			}
			return TranslateByKeywords(defName);
		}

		private string TranslateByKeywords(string defName)
		{
			List<string> matches = new List<string>();
			foreach (KeyValuePair<string, string[]> kv in CategoryKeywords)
			{
				foreach (string keyword in kv.Value)
				{
					if (defName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
					{
						matches.Add(keyword.ToLowerInvariant());
					}
				}
			}
			return matches.Count > 0 ? string.Join("/", matches.Distinct()) + " (guess)" : null;
		}

		private Color GetCategoryColor(string category)
		{
			return category switch
			{
				"social" => new Color(0.5f, 0.8f, 0.5f),
				"work" => new Color(0.8f, 0.7f, 0.4f),
				"combat" => new Color(0.9f, 0.4f, 0.4f),
				"movement" => new Color(0.4f, 0.7f, 0.9f),
				"basic" => new Color(0.7f, 0.7f, 0.9f),
				_ => Color.gray
			};
		}

		private void ApplyRecommendedPreset(RimTalkExpandActionsSettings settings)
		{
			string[] recommended =
			{
				"SocialRelax", "StandAndBeSociallyActive", "Ingest", "LayDown", "Wait_MaintainPosture",
				"Meditate", "Research", "DoBill", "Wait_Wander", "Lovin"
			};
			settings.enabledJobTriggers.Clear();
			foreach (string jobName in recommended)
			{
				if (allJobs != null && allJobs.Any(j => j.defName == jobName))
				{
					settings.enabledJobTriggers.Add(jobName);
				}
			}
			Messages.Message($"Recommended preset applied: {settings.enabledJobTriggers.Count} jobs enabled", MessageTypeDefOf.PositiveEvent, false);
		}

		public override void PreClose()
		{
			base.PreClose();
			RimTalkExpandActionsMod.Settings?.Write();
		}
	}
}