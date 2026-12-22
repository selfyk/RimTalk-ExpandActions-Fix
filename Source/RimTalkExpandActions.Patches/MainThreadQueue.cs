using System;
using System.Collections.Concurrent;
using Verse;

namespace RimTalkExpandActions.Memory.AI
{
    public static class MainThreadQueue
    {
        private static readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();
        private static long _flushAtUtcTicks = 0;
        private static readonly long SyncDelayTicks = TimeSpan.FromMilliseconds(600).Ticks;

        // Called from any thread (e.g., async HTTP callback)
        public static void Enqueue(Action action)
        {
            if (action != null)
            {
                Pending.Enqueue(action);
                System.Threading.Interlocked.CompareExchange(
                    ref _flushAtUtcTicks,
                    DateTime.UtcNow.Ticks + SyncDelayTicks,
                    0);
            }
        }

        // Must be called strictly from Unity/Waylith main thread
        public static void Drain()
        {
            long flushAt = System.Threading.Interlocked.Read(ref _flushAtUtcTicks);
            if (flushAt == 0 || DateTime.UtcNow.Ticks < flushAt)
            {
                return;
            }

            System.Threading.Interlocked.Exchange(ref _flushAtUtcTicks, 0);
            while (Pending.TryDequeue(out var action))
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Log.Error($"[RimTalk-ExpandActions] MainThreadQueue action failed: {ex}");
                }
            }
        }
    }
}
