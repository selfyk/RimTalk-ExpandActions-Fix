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
        public string MemoryEntryId;

        public string DisplayTag => string.IsNullOrWhiteSpace(Arg) ? Intent : $"{Intent}:{Arg}";
    }

    private static readonly Dictionary<int, PendingOrder> _orders = new Dictionary<int, PendingOrder>();
    private const int ExpireTicks = 60000; // Auto-expire after ~1 in-game day

    private static bool _memoryApiInitialized;
    private static System.Reflection.MethodInfo _addKnowledgeExMethod;
    private static System.Reflection.MethodInfo _addKnowledgeMethod;
    private static System.Reflection.MethodInfo _updateKnowledgeMethod;
    private static System.Reflection.MethodInfo _removeKnowledgeMethod;
    private static System.Reflection.MethodInfo _removeKnowledgeByTagMethod;

    private static void InitMemoryApi()
    {
        if (_memoryApiInitialized) return;
        _memoryApiInitialized = true;
        try
        {
            Type apiType = HarmonyLib.AccessTools.TypeByName("RimTalk.Memory.CommonKnowledgeAPI");
            if (apiType == null)
            {
                Log.Warning("[PendingOrderTracker] CommonKnowledgeAPI was not found; active orders will not be synced to memory.");
                return;
            }

            Type matchModeType = HarmonyLib.AccessTools.TypeByName("RimTalk.Memory.KeywordMatchMode") ?? typeof(int);
            _addKnowledgeExMethod = HarmonyLib.AccessTools.Method(
                apiType,
                "AddKnowledgeEx",
                new Type[] { typeof(string), typeof(string), typeof(float), matchModeType, typeof(int), typeof(bool), typeof(bool) }
            ) ?? HarmonyLib.AccessTools.Method(apiType, "AddKnowledgeEx");
            _addKnowledgeMethod = HarmonyLib.AccessTools.Method(apiType, "AddKnowledge");
            _updateKnowledgeMethod = HarmonyLib.AccessTools.Method(apiType, "UpdateKnowledge");
            _removeKnowledgeMethod = HarmonyLib.AccessTools.Method(apiType, "RemoveKnowledge");
            _removeKnowledgeByTagMethod = HarmonyLib.AccessTools.Method(apiType, "RemoveKnowledgeByTag");
            if (_addKnowledgeExMethod == null)
            {
                Log.Warning("[PendingOrderTracker] AddKnowledgeEx was not found; active orders will not be synced to memory.");
            }
        }
        catch (Exception ex)
        {
            Log.Warning("[PendingOrderTracker] Failed to bind CommonKnowledgeAPI: " + ex.Message);
        }
    }

    private static void SyncToMemory(Pawn pawn, PendingOrder order)
    {
        InitMemoryApi();
        if (_addKnowledgeExMethod == null || pawn == null || order == null) return;

        string content = GetPromptSummary(pawn);
        string tag = $"ActiveOrder_{pawn.LabelShort}_{order.Intent}";

        try
        {
            if (!string.IsNullOrEmpty(order.MemoryEntryId) && _updateKnowledgeMethod != null)
            {
                _updateKnowledgeMethod.Invoke(null, new object[] { order.MemoryEntryId, content });
                Log.Message($"[PendingOrderTracker] Updated active-order memory for {pawn.LabelShort}: {content}");
            }
            else
            {
                object id = _addKnowledgeExMethod.Invoke(null, new object[]
                {
                    tag,
                    content,
                    0.95f, // high importance so AI sees it
					0,     // KeywordMatchMode.Any
					pawn.thingIDNumber,
                    false,
                    false
                });
                order.MemoryEntryId = id as string;
                Log.Message($"[PendingOrderTracker] Added active-order memory for {pawn.LabelShort}: {content}; entryId={(order.MemoryEntryId ?? "unavailable")}");
            }
        }
        catch (Exception ex)
        {
            Log.Warning("[PendingOrderTracker] SyncToMemory failed: " + ex.Message);
        }
    }

    private static Pawn FindTrackedPawn(int pawnId)
    {
        var mapPawns = Find.CurrentMap?.mapPawns?.AllPawnsSpawned;
        if (mapPawns != null)
        {
            for (int i = 0; i < mapPawns.Count; i++)
            {
                Pawn p = mapPawns[i];
                if (p != null && p.thingIDNumber == pawnId) return p;
            }
        }

        var colonists = PawnsFinder.AllMaps_FreeColonistsSpawned;
        if (colonists != null)
        {
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                if (p != null && p.thingIDNumber == pawnId) return p;
            }
        }

        return null;
    }

    private static void RemoveFromMemory(PendingOrder order)
    {
        InitMemoryApi();
        if (order == null) return;

        try
        {
            if (!string.IsNullOrEmpty(order.MemoryEntryId) && _removeKnowledgeMethod != null)
            {
                _removeKnowledgeMethod.Invoke(null, new object[] { order.MemoryEntryId });
                order.MemoryEntryId = null;
            }

            if (_removeKnowledgeByTagMethod != null && !string.IsNullOrEmpty(order.Intent))
            {
                Pawn pawn = FindTrackedPawn(order.PawnId);
                string tagPrefix = pawn != null
                    ? $"ActiveOrder_{pawn.LabelShort}_{order.Intent}"
                    : $"ActiveOrder_{order.PawnId}_{order.Intent}";
                _removeKnowledgeByTagMethod.Invoke(null, new object[] { tagPrefix });
            }
            Log.Message($"[PendingOrderTracker] Removed active-order memory for pawn {order.PawnId}: {order.DisplayTag}");
        }
        catch (Exception ex)
        {
            Log.Warning("[PendingOrderTracker] RemoveFromMemory failed: " + ex.Message);
        }
    }


    public static void SetOrder(Pawn pawn, string intent, string arg, OrderStatus status, string reason = null)
    {
        if (pawn == null) return;
        int now = Find.TickManager?.TicksGame ?? 0;
        if (_orders.TryGetValue(pawn.thingIDNumber, out var existing))
        {
            existing.Intent = intent;
            existing.Arg = arg;
            existing.Status = status;
            existing.CreatedTick = now;
            existing.Reason = reason;
            SyncToMemory(pawn, existing);
            return;
        }

        var order = new PendingOrder
        {
            PawnId = pawn.thingIDNumber,
            Intent = intent,
            Arg = arg,
            Status = status,
            CreatedTick = now,
            Reason = reason
        };
        _orders[pawn.thingIDNumber] = order;
        SyncToMemory(pawn, order);
    }

    public static PendingOrder GetOrder(Pawn pawn)
    {
        if (pawn == null) return null;
        return _orders.TryGetValue(pawn.thingIDNumber, out var order) ? order : null;
    }

    public static bool HasActiveOrder(Pawn pawn, string intent, string arg)
    {
        PendingOrder order = GetOrder(pawn);
        return order != null
            && string.Equals(order.Intent, intent, StringComparison.OrdinalIgnoreCase)
            && string.Equals(order.Arg, arg, StringComparison.OrdinalIgnoreCase)
            && (order.Status == OrderStatus.Active || order.Status == OrderStatus.WaitingToWake);
    }

    public static void ClearOrder(Pawn pawn)
    {
        if (pawn == null) return;
        if (_orders.TryGetValue(pawn.thingIDNumber, out var order))
        {
            RemoveFromMemory(order);
            _orders.Remove(pawn.thingIDNumber);
        }
    }

    public static void ResetAll()
    {
        foreach (var order in _orders.Values)
        {
            RemoveFromMemory(order);
        }
        _orders.Clear();
        ActionExecutor.ResetCooldowns();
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

            Pawn pawn = FindTrackedPawn(order.PawnId);
            if (pawn == null || pawn.Dead)
            {
                toRemove.Add(kvp.Key);
                continue;
            }

            // Retry once awake; let ActionExecutor decide whether to transition to Active or clear
            bool stillSleeping = pawn.InBed() || pawn.jobs?.curDriver is JobDriver_LayDown || pawn.jobs?.curJob?.def == JobDefOf.LayDown;
            if (order.Status == OrderStatus.WaitingToWake && !stillSleeping && !pawn.Downed)
            {
                order.Status = OrderStatus.Active;
                order.CreatedTick = now;
                SyncToMemory(pawn, order);
                ActionExecutor.Execute(order.DisplayTag, pawn, null);
                continue;
            }

            if (order.Status == OrderStatus.FailedNotFound && (now - order.CreatedTick) > 600)
            {
                toRemove.Add(kvp.Key);
                continue;
            }

            // Grace period so job transitions (e.g. HaulToCell -> HaulToContainer) don't wipe early
            if (order.Status == OrderStatus.Active && (now - order.CreatedTick) > 180 && !IsDoingMatchingJob(pawn, order.Intent))
            {
                toRemove.Add(kvp.Key);
            }
        }

        for (int i = 0; i < toRemove.Count; i++)
        {
            if (_orders.TryGetValue(toRemove[i], out var doneOrder))
            {
                RemoveFromMemory(doneOrder);
            }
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
