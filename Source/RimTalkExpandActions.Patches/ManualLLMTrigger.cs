using RimTalkExpandActions.Memory.AI;
using Verse;

namespace RimTalkExpandActions.Patches;

public static class ManualLLMTrigger
{
	public static bool ProcessAIResponse(string aiResponse, Pawn speaker, Pawn listener)
	{
		if (string.IsNullOrEmpty(aiResponse) || speaker == null)
		{
			return false;
		}
		LLMTagParser.ParseResult parseResult = LLMTagParser.Parse(aiResponse);
		if (parseResult.Success)
		{
			return LLMActionTrigger.TriggerAction(parseResult, speaker, listener).Success;
		}
		return false;
	}
}
