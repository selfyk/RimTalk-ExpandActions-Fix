using System;
using Verse;

namespace RimTalkExpandActions.Memory.AI;

public static class LLMActionTrigger
{
	public class TriggerResult
	{
		public bool Success { get; set; }

		public string Message { get; set; }

		public string IntentName { get; set; }

		public string TagValue { get; set; }
	}

	public static TriggerResult TriggerStructuredAction(StructuredActionCall actionCall, Pawn speaker, Pawn listener)
	{
		if (actionCall == null || !actionCall.IsValid)
		{
			return new TriggerResult
			{
				Success = false,
				Message = "Invalid action call"
			};
		}
		string actionName = actionCall.ActionName;
		if (actionName.Equals("none", StringComparison.OrdinalIgnoreCase))
		{
			return new TriggerResult
			{
				Success = true,
				Message = "The AI chose to take no action (NONE)",
				TagValue = "none"
			};
		}
		RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
		if (settings != null && !settings.IsActionEnabled(actionName))
		{
			Log.Message("[LLMActionTrigger] Action '" + actionName + "' is disabled in the settings; skipped");
			return new TriggerResult
			{
				Success = false,
				Message = "Action '" + actionName + "' is disabled",
				IntentName = actionName,
				TagValue = actionName
			};
		}
		RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
		if (settings2 != null && settings2.enableDetailedLogging)
		{
			Log.Message($"[LLMActionTrigger] Triggering structured action: {actionName}, argument count: {actionCall.Arguments?.Count ?? 0}");
			Log.Message("[LLMActionTrigger] Speaker: " + ((speaker != null) ? ((Entity)speaker).LabelShort : null) + ", listener: " + ((listener != null) ? ((Entity)listener).LabelShort : null));
		}
		try
		{
			ActionExecutor.Execute(actionName, speaker, listener);
			return new TriggerResult
			{
				Success = true,
				Message = "Action triggered: " + actionName,
				IntentName = actionName,
				TagValue = actionName
			};
		}
		catch (Exception ex)
		{
			Log.Error("[LLMActionTrigger] Exception while executing the action: " + ex.Message);
			return new TriggerResult
			{
				Success = false,
				Message = "Action failed: " + ex.Message,
				IntentName = actionName,
				TagValue = actionName
			};
		}
	}

	public static TriggerResult TriggerAction(LLMTagParser.ParseResult parseResult, Pawn speaker, Pawn listener)
	{
		if (parseResult == null || !parseResult.Success)
		{
			return new TriggerResult
			{
				Success = false,
				Message = "Invalid parse result"
			};
		}
		if (parseResult.TagValue == "none")
		{
			return new TriggerResult
			{
				Success = true,
				Message = "The AI chose to take no action (NONE)",
				TagValue = "none"
			};
		}
		string tagValue = parseResult.TagValue;
		string baseActionName = tagValue;
		int colonIndex = baseActionName.IndexOf(':');
		if (colonIndex > 0)
		{
			baseActionName = baseActionName.Substring(0, colonIndex).Trim();
		}

		if (!LLMTagParser.IsValidTagValue(parseResult.TagType, baseActionName))
		{
			return new TriggerResult
			{
				Success = false,
				Message = $"Invalid tag value: {parseResult.TagType}: {parseResult.TagValue}"
			};
		}
		RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
		if (settings != null && !settings.IsActionEnabled(baseActionName))
		{
			Log.Message("[LLMActionTrigger] Action '" + baseActionName + "' is disabled in the settings; skipped");
			return new TriggerResult
			{
				Success = false,
				Message = "Action '" + baseActionName + "' is disabled",
				IntentName = tagValue,
				TagValue = tagValue
			};
		}
		RimTalkExpandActionsSettings settings2 = RimTalkExpandActionsMod.Settings;
		if (settings2 != null && settings2.enableDetailedLogging)
		{
			Log.Message("[LLMActionTrigger] Parsed tag: " + parseResult.OriginalTag);
			Log.Message("[LLMActionTrigger] Mapped to executor intent: " + tagValue);
			Log.Message("[LLMActionTrigger] Speaker: " + ((speaker != null) ? ((Entity)speaker).LabelShort : null) + ", listener: " + ((listener != null) ? ((Entity)listener).LabelShort : null));
		}
		try
		{
			ActionExecutor.Execute(tagValue, speaker, listener);
			return new TriggerResult
			{
				Success = true,
				Message = "Action triggered: " + tagValue,
				IntentName = tagValue,
				TagValue = parseResult.TagValue
			};
		}
		catch (Exception ex)
		{
			Log.Error("[LLMActionTrigger] Exception while executing the action: " + ex.Message);
			return new TriggerResult
			{
				Success = false,
				Message = "Action failed: " + ex.Message,
				IntentName = tagValue,
				TagValue = parseResult.TagValue
			};
		}
	}
}
