using System;
using System.Collections.Generic;
using Verse;

namespace RimTalkExpandActions.SocialDining;

public class SharedFoodTracker : ThingComp
{
	private HashSet<Pawn> activePawns = new HashSet<Pawn>();

	private int initialStackCount = -1;

	private bool isBeingShared;

	public bool IsBeingShared => isBeingShared;

	public int ActiveEatersCount
	{
		get
		{
			lock (activePawns)
			{
				return activePawns.Count;
			}
		}
	}

	public CompProperties_SharedFoodTracker Props => (CompProperties_SharedFoodTracker)(object)base.props;

	public void RegisterEater(Pawn pawn)
	{
		if (pawn == null)
		{
			return;
		}
		lock (activePawns)
		{
			if (activePawns.Count == 0)
			{
				initialStackCount = ((Thing)base.parent).stackCount;
				isBeingShared = true;
			}
			activePawns.Add(pawn);
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			if (settings != null && settings.enableDetailedLogging)
			{
				Log.Message($"[SharedFoodTracker] Registered eater {((Entity)pawn).LabelShort}; {activePawns.Count} now eating");
			}
		}
	}

	public bool UnregisterEater(Pawn pawn)
	{
		if (pawn == null)
		{
			return false;
		}
		bool flag = false;
		lock (activePawns)
		{
			activePawns.Remove(pawn);
			if (activePawns.Count == 0)
			{
				isBeingShared = false;
				flag = true;
			}
			RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
			if (settings != null && settings.enableDetailedLogging)
			{
				Log.Message($"[SharedFoodTracker] Unregistered eater {((Entity)pawn).LabelShort}; {activePawns.Count} left, isLastEater={flag}");
			}
		}
		return flag;
	}

	public bool IsEaterRegistered(Pawn pawn)
	{
		lock (activePawns)
		{
			return activePawns.Contains(pawn);
		}
	}

	public bool ShouldPreventConsumption()
	{
		lock (activePawns)
		{
			return activePawns.Count > 1;
		}
	}

	public override void PostExposeData()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Invalid comparison between Unknown and I4
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Invalid comparison between Unknown and I4
		((ThingComp)this).PostExposeData();
		List<Pawn> list = null;
		if ((int)Scribe.mode == 1)
		{
			lock (activePawns)
			{
				list = new List<Pawn>(activePawns);
			}
		}
		Scribe_Collections.Look<Pawn>(ref list, "activePawns", (LookMode)3, Array.Empty<object>());
		Scribe_Values.Look<int>(ref initialStackCount, "initialStackCount", -1, false);
		Scribe_Values.Look<bool>(ref isBeingShared, "isBeingShared", false, false);
		if ((int)Scribe.mode != 2)
		{
			return;
		}
		lock (activePawns)
		{
			activePawns.Clear();
			if (list == null)
			{
				return;
			}
			foreach (Pawn item in list)
			{
				if (item != null)
				{
					activePawns.Add(item);
				}
			}
		}
	}

	public override void PostDestroy(DestroyMode mode, Map previousMap)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		((ThingComp)this).PostDestroy(mode, previousMap);
		lock (activePawns)
		{
			activePawns.Clear();
		}
	}
}
