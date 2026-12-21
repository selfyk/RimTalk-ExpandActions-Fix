using System;
using System.Collections.Generic;
using Verse;

namespace RimTalkExpandActions.Memory.AI;

public static class DialogueTriggerTracker
{
	public class LogEntry
	{
		public int Id;

		public int GameTick;

		public string TimeString;

		public string SpeakerName;

		public string ListenerName;

		public string RawResponse;

		public string CleanedResponse;

		public bool HasActionTag;

		public string ActionName;

		public bool IsBlockedBySetting;

		public bool ExecutionSuccess;

		public string ExecutionMessage;
	}

	private const int MaxEntries = 60;

	private static readonly List<LogEntry> _entries = new List<LogEntry>();

	private static readonly object _lock = new object();

	private static int _nextId = 1;

	public static int TotalIntercepted { get; private set; } = 0;

	public static int TotalActionsDetected { get; private set; } = 0;

	public static int TotalExecutedSuccess { get; private set; } = 0;

	public static int TotalBlockedBySetting { get; private set; } = 0;

	public static int TotalNoAction { get; private set; } = 0;

	public static void Record(Pawn speaker, Pawn listener, string rawResponse, string cleanedResponse, bool hasActionTag, string actionName, bool isBlockedBySetting, bool executionSuccess, string executionMessage)
	{
		lock (_lock)
		{
			TotalIntercepted++;
			if (hasActionTag && !string.IsNullOrEmpty(actionName) && actionName != "none")
			{
				TotalActionsDetected++;
				if (isBlockedBySetting)
				{
					TotalBlockedBySetting++;
				}
				else if (executionSuccess)
				{
					TotalExecutedSuccess++;
				}
			}
			else
			{
				TotalNoAction++;
			}
			LogEntry item = new LogEntry
			{
				Id = _nextId++,
				GameTick = ((Current.Game != null && Find.TickManager != null) ? Find.TickManager.TicksGame : 0),
				TimeString = DateTime.Now.ToString("HH:mm:ss"),
				SpeakerName = (((speaker != null) ? ((Entity)speaker).LabelShort : null) ?? "unknown / talking to self"),
				ListenerName = (((listener != null) ? ((Entity)listener).LabelShort : null) ?? "none"),
				RawResponse = (rawResponse ?? ""),
				CleanedResponse = (cleanedResponse ?? ""),
				HasActionTag = hasActionTag,
				ActionName = (actionName ?? "none"),
				IsBlockedBySetting = isBlockedBySetting,
				ExecutionSuccess = executionSuccess,
				ExecutionMessage = (executionMessage ?? "")
			};
			_entries.Insert(0, item);
			if (_entries.Count > 60)
			{
				_entries.RemoveAt(_entries.Count - 1);
			}
		}
	}

	public static List<LogEntry> GetEntries()
	{
		lock (_lock)
		{
			return new List<LogEntry>(_entries);
		}
	}

	public static void Clear()
	{
		lock (_lock)
		{
			_entries.Clear();
			TotalIntercepted = 0;
			TotalActionsDetected = 0;
			TotalExecutedSuccess = 0;
			TotalBlockedBySetting = 0;
			TotalNoAction = 0;
		}
	}
}
