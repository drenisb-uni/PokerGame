using System;
using System.Collections.Generic;
using UnityEngine;

namespace PokerGame.Client.Core.Utils
{
    /// <summary>
    /// Thread-safe in-process pub/sub event bus decoupled from MonoBehaviour lifecycles.
    /// Subscribers must pair Subscribe with Unsubscribe to avoid memory leaks across scene changes.
    /// </summary>
    public static class EventBus
    {
        private static readonly object SyncLock = new object();
        private static readonly Dictionary<Type, List<Delegate>> Listeners = new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;

            lock (SyncLock)
            {
                var type = typeof(T);
                if (!Listeners.TryGetValue(type, out var list))
                {
                    list = new List<Delegate>();
                    Listeners[type] = list;
                }

                if (!list.Contains(handler))
                {
                    list.Add(handler);
                }
            }
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;

            lock (SyncLock)
            {
                var type = typeof(T);
                if (Listeners.TryGetValue(type, out var list))
                {
                    list.Remove(handler);
                    if (list.Count == 0)
                    {
                        Listeners.Remove(type);
                    }
                }
            }
        }

        public static void Publish<T>(T eventMessage)
        {
            if (eventMessage == null) return;

            List<Delegate> snapshot;
            lock (SyncLock)
            {
                var type = typeof(T);
                if (!Listeners.TryGetValue(type, out var list) || list.Count == 0)
                {
                    return;
                }

                snapshot = new List<Delegate>(list);
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                try
                {
                    (snapshot[i] as Action<T>)?.Invoke(eventMessage);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventBus Error] Subscriber handling failed for {typeof(T).Name}: {ex}");
                }
            }
        }

        public static void Clear()
        {
            lock (SyncLock)
            {
                Listeners.Clear();
            }
        }
    }
}
