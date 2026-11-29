using System;
using System.Collections.Generic;
using UnityEngine;

namespace PokerGame.Client.Utils
{
    /// <summary>
    /// A thread-safe singleton that marshals actions from background network threads
    /// onto Unity's Main Thread via Unity's frame execution loop.
    /// </summary>
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        // 1. Thread-safe queue holding actions sent from background threads
        private static readonly Queue<Action> ExecutionQueue = new Queue<Action>();

        // 2. Singleton instance tracker
        private static UnityMainThreadDispatcher _instance;

        private void Awake()
        {
            // Enforce a single persistent instance across scene transitions
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            // 3. Process and execute all queued actions on the Main Thread
            lock (ExecutionQueue)
            {
                while (ExecutionQueue.Count > 0)
                {
                    ExecutionQueue.Dequeue()?.Invoke();
                }
            }
        }

        /// <summary>
        /// Public static entry point. Allows any background thread to enqueue work for the main thread.
        /// </summary>
        /// <param name="action">The delegate or lambda expression to execute.</param>
        public static void Enqueue(Action action)
        {
            if (action == null) return;

            lock (ExecutionQueue)
            {
                ExecutionQueue.Enqueue(action);
            }
        }
    }
}