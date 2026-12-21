using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace PokerGame.Client.Core.Utils
{
    /// <summary>
    /// Thread-safe singleton that marshals callbacks from background threads onto Unity's main thread.
    /// </summary>
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        private static readonly Queue<Action> ExecutionQueue = new Queue<Action>();
        private static UnityMainThreadDispatcher _instance;
        private static int _mainThreadId = -1;

        public static bool IsInitialized => _instance != null;

        public static bool IsMainThread =>
            _mainThreadId != -1 && Thread.CurrentThread.ManagedThreadId == _mainThreadId;

        /// <summary>
        /// Ensures a persistent dispatcher GameObject exists when called from Unity's main thread.
        /// </summary>
        public static UnityMainThreadDispatcher EnsureExists()
        {
            if (_instance != null) return _instance;

            var existing = FindFirstObjectByType<UnityMainThreadDispatcher>();
            if (existing != null)
            {
                _instance = existing;
                if (_mainThreadId == -1) _mainThreadId = Thread.CurrentThread.ManagedThreadId;
                return _instance;
            }

            var go = new GameObject("[UnityMainThreadDispatcher]");
            _instance = go.AddComponent<UnityMainThreadDispatcher>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance == null || _instance == this)
            {
                _instance = this;
                _mainThreadId = Thread.CurrentThread.ManagedThreadId;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            List<Action> actionsToRun = null;

            lock (ExecutionQueue)
            {
                if (ExecutionQueue.Count > 0)
                {
                    actionsToRun = new List<Action>(ExecutionQueue.Count);
                    while (ExecutionQueue.Count > 0)
                    {
                        actionsToRun.Add(ExecutionQueue.Dequeue());
                    }
                }
            }

            if (actionsToRun == null) return;

            for (int i = 0; i < actionsToRun.Count; i++)
            {
                try
                {
                    actionsToRun[i]?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[MainThreadDispatcher] Dispatched action threw an exception: {ex}");
                }
            }
        }

        /// <summary>
        /// Queues an action to execute during the next Unity Update() frame.
        /// </summary>
        public static void Enqueue(Action action)
        {
            if (action == null) return;

            lock (ExecutionQueue)
            {
                ExecutionQueue.Enqueue(action);
            }
        }

        /// <summary>
        /// Runs immediately if already on Unity's main thread; otherwise queues for the next Update() frame.
        /// </summary>
        public static void RunOnMainThread(Action action)
        {
            if (action == null) return;

            if (IsMainThread)
            {
                action();
            }
            else
            {
                Enqueue(action);
            }
        }
    }
}
