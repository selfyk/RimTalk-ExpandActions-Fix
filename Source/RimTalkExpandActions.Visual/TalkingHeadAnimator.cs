using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimTalkExpandActions.Visual;

[HarmonyPatch(typeof(PawnRenderNode), "GetTransform")]
public static class TalkingHeadAnimator
{
	private static readonly Dictionary<int, int> speakingEndTick = new Dictionary<int, int>();

	private const int SpeakDurationTicks = 150;

	private const float ScaleAmplitude = 0.045f;

	private const float ScaleFrequency = 0.9f;

	public static void MarkSpeaking(Pawn pawn)
	{
		if (pawn != null && ((Thing)pawn).Spawned && !pawn.Dead)
		{
			speakingEndTick[((Thing)pawn).thingIDNumber] = GenTicks.TicksGame + 150;
		}
	}

	public static bool IsSpeaking(Pawn pawn)
	{
		if (pawn == null)
		{
			return false;
		}
		if (!speakingEndTick.TryGetValue(((Thing)pawn).thingIDNumber, out var value))
		{
			return false;
		}
		if (GenTicks.TicksGame > value)
		{
			speakingEndTick.Remove(((Thing)pawn).thingIDNumber);
			return false;
		}
		return true;
	}

	private static void Postfix(PawnRenderNode __instance, PawnDrawParms parms, ref Vector3 scale)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		if (speakingEndTick.Count == 0 || PawnRenderFlagsExtension.FlagSet(parms.flags, (PawnRenderFlags)16) || PawnRenderFlagsExtension.FlagSet(parms.flags, (PawnRenderFlags)1) || PawnRenderFlagsExtension.FlagSet(parms.flags, (PawnRenderFlags)1024) || (RimTalkExpandActionsMod.Settings != null && !RimTalkExpandActionsMod.Settings.enableTalkingHeadAnimation) || !(__instance is PawnRenderNode_Head))
		{
			return;
		}
		Pawn val = parms.pawn ?? __instance.tree?.pawn;
		if (val != null && speakingEndTick.TryGetValue(((Thing)val).thingIDNumber, out var value))
		{
			int num = value - GenTicks.TicksGame;
			if (num > 0)
			{
				float num2 = 1f + 0.045f * Mathf.Sin((float)num * 0.9f);
				scale.z *= num2;
			}
		}
	}
}
