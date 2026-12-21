using Verse;

namespace RimTalkExpandActions.SocialDining;

public class CompProperties_SharedFoodTracker : CompProperties
{
	public int shareDurationTicks = 25000;

	public CompProperties_SharedFoodTracker()
	{
		base.compClass = typeof(SharedFoodTracker);
	}
}
