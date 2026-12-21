using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RimTalkExpandActions.Memory.Actions;
using Verse;

namespace RimTalkExpandActions.Memory;

public static class AIResponsePostProcessor
{
	private static readonly Regex ActionRegex = new Regex("```(?:json)?\\s*\\{[\\s\\S]*?\"action\"\\s*:\\s*\"(\\w+)\"[\\s\\S]*?\\}\\s*```|\\{[\\s\\S]*?\"action\"\\s*:\\s*\"(\\w+)\"[\\s\\S]*?\\}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	public static string ProcessActionResponse(string responseText, Pawn speaker, Pawn listener)
	{
		if (string.IsNullOrEmpty(responseText))
		{
			return responseText;
		}
		try
		{
			Match match = ActionRegex.Match(responseText);
			if (match.Success)
			{
				string action = ((!string.IsNullOrEmpty(match.Groups[1].Value)) ? match.Groups[1].Value : match.Groups[2].Value);
				string value = match.Value;
				DispatchAction(action, value, speaker, listener);
				return ActionRegex.Replace(responseText, "").Trim();
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] AIResponsePostProcessor error: " + ex.Message);
		}
		return responseText;
	}

	private static void DispatchAction(string action, string jsonBlock, Pawn speaker, Pawn listener)
	{
		try
		{
			string text = action.ToLower();
			if (text == null)
			{
				return;
			}
			switch (text.Length)
			{
			case 9:
				switch (text[0])
				{
				default:
					return;
				case 's':
					break;
				case 'g':
					if (text == "give_item" && speaker != null)
					{
						RimTalkActions.ExecuteGift(speaker, null);
					}
					return;
				}
				if (!(text == "surrender"))
				{
					break;
				}
				goto IL_00d5;
			case 7:
				if (text == "recruit" && speaker != null)
				{
					RimTalkActions.ExecuteRecruit(speaker, listener);
				}
				break;
			case 11:
				if (!(text == "drop_weapon"))
				{
					break;
				}
				goto IL_00d5;
			case 10:
				if (text == "force_rest" && speaker != null)
				{
					RimTalkActions.ExecuteRest(speaker, immediate: true);
				}
				break;
			case 13:
				if (text == "social_dining" && speaker != null && listener != null)
				{
					RimTalkActions.ExecuteSocialDining(speaker, listener);
				}
				break;
			case 12:
				if (text == "social_relax" && speaker != null)
				{
					RimTalkActions.ExecuteSocialRelax(speaker, new List<Pawn> { speaker });
				}
				// [CUSTOM] Daftarkan action tag "equip_weapon" (12 huruf)
				else if (text == "equip_weapon" && speaker != null)
				{
					RimTalkActions.ExecuteEquipWeapon(speaker);
				}
				break;
			case 8:
				break;
				IL_00d5:
				if (speaker != null)
				{
					RimTalkActions.ExecuteDropWeapon(speaker);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Error("[RimTalk-ExpandActions] JSON-compatibility dispatch failed (" + action + "): " + ex.Message);
		}
	}
}
