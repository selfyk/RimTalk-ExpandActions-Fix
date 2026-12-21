using HarmonyLib;
using RimTalkExpandActions.SocialDining;
using RimWorld;
using Verse;

namespace RimTalkExpandActions.Patches;

[HarmonyPatch]
public static class SocialDiningPatches
{
	[HarmonyPatch(typeof(Thing), "Destroy")]
	public static class Patch_Thing_Destroy
	{
		[HarmonyPrefix]
		public static bool Prefix(Thing __instance, DestroyMode mode)
		{
			try
			{
				if (__instance == null)
				{
					return true;
				}
				if (__instance.def == null)
				{
					return true;
				}
				if (__instance.Destroyed)
				{
					return true;
				}
				if (!__instance.def.IsIngestible)
				{
					return true;
				}
				ThingWithComps val = (ThingWithComps)(object)((__instance is ThingWithComps) ? __instance : null);
				if (val == null)
				{
					return true;
				}
				if (val.AllComps == null)
				{
					return true;
				}
				SharedFoodTracker sharedFoodTracker = ThingCompUtility.TryGetComp<SharedFoodTracker>((Thing)(object)val);
				if (sharedFoodTracker == null)
				{
					return true;
				}
				if (sharedFoodTracker.IsBeingShared && sharedFoodTracker.ActiveEatersCount > 0)
				{
					RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
					if (settings != null && settings.enableDetailedLogging)
					{
						Log.Warning("[SocialDiningPatches] Prevented destruction of shared food " + ((Entity)__instance).Label + ", " + $"{sharedFoodTracker.ActiveEatersCount} pawn(s) still eating it");
					}
					return false;
				}
			}
			catch
			{
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(FoodUtility), "BestFoodSourceOnMap")]
	public static class Patch_FoodUtility_BestFoodSourceOnMap
	{
		[HarmonyPostfix]
		public static void Postfix(Pawn getter, ref Thing __result)
		{
			try
			{
				if (__result == null || __result.def == null || !__result.def.IsIngestible || __result.Destroyed)
				{
					return;
				}
				Thing obj = __result;
				ThingWithComps val = (ThingWithComps)(object)((obj is ThingWithComps) ? obj : null);
				if (val == null || val.AllComps == null)
				{
					return;
				}
				SharedFoodTracker sharedFoodTracker = ThingCompUtility.TryGetComp<SharedFoodTracker>((Thing)(object)val);
				if (sharedFoodTracker != null && sharedFoodTracker.ActiveEatersCount >= 2)
				{
					RimTalkExpandActionsSettings settings = RimTalkExpandActionsMod.Settings;
					if (settings != null && settings.enableDetailedLogging)
					{
						Log.Message("[SocialDiningPatches] Excluded already-shared food " + ((Entity)__result).Label + ", " + $"{sharedFoodTracker.ActiveEatersCount} pawn(s) currently eating it");
					}
					__result = null;
				}
			}
			catch
			{
			}
		}
	}
}
