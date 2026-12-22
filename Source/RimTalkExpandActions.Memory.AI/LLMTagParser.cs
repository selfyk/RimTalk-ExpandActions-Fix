using System;
using System.Text.RegularExpressions;

namespace RimTalkExpandActions.Memory.AI;

public static class LLMTagParser
{
	public class ParseResult : RimTalkExpandActions.Memory.AI.ParseResult
	{
	}

	private static readonly Regex ModernActionRegex = new Regex("<action\\s+([^>]+?)\\s*(?:/>|>(.*?)</action>)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline);

	private static readonly Regex AttributeRegex = new Regex("([a-zA-Z0-9_\\-]+)\\s*=\\s*[\"']([^\"']*)[\"']", RegexOptions.Compiled);

	private static readonly Regex LegacyIntentRegex = new Regex("<intent>([\\s\\S]*?)</intent>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex LegacySimpleActionRegex = new Regex("<(?:action|act)>\\s*([a-zA-Z0-9_\\-: ]+)\\s*</(?:action|act)>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex LegacyActAttrRegex = new Regex("<act\\s+([^>]+?)\\s*(?:/>|>(.*?)</act>)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline);

	private static readonly Regex StrayTagRegex = new Regex("</?\\s*(?:action|act|intent)\\b[^>]*>?", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex ComplexJsonActionRegex = new Regex("\\{[^{}]*?\"(?:action|intent)\"\\s*:\\s*\"([a-zA-Z0-9_\\-]+)\"[^{}]*?\\}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex JsonActionRegex = new Regex("\"(?:action|intent)\"\\s*:\\s*\"([a-zA-Z0-9_\\-]+)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	public static bool IsValidTagValue(TagType tagType, string tagValue)
	{
		if (string.IsNullOrEmpty(tagValue))
		{
			return false;
		}
		if (tagValue == "none")
		{
			return true;
		}
		return !string.IsNullOrEmpty(NormalizeActionCall(new StructuredActionCall
		{
			ActionName = tagValue
		}).ActionName);
	}

	public static ParseResult Parse(string responseText)
	{
		StructuredActionCall structuredActionCall = ParseActionCall(responseText);
		if (structuredActionCall != null && structuredActionCall.IsValid)
		{
			return new ParseResult
			{
				Success = true,
				TagType = TagType.Action,
				TagValue = structuredActionCall.ActionName,
				OriginalTag = structuredActionCall.RawMatch,
				CleanedResponse = CleanResponse(responseText),
				Attributes = structuredActionCall.Arguments
			};
		}
		return new ParseResult
		{
			Success = false,
			CleanedResponse = responseText
		};
	}

	public static StructuredActionCall ParseActionCall(string responseText)
	{
		if (string.IsNullOrWhiteSpace(responseText))
		{
			return null;
		}
		Match match = ModernActionRegex.Match(responseText);
		if (match.Success)
		{
			StructuredActionCall structuredActionCall = new StructuredActionCall
			{
				RawMatch = match.Value
			};
			string value = match.Groups[1].Value;
			foreach (Match item in AttributeRegex.Matches(value))
			{
				string value2 = item.Groups[1].Value;
				string value3 = item.Groups[2].Value;
				if (value2.Equals("name", StringComparison.OrdinalIgnoreCase) || value2.Equals("type", StringComparison.OrdinalIgnoreCase) || value2.Equals("id", StringComparison.OrdinalIgnoreCase))
				{
					structuredActionCall.ActionName = value3.Trim().ToLowerInvariant();
				}
				else
				{
					structuredActionCall.Arguments[value2] = value3;
				}
			}
			if (string.IsNullOrEmpty(structuredActionCall.ActionName) && match.Groups.Count > 2)
			{
				string text = match.Groups[2].Value.Trim().ToLowerInvariant();
				if (!string.IsNullOrEmpty(text) && !text.Contains("<"))
				{
					structuredActionCall.ActionName = text;
				}
			}
			if (!string.IsNullOrEmpty(structuredActionCall.ActionName))
			{
				return NormalizeActionCall(structuredActionCall);
			}
		}
		Match match3 = LegacyIntentRegex.Match(responseText);
		if (match3.Success)
		{
			string actionName = match3.Groups[1].Value.Trim().ToLowerInvariant();
			return NormalizeActionCall(new StructuredActionCall
			{
				ActionName = actionName,
				RawMatch = match3.Value
			});
		}
		Match match4 = LegacyActAttrRegex.Match(responseText);
		if (match4.Success)
		{
			StructuredActionCall structuredActionCall2 = new StructuredActionCall
			{
				RawMatch = match4.Value
			};
			foreach (Match item2 in AttributeRegex.Matches(match4.Groups[1].Value))
			{
				string value4 = item2.Groups[1].Value;
				string value5 = item2.Groups[2].Value;
				if (value4.Equals("name", StringComparison.OrdinalIgnoreCase) || value4.Equals("type", StringComparison.OrdinalIgnoreCase) || value4.Equals("id", StringComparison.OrdinalIgnoreCase))
				{
					structuredActionCall2.ActionName = value5.Trim().ToLowerInvariant();
				}
				else
				{
					structuredActionCall2.Arguments[value4] = value5;
				}
			}
			if (string.IsNullOrEmpty(structuredActionCall2.ActionName) && match4.Groups.Count > 2)
			{
				string text2 = match4.Groups[2].Value.Trim().ToLowerInvariant();
				if (!string.IsNullOrEmpty(text2) && !text2.Contains("<"))
				{
					structuredActionCall2.ActionName = text2;
				}
			}
			if (!string.IsNullOrEmpty(structuredActionCall2.ActionName))
			{
				return NormalizeActionCall(structuredActionCall2);
			}
		}
		Match match6 = LegacySimpleActionRegex.Match(responseText);
		if (match6.Success)
		{
			string actionName2 = match6.Groups[1].Value.Trim().ToLowerInvariant();

			// Extract tree count from dialogue when the action tag has no count.
			if (actionName2 == "chop_wood")
			{
				Match countMatch = Regex.Match(
					responseText,
					@"\b(?:chop|cut|fell)\s+(?<count>10|[2-9]|two|three|four|five|six|seven|eight|nine|ten)\s+(?:trees?|woods?|logs?)\b"                    RegexOptions.IgnoreCase
				);

				if (countMatch.Success)
				{
					string countText = countMatch.Groups["count"].Value.ToLowerInvariant();
					int treeCount;

					if (!int.TryParse(countText, out treeCount))
					{
						string[] words = { "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
						treeCount = Array.IndexOf(words, countText) + 2;
					}

					if (treeCount >= 2 && treeCount <= 10)
					{
						actionName2 = "chop_wood:" + treeCount;
					}
				}
			}

			return NormalizeActionCall(new StructuredActionCall
			{
				ActionName = actionName2,
				RawMatch = match6.Value
			});
		}
		Match match7 = JsonActionRegex.Match(responseText);
		if (match7.Success)
		{
			string actionName3 = match7.Groups[1].Value.Trim().ToLowerInvariant();
			return NormalizeActionCall(new StructuredActionCall
			{
				ActionName = actionName3,
				RawMatch = match7.Value
			});
		}
		return null;
	}

	public static string ParseTag(string responseText)
	{
		return ParseActionCall(responseText)?.ActionName;
	}

	public static bool ContainsTag(string text)
	{
		return ParseActionCall(text) != null;
	}

	public static string RemoveTags(string text)
	{
		return CleanResponse(text);
	}

	public static string CleanResponse(string responseText)
	{
		if (string.IsNullOrWhiteSpace(responseText))
		{
			return responseText;
		}
		string input = ModernActionRegex.Replace(responseText, "");
		input = LegacyActAttrRegex.Replace(input, "");
		input = LegacyIntentRegex.Replace(input, "");
		input = LegacySimpleActionRegex.Replace(input, "");
		input = ComplexJsonActionRegex.Replace(input, "");
		input = JsonActionRegex.Replace(input, "");
		input = StrayTagRegex.Replace(input, "");
		input = Regex.Replace(input, "^\\s*\\}|\\}\\s*$", "");
		return input.Trim();
	}

	private static StructuredActionCall NormalizeActionCall(StructuredActionCall call)
	{
		if (call == null || string.IsNullOrEmpty(call.ActionName))
		{
			return call;
		}

		string rawName = call.ActionName.ToLowerInvariant().Trim();
		string argSuffix = string.Empty;
		int colonIndex = rawName.IndexOf(':');
		if (colonIndex > 0)
		{
			argSuffix = ":" + rawName.Substring(colonIndex + 1).Trim();
			rawName = rawName.Substring(0, colonIndex).Trim();
		}

		string normalized = rawName;
		switch (rawName)
		{
			case "recruit":
			case "recruit_agree":
			case "join":
			case "join_colony":
				normalized = "recruit_agree";
				break;
			case "romance":
			case "accept_romance":
			case "romance_accept":
				normalized = "romance_accept";
				break;
			case "breakup":
			case "romance_breakup":
				normalized = "romance_breakup";
				break;
			case "drop_weapon":
			case "surrender":
			case "dropweapon":
				normalized = "drop_weapon";
				break;
			case "social_dining":
			case "dine":
			case "social_dine":
			case "eat_together":
				normalized = "social_dining";
				break;
			case "hangout":
			case "social_relax":
			case "relax":
				normalized = "social_relax";
				break;
			case "rest":
			case "force_rest":
			case "sleep":
				normalized = "force_rest";
				break;
			case "inspire_fight":
			case "inspiration_fight":
				normalized = "inspire_fight";
				break;
			case "inspire_work":
			case "inspiration_work":
				normalized = "inspire_work";
				break;
			case "gift":
			case "give_item":
				normalized = "give_item";
				break;
			case "logging":
			case "chop_wood":
			case "cut_plants":
			case "cut_tree":
			case "chopwood":
				normalized = "chop_wood";
				break;
			case "mine":
			case "mine_rock":
			case "miner":
			case "mining":
				normalized = "mine_rock";
				break;
			case "clean_filth":
			case "clean":
			case "sweep":
			case "cleaning":
				normalized = "clean_filth";
				break;
			case "extinguish_fire":
			case "firefight":
			case "extinguish":
			case "put_out_fire":
				normalized = "extinguish_fire";
				break;
			case "hauling":
			case "haul":
			case "haul_items":
			case "carry":
				normalized = "haul_items";
				break;
			case "maintenance":
			case "repair_building":
			case "repair":
			case "fix":
				normalized = "repair_building";
				break;
			case "cooking":
			case "cook":
			case "make_food":
			case "cook_meal":
				normalized = "cook_meal";
				break;
			case "harvest":
			case "harvest_crops":
			case "harvesting":
			case "gather":
				normalized = "harvest_crops";
				break;
			case "medical":
			case "heal":
			case "tend":
			case "tend_patient":
			case "doctor":
				normalized = "tend_patient";
				break;
			case "do_research":
			case "study":
			case "research":
				normalized = "do_research";
				break;
			case "none":
			case "null":
				normalized = "none";
				break;
		}
		// Keep numeric suffix when present; otherwise extract a small count from nearby text for chop_wood.
		if (normalized == "chop_wood" && string.IsNullOrEmpty(argSuffix) && !string.IsNullOrWhiteSpace(call.RawMatch))
		{
			var countMatch = Regex.Match(call.RawMatch, @"\b([2-9]|10)\b");
			if (countMatch.Success) argSuffix = ":" + countMatch.Groups[1].Value;
		}
		call.ActionName = normalized == "none" ? "none" : normalized + argSuffix;
		return call;
	}
}