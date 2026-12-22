using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using RimTalkExpandActions.Memory.Utils;
using Verse;

namespace RimTalkExpandActions.Memory.AI;

public static class SmartPreInjector
{
	private const string ModId = "sanguo.rimtalk.expandactions";

	public const string EntryName = "ExpandActions";

	private static bool _initialized;

	private static bool _promptApiAvailable;

	private static bool _expandMemoryAvailable;

	private static bool _protocolRegistered;

	private static Type _promptManagerType;

	private static Type _promptPresetType;

	private static Type _promptEntryType;

	private static MethodInfo _addPromptEntryMethod;

	private static PropertyInfo _entryNameProp;

	private static MethodInfo _addRuleMethod;

	public static void Initialize()
	{
		if (_initialized)
		{
			return;
		}
		try
		{
			Type type = AccessTools.TypeByName("RimTalk.API.RimTalkPromptAPI");
			_promptEntryType = AccessTools.TypeByName("RimTalk.Prompt.PromptEntry");
			_promptManagerType = AccessTools.TypeByName("RimTalk.Prompt.PromptManager");
			_promptPresetType = AccessTools.TypeByName("RimTalk.Prompt.PromptPreset");
			if (type != null && _promptEntryType != null)
			{
				_addPromptEntryMethod = AccessTools.Method(type, "AddPromptEntry", (Type[])null, (Type[])null);
				_entryNameProp = AccessTools.Property(_promptEntryType, "Name");
				if (_addPromptEntryMethod != null)
				{
					_promptApiAvailable = true;
					Log.Message("[SmartPreInjector] ✓ Connected to RimTalk's native PromptAPI (AddPromptEntry)");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning("[SmartPreInjector] Error while detecting RimTalk's PromptAPI: " + ex.Message);
		}
		try
		{
			_addRuleMethod = AccessTools.Method(AccessTools.TypeByName("RimTalkExpandMemory.API.PersonaKnowledgeAPI"), "AddBehaviorRule", (Type[])null, (Type[])null);
			if (_addRuleMethod != null)
			{
				_expandMemoryAvailable = true;
				Log.Message("[SmartPreInjector] ✓ Connected to RimTalk-ExpandMemory PersonaKnowledgeAPI");
			}
		}
		catch (Exception ex2)
		{
			Log.Warning("[SmartPreInjector] Error while detecting ExpandMemory: " + ex2.Message);
		}
		_initialized = true;
	}

	public static void EnsureRegistered()
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (!_protocolRegistered)
		{
			RefreshInjection();
		}
	}

	public static (bool isRegistered, string channel, string content) GetInjectionStatus()
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (_promptApiAvailable)
		{
			string existingEntryContent = GetExistingEntryContent();
			if (!string.IsNullOrEmpty(existingEntryContent))
			{
				return (isRegistered: true, channel: "RimTalk PromptAPI (entry in the active preset)", content: existingEntryContent);
			}
		}
		if (_expandMemoryAvailable)
		{
			return (isRegistered: true, channel: "ExpandMemory PersonaKnowledgeAPI", content: "Rules are handed out dynamically through ExpandMemory");
		}
		return (isRegistered: false, channel: "not connected / not injected", content: "nothing injected");
	}

	public static string GetExistingEntryContent()
	{
		try
		{
			if (_promptManagerType == null || _promptEntryType == null)
			{
				return null;
			}
			object obj = AccessTools.Property(_promptManagerType, "Instance")?.GetValue(null, null);
			if (obj == null)
			{
				return null;
			}
			object obj2 = AccessTools.Method(_promptManagerType, "GetActivePreset", (Type[])null, (Type[])null)?.Invoke(obj, null);
			if (obj2 == null)
			{
				return null;
			}
			if (!(AccessTools.Field(_promptPresetType, "Entries")?.GetValue(obj2) is IEnumerable enumerable))
			{
				return null;
			}
			PropertyInfo propertyInfo = AccessTools.Property(_promptEntryType, "Name");
			FieldInfo fieldInfo = AccessTools.Field(_promptEntryType, "Content");
			if (propertyInfo == null || fieldInfo == null)
			{
				return null;
			}
			foreach (object item in enumerable)
			{
				if (item != null && IsProtocolEntryName((string)propertyInfo.GetValue(item, null), "ExpandActions"))
				{
					return fieldInfo.GetValue(item) as string;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static void RefreshInjection()
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (!_promptApiAvailable && !_expandMemoryAvailable)
		{
			return;
		}
		string text = BuildProtocolText();
		if (_promptApiAvailable)
		{
			if (TrySetEntryContent(text ?? string.Empty))
			{
				_protocolRegistered = true;
				return;
			}
			if (!string.IsNullOrEmpty(text))
			{
				try
				{
					object obj = CreatePromptEntry(text);
					if (obj != null && (bool)_addPromptEntryMethod.Invoke(null, new object[1] { obj }))
					{
						_protocolRegistered = true;
						Log.Message("[RimTalk-ExpandActions] Action protocol registered in the RimTalk prompt preset");
						return;
					}
				}
				catch (Exception ex)
				{
					Log.Warning("[SmartPreInjector] PromptAPI registration failed: " + ex.Message);
				}
			}
		}
		if (!_expandMemoryAvailable || string.IsNullOrEmpty(text))
		{
			return;
		}
		Dictionary<string, RuleDefinition> allRules = BehaviorRuleContents.GetAllRules();
		RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
		foreach (KeyValuePair<string, RuleDefinition> item in allRules)
		{
			RuleDefinition value = item.Value;
			if (settings == null || settings.IsActionEnabled(value.IntentTag))
			{
				InjectRule(value.Id, value.Content, value.Importance);
			}
		}
	}

	public static string BuildProtocolText()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("[Action Protocol] Characters can carry out real in-game actions. When a character agrees to do, or clearly decides to do, one of the actions listed below RIGHT NOW (for example after being asked or ordered to by the player or by another character), put the matching tag at the very end of that character's \"text\" value, inside the JSON string. Tag format: <action>ACTION_NAME</action> (it goes in \"text\"; the optional \"act\" key is something else and never takes these names)\nExample line: {\"name\":\"Ann\",\"text\":\"Fine, I'm going to bed. <action>force_rest</action>\"}\nAvailable actions: ");
		stringBuilder.Append("recruit_agree = a non-colonist agrees to join the colony; drop_weapon = drops the weapon they are holding; social_dining = goes to share a meal with a nearby colonist; social_relax = takes a break to relax with a nearby colonist; force_rest = goes to bed to rest; inspire_fight = becomes fired up for combat (ONLY for boosting morale before a fight, NEVER when directly ordered to attack, shoot, hit, or kill a specific pawn/enemy); inspire_work = becomes fired up for work; give_item = hands over an item they are carrying; work tasks the character goes off to do: chop_wood, mine_rock, clean_filth, extinguish_fire, haul_items, repair_building, cook_meal, harvest_crops, tend_patient, do_research; craft_item = requests a bill for a specific item at a compatible workbench");
		stringBuilder.Append(".\nRules: at most one tag per line, placed only on the line of the character who performs the action; for something two characters do together (social_dining, social_relax) tag just one of them. The tag makes the action really happen and is hidden from the displayed dialogue, so add it only when the character genuinely commits to doing it now - never when they refuse, hesitate, joke, or merely talk about it. For group orders or announcements addressed to everyone (e.g. \"Everyone, haul...\"), EVERY character who agrees to help MUST include their own matching <action>...</action> tag on their own line—do not delay with \"later\" or \"when I can\". When acknowledging a hauling or work command, ALWAYS mirror the exact item mentioned in the player's latest message (e.g., chunks, stone, wood, steel) and never reuse items from previous commands.\nGroup order example:\n{\"name\":\"Ann\",\"text\":\"On it, hauling now. <action>haul_items</action>\"}\n{\"name\":\"Bob\",\"text\":\"Got it, I'll haul too. <action>haul_items</action>\"}\nOrdinary conversation carries no tag; untagged lines are the norm. social_dining and social_relax need both sides to clearly agree first. NEVER use <action>inspire_fight</action> for direct attack orders. Use only the action names listed above and never invent new ones. A task that is not in this list cannot be started with an <action> tag. When a [Player Orders] section is present, such tasks are carried out with its <order> tags instead; when there is none, a character must not pretend to be doing a task that has no action here.Group order example:\n{\"name\":\"Ann\",\"text\":\"On it, hauling wood now. <action>haul_items:wood</action>\"}\n{\"name\":\"Bob\",\"text\":\"Got it, I'll haul wood too. <action>haul_items:wood</action>\"}\nIf you already see an [Active Order] in progress, do NOT repeat its <action> tag—just acknowledge naturally that you're already doing it or just finished it. Ordinary conversation carries no tag; untagged lines are the norm.");
		stringBuilder.Append("\nQuantity rules: include the requested number in the action tag: chop_wood:3, haul_items:wood:3, craft_item:assault_rifle:4. A number means queued tree/target jobs for chop/haul and a target count on the crafting bill for craft. For craft_item, use one specific item name (def name or exact in-game label with spaces replaced by underscores), not a broad category such as 'weapons'. The mod's configured maximum applies to every requested quantity. If no number was requested, omit it.");
		return stringBuilder.ToString();
	}

	private static object CreatePromptEntry(string content)
	{
		if (_promptEntryType == null)
		{
			return null;
		}
		object obj = Activator.CreateInstance(_promptEntryType);
		_entryNameProp?.SetValue(obj, "ExpandActions", null);
		AccessTools.Field(_promptEntryType, "Content")?.SetValue(obj, content);
		AccessTools.Property(_promptEntryType, "SourceModId")?.SetValue(obj, "sanguo.rimtalk.expandactions", null);
		return obj;
	}

	private static bool TrySetEntryContent(string content)
	{
		try
		{
			if (_promptManagerType == null || _promptEntryType == null)
			{
				return false;
			}
			object obj = AccessTools.Property(_promptManagerType, "Instance")?.GetValue(null, null);
			if (obj == null)
			{
				return false;
			}
			object obj2 = AccessTools.Method(_promptManagerType, "GetActivePreset", (Type[])null, (Type[])null)?.Invoke(obj, null);
			if (obj2 == null)
			{
				return false;
			}
			if (!(AccessTools.Field(_promptPresetType, "Entries")?.GetValue(obj2) is IEnumerable enumerable))
			{
				return false;
			}
			PropertyInfo propertyInfo = AccessTools.Property(_promptEntryType, "Name");
			FieldInfo fieldInfo = AccessTools.Field(_promptEntryType, "Content");
			if (propertyInfo == null || fieldInfo == null)
			{
				return false;
			}
			foreach (object item in enumerable)
			{
				if (item != null && IsProtocolEntryName((string)propertyInfo.GetValue(item, null), "ExpandActions"))
				{
					fieldInfo.SetValue(item, content ?? string.Empty);
					propertyInfo.SetValue(item, "ExpandActions", null);
					return true;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warning("[SmartPreInjector] Failed to sync the protocol entry: " + ex.Message);
		}
		return false;
	}

	private static void InjectRule(string ruleId, string content, float importance)
	{
		if (_expandMemoryAvailable && _addRuleMethod != null)
		{
			try
			{
				_addRuleMethod.Invoke(null, new object[3] { ruleId, content, importance });
			}
			catch (Exception ex)
			{
				Log.Warning("[SmartPreInjector] ExpandMemory rule injection failed: " + ex.Message);
			}
		}
	}

	private static bool IsProtocolEntryName(string name, string prefix)
	{
		if (name != null && prefix != null)
		{
			return name.StartsWith(prefix, StringComparison.Ordinal);
		}
		return false;
	}
}
