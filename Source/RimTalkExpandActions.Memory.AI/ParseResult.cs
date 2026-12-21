using System.Collections.Generic;

namespace RimTalkExpandActions.Memory.AI;

public class ParseResult
{
	public bool Success { get; set; }

	public TagType TagType { get; set; }

	public string TagValue { get; set; }

	public string OriginalTag { get; set; }

	public string CleanedResponse { get; set; }

	public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
}
