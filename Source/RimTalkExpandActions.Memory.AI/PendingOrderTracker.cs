using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimTalkExpandActions.Memory.AI;

public static class PendingOrderTracker
{
    public enum OrderStatus
    {
        Active,
        WaitingToWake,
        FailedNotFound
    }

    public class PendingOrder
    {
        public int PawnId;
        public string Intent;
        public string Arg;
        public OrderStatus Status;
        public int CreatedTick;
        public string Reason;

        public string DisplayTag => string.IsNullOrWhiteSpace(Arg) ? Intent : $"{Intent}:{Arg}";
    }

    private static readonly Dictionary<int, PendingOrder> _orders = new Dictionary<int, PendingOrder>();
    private const int ExpireTicks = 60000; // Auto-expire after ~1 in-game day

    public static void SetOrder(Pawn pawn, string intent, string arg, OrderStatus status, string reason = null)
    {
        if (pawn == null) return;
        int now = Find.TickManager?.TicksGame ?? 0;
        _orders[pawn.thingIDNumber] = new PendingOrder
        {
            PawnId = pawn.thingIDNumber,
            Intent = intent,
            Arg = arg,
            Status = status,
            CreatedTick = now,
            Reason = reason
        };
    }

    public static PendingOrder GetOrder(Pawn pawn)
    {
        if (pawn == null) return null;
        return _orders.TryGetValue(pawn.thingIDNumber, out var order) ? order : null;
    }

    public static void ClearOrder(Pawn pawn)
    {
        if (pawn == null) return;
        _orders.Remove(pawn.thingIDNumber);
    }

    public static string GetPromptSummary(Pawn pawn)
    {
        var order = GetOrder(pawn);
        if (order == null) return string.Empty;

        string stateText = order.Status switch
        {
            OrderStatus.Active => "in progress",
            OrderStatus.WaitingToWake => "waiting until awake/free",
            OrderStatus.FailedNotFound => $"could not find target ({order.Reason ?? "missing"})",
            _ => "pending"
        };

        return $"[Active Order: {order.DisplayTag} ({stateText})]";
    }

    public static void TickAll()
    {
        if (_orders.Count == 0 || Find.CurrentMap == null) return;
        int now = Find.TickManager?.TicksGame ?? 0;
        List<int> toRemove = new List<int>();

        foreach (var kvp in _orders)
        {
            var order = kvp.Value;
            if (now - order.CreatedTick > ExpireTicks)
            {
                toRemove.Add(kvp.Key);
                continue;
            }

            Pawn pawn = Find.CurrentMap.mapPawns?.FreeColonistsSpawned?.Find(p => p.thingIDNumber == order.PawnId);
            if (pawn == null || pawn.Dead)
            {
                toRemove.Add(kvp.Key);
                continue;
            }

            // If waiting to wake and now awake/free, clear so ActionExecutor can re-run it
            if (order.Status == OrderStatus.WaitingToWake && !pawn.InBed() && !pawn.Downed)
            {
                ActionExecutor.Execute(order.DisplayTag, pawn, null);
                toRemove.Add(kvp.Key);
                continue;
            }

            // Auto-clear active order when pawn is no longer running a matching job
            if (order.Status == OrderStatus.Active && !IsDoingMatchingJob(pawn, order.Intent))
            {
                toRemove.Add(kvp.Key);
            }
        }

        for (int i = 0; i < toRemove.Count; i++)
        {
            _orders.Remove(toRemove[i]);
        }
    }

    private static bool IsDoingMatchingJob(Pawn pawn, string intent)
    {
        JobDef curDef = pawn?.jobs?.curJob?.def;
        if (curDef == null) return false;

        return intent switch
        {
            "chop_wood" => curDef == JobDefOf.CutPlant,
            "haul_items" => curDef == JobDefOf.HaulToCell || curDef == JobDefOf.HaulToContainer,
            "clean_filth" => curDef == JobDefOf.Clean,
            "mine_rock" => curDef == JobDefOf.Mine,
            _ => false
        };
    }
}
