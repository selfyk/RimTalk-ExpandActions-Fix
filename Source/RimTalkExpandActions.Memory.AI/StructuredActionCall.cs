using System;
using System.Collections.Generic;

namespace RimTalkExpandActions.Memory.AI;

public class StructuredActionCall
{
	public string ActionName { get; set; }

	public Dictionary<string, string> Arguments { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public string RawMatch { get; set; }

	public bool IsValid => !string.IsNullOrEmpty(ActionName);

	public string GetArgument(string key, string defaultValue = "")
	{
		if (Arguments != null && Arguments.TryGetValue(key, out var value))
		{
			return value;
		}
		return defaultValue;
	}
}
