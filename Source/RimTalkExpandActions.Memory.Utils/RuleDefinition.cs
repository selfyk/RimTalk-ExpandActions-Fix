using Verse;

namespace RimTalkExpandActions.Memory.Utils;

public class RuleDefinition
{
	public string Id { get; set; }

	public string ContentKey { get; set; }

	public string FallbackContent { get; set; }

	public float Importance { get; set; }

	public string IntentTag { get; set; }

	public string Tag => IntentTag;

	public string TagFormat => "<action name=\"" + IntentTag + "\" />";

	public string[] Keywords => TriggerKeywords;

	public string[] TriggerKeywords => new string[1] { IntentTag };

	public string Content
	{
		get
		{
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			if (!string.IsNullOrEmpty(ContentKey) && Translator.CanTranslate(ContentKey))
			{
				return ((object)Translator.Translate(ContentKey)/*cast due to constrained. prefix*/).ToString();
			}
			return FallbackContent;
		}
	}

	public RuleDefinition(string id, string contentKey, string fallbackContent, float importance, string intentTag)
	{
		Id = id;
		ContentKey = contentKey;
		FallbackContent = fallbackContent;
		Importance = importance;
		IntentTag = intentTag;
	}
}
