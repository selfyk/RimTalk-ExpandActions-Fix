using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.SocialDining;

public class JobDriver_SocialDine : JobDriver
{
	private const TargetIndex FoodInd = (TargetIndex)1;

	private const TargetIndex TableInd = (TargetIndex)2;

	private const TargetIndex PartnerInd = (TargetIndex)3;

	private bool isRegisteredWithTracker;

	private float cachedNutritionPerTick;

	private int cachedTicksToEat = 500;

	private Thing Food
	{
		get
		{
			LocalTargetInfo target = base.job.GetTarget((TargetIndex)1);
			return target.Thing;
		}
	}

	private Thing Table
	{
		get
		{
			if (!base.job.targetB.HasThing)
			{
				return null;
			}
			return base.job.targetB.Thing;
		}
	}

	private Pawn Partner
	{
		get
		{
			LocalTargetInfo target = base.job.GetTarget((TargetIndex)3);
			return (Pawn)target.Thing;
		}
	}

	public override bool TryMakePreToilReservations(bool errorOnFailed)
	{
		if (!ReservationUtility.Reserve(base.pawn, Food, base.job, 2, -1, (ReservationLayerDef)null, false, false))
		{
			Map map = ((Thing)base.pawn).Map;
			object obj;
			if (map == null)
			{
				obj = null;
			}
			else
			{
				ReservationManager reservationManager = map.reservationManager;
				obj = ((reservationManager != null) ? reservationManager.FirstRespectedReserver(Food, base.pawn, (ReservationLayerDef)null) : null);
			}
			Pawn val = (Pawn)obj;
			if (val != Partner)
			{
				if (errorOnFailed)
				{
					Log.Warning("[SocialDine] " + ((Entity)base.pawn).LabelShort + " cannot reserve the food; it is already reserved by " + (((val != null) ? ((Entity)val).LabelShort : null) ?? "unknown") + ".");
				}
				return false;
			}
		}
		if (base.job.targetB.IsValid)
		{
			int num = 2;
			if (base.job.targetB.HasThing)
			{
				ThingDef def = base.job.targetB.Thing.def;
				if (def != null && (int)def.surfaceType == 2)
				{
					num = 8;
				}
			}
			if (!ReservationUtility.Reserve(base.pawn, base.job.targetB, base.job, num, 0, (ReservationLayerDef)null, errorOnFailed, false))
			{
				return false;
			}
		}
		return true;
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		ToilFailConditions.FailOn<JobDriver_SocialDine>(this, (Func<bool>)(() => Partner == null || Partner.Dead || !((Thing)Partner).Spawned));
		ToilFailConditions.FailOn<JobDriver_SocialDine>(this, (Func<bool>)(() =>
		{
			if (Food == null || Food.Destroyed)
			{
				return true;
			}
			if (IsFoodWithPartner() || IsFoodWithMe())
			{
				return false;
			}
			return !Food.Spawned;
		}));
		((JobDriver)this).AddFinishAction((Action<JobCondition>)((JobCondition condition) =>
		{
			CleanupTracker();
		}));
		yield return Toils_General.Do((Action)(() =>
		{
			if (Food != null && !Food.Destroyed)
			{
				Thing food = Food;
				ThingWithComps val2 = (ThingWithComps)(object)((food is ThingWithComps) ? food : null);
				if (val2 != null)
				{
					SharedFoodTracker sharedFoodTracker = ThingCompUtility.TryGetComp<SharedFoodTracker>((Thing)(object)val2);
					if (sharedFoodTracker != null && !isRegisteredWithTracker)
					{
						sharedFoodTracker.RegisterEater(base.pawn);
						isRegisteredWithTracker = true;
					}
				}
			}
		}));
		Toil gotoTable;
		if (Table != null)
		{
			gotoTable = Toils_Goto.GotoThing((TargetIndex)2, (PathEndMode)1, false);
		}
		else
		{
			IntVec3 val = ((Partner == null || !((Thing)Partner).Spawned) ? ((Thing)base.pawn).Position : IntVec3Utility.ToIntVec3((((Thing)base.pawn).DrawPos + ((Thing)Partner).DrawPos) / 2f));
			gotoTable = Toils_Goto.GotoCell(val, (PathEndMode)2);
		}
		Toil eatToil = null;
		yield return Toils_General.Do((Action)(() =>
		{
			bool flag = IsFoodWithPartner();
			bool flag2 = IsFoodWithMe();
			if (flag)
			{
				base.pawn.jobs.curDriver.JumpToToil(gotoTable);
			}
			else if (flag2)
			{
				base.pawn.jobs.curDriver.JumpToToil(gotoTable);
			}
			else if (((Thing)base.pawn).thingIDNumber >= ((Thing)Partner).thingIDNumber)
			{
				base.pawn.jobs.curDriver.JumpToToil(gotoTable);
			}
		}));
		yield return ToilFailConditions.FailOnDespawnedNullOrForbidden<Toil>(Toils_Goto.GotoThing((TargetIndex)1, (PathEndMode)3, false), (TargetIndex)1);
		yield return ToilFailConditions.FailOnDestroyedNullOrForbidden<Toil>(Toils_Haul.StartCarryThing((TargetIndex)1, false, true, false, true, false), (TargetIndex)1);
		yield return gotoTable;
		yield return new Toil
		{
			initAction = () =>
			{
				if (base.pawn.carryTracker.CarriedThing == Food)
				{
					base.pawn.carryTracker.TryDropCarriedThing(((Thing)base.pawn).Position, (ThingPlaceMode)0, out Thing _, (Action<Thing, int>)null);
				}
			},
			defaultCompleteMode = (ToilCompleteMode)1
		};
		int waitTimeout = 2500;
		Toil waitForFood = new Toil
		{
			initAction = () =>
			{
				base.pawn.pather.StopDead();
				base.pawn.jobs.curDriver.ticksLeftThisToil = waitTimeout;
			},
			tickAction = () =>
			{
				if (Partner != null && ((Thing)Partner).Spawned)
				{
					base.pawn.rotationTracker.FaceTarget(Partner);
				}
				JobDriver curDriver = base.pawn.jobs.curDriver;
				curDriver.ticksLeftThisToil--;
			},
			defaultCompleteMode = (ToilCompleteMode)5
		};
		waitForFood.AddEndCondition((Func<JobCondition>)(() =>
		{
			if (Food != null && Food.Spawned && (Food.Position == ((Thing)base.pawn).Position || IntVec3Utility.DistanceTo(Food.Position, ((Thing)base.pawn).Position) < 2f))
			{
				return (JobCondition)2;
			}
			if (IsFoodWithPartner() && Partner != null && ((Thing)Partner).Spawned && IntVec3Utility.DistanceTo(((Thing)Partner).Position, ((Thing)base.pawn).Position) < 3f)
			{
				return (JobCondition)2;
			}
			return (base.pawn.jobs.curDriver.ticksLeftThisToil > 0) ? ((JobCondition)1) : ((JobCondition)4);
		}));
		Func<bool> func = () =>
		{
			if (Food == null)
			{
				return false;
			}
			if (Food.Spawned && (Food.Position == ((Thing)base.pawn).Position || IntVec3Utility.DistanceTo(Food.Position, ((Thing)base.pawn).Position) < 2f))
			{
				return true;
			}
			return (IsFoodWithPartner() && Partner != null && ((Thing)Partner).Spawned && IntVec3Utility.DistanceTo(((Thing)Partner).Position, ((Thing)base.pawn).Position) < 3f) ? true : false;
		};
		Toil prepareEating = new Toil
		{
			initAction = () =>
			{
				eatToil = MakeEatingToilSafe();
			},
			defaultCompleteMode = (ToilCompleteMode)1
		};
		yield return Toils_Jump.JumpIf(prepareEating, func);
		yield return waitForFood;
		yield return prepareEating;
		yield return MakeActualEatingToil();
		yield return new Toil
		{
			initAction = () =>
			{
				CleanupTracker();
				if (Partner != null && !Partner.Dead && base.pawn.needs?.mood?.thoughts?.memories != null)
				{
					base.pawn.needs.mood.thoughts.memories.TryGainMemory(SocialDiningDefOf.AteWithColonist, Partner, (Precept)null);
				}
			},
			defaultCompleteMode = (ToilCompleteMode)1
		};
	}

	private bool IsFoodWithPartner()
	{
		if (Food == null || Partner == null)
		{
			return false;
		}
		if ((object)Food.ParentHolder != Partner)
		{
			IThingHolder parentHolder = Food.ParentHolder;
			Pawn_InventoryTracker val = (Pawn_InventoryTracker)(object)((parentHolder is Pawn_InventoryTracker) ? parentHolder : null);
			if (val == null || val.pawn != Partner)
			{
				IThingHolder parentHolder2 = Food.ParentHolder;
				Pawn_CarryTracker val2 = (Pawn_CarryTracker)(object)((parentHolder2 is Pawn_CarryTracker) ? parentHolder2 : null);
				if (val2 != null)
				{
					return val2.pawn == Partner;
				}
				return false;
			}
		}
		return true;
	}

	private bool IsFoodWithMe()
	{
		if (Food == null)
		{
			return false;
		}
		if ((object)Food.ParentHolder != base.pawn)
		{
			IThingHolder parentHolder = Food.ParentHolder;
			Pawn_InventoryTracker val = (Pawn_InventoryTracker)(object)((parentHolder is Pawn_InventoryTracker) ? parentHolder : null);
			if (val == null || val.pawn != base.pawn)
			{
				IThingHolder parentHolder2 = Food.ParentHolder;
				Pawn_CarryTracker val2 = (Pawn_CarryTracker)(object)((parentHolder2 is Pawn_CarryTracker) ? parentHolder2 : null);
				if (val2 != null)
				{
					return val2.pawn == base.pawn;
				}
				return false;
			}
		}
		return true;
	}

	private Toil MakeEatingToilSafe()
	{
		if (Food != null && Food.def != null)
		{
			float nutrition = FoodUtility.GetNutrition(base.pawn, Food, Food.def);
			cachedTicksToEat = (int)(nutrition * 1600f);
			if (cachedTicksToEat <= 0)
			{
				cachedTicksToEat = 500;
			}
			cachedNutritionPerTick = nutrition / (float)cachedTicksToEat;
		}
		else
		{
			cachedTicksToEat = 500;
			cachedNutritionPerTick = 0.5f / (float)cachedTicksToEat;
		}
		return new Toil
		{
			defaultCompleteMode = (ToilCompleteMode)1
		};
	}

	private Toil MakeActualEatingToil()
	{
		Toil val = new Toil
		{
			initAction = () =>
			{
				base.pawn.pather.StopDead();
				if (cachedTicksToEat <= 0 && Food != null && Food.def != null)
				{
					float nutrition = FoodUtility.GetNutrition(base.pawn, Food, Food.def);
					cachedTicksToEat = (int)(nutrition * 1600f);
					if (cachedTicksToEat <= 0)
					{
						cachedTicksToEat = 500;
					}
					cachedNutritionPerTick = nutrition / (float)cachedTicksToEat;
				}
				base.pawn.jobs.curDriver.ticksLeftThisToil = cachedTicksToEat;
			},
			tickAction = () =>
			{
				if (Partner != null && ((Thing)Partner).Spawned)
				{
					base.pawn.rotationTracker.FaceTarget(Partner);
				}
				if (base.pawn.needs?.food != null && cachedNutritionPerTick > 0f)
				{
					Need_Food food = base.pawn.needs.food;
					((Need)food).CurLevel = ((Need)food).CurLevel + cachedNutritionPerTick;
				}
			},
			defaultCompleteMode = (ToilCompleteMode)3,
			defaultDuration = ((cachedTicksToEat > 0) ? cachedTicksToEat : 500),
			handlingFacing = true
		};
		if (Food?.def?.ingestible?.ingestEffect != null)
		{
			ToilEffects.WithEffect(val, (Func<EffecterDef>)(() => Food?.def?.ingestible?.ingestEffect), (TargetIndex)1, null);
		}
		ToilEffects.WithProgressBar(val, (TargetIndex)1, (Func<float>)(() =>
		{
			int num = ((cachedTicksToEat > 0) ? cachedTicksToEat : 500);
			return 1f - (float)base.pawn.jobs.curDriver.ticksLeftThisToil / (float)num;
		}), false, -0.5f, false);
		if (Food?.def?.ingestible?.ingestSound != null)
		{
			ToilEffects.PlaySustainerOrSound(val, (Func<SoundDef>)(() => Food?.def?.ingestible?.ingestSound), 1f);
		}
		return val;
	}

	private void CleanupTracker()
	{
		if (!isRegisteredWithTracker || Food == null || Food.Destroyed)
		{
			return;
		}
		Thing food = Food;
		ThingWithComps val = (ThingWithComps)(object)((food is ThingWithComps) ? food : null);
		if (val == null)
		{
			return;
		}
		SharedFoodTracker sharedFoodTracker = ThingCompUtility.TryGetComp<SharedFoodTracker>((Thing)(object)val);
		if (sharedFoodTracker != null)
		{
			bool flag = sharedFoodTracker.UnregisterEater(base.pawn);
			isRegisteredWithTracker = false;
			if (flag && !Food.Destroyed)
			{
				Food.Destroy((DestroyMode)0);
			}
		}
	}

	public override void Notify_PatherFailed()
	{
		((JobDriver)this).Notify_PatherFailed();
		CleanupTracker();
	}

	public override string GetReport()
	{
		if (Partner != null)
		{
			return "Dining with " + ((Entity)Partner).LabelShort;
		}
		return ((JobDriver)this).GetReport();
	}
}