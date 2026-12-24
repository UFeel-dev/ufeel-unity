using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace UFeel.Tests
{
    /// <summary>Calls the Unity messages of the package in the order of a Unity player, on one thread.</summary>
    internal static class Player
    {
        private static readonly List<MonoBehaviour> Components = new();
        private static readonly Queue<(SendOrPostCallback Callback, object? State)> Posted = new();
        private static TaskCompletionSource frame = new();

        public static Task NextFrame() => frame.Task;

        public static void Run(Func<Task> play)
        {
            SynchronizationContext.SetSynchronizationContext(new MainThread());
            GameObject.Added += component =>
            {
                Send(component, "Awake");
                if (component.gameObject.IsDestroyed)
                    return;

                Send(component, "OnEnable");
                Components.Add(component);
            };
            foreach (MethodInfo method in typeof(UFeelAPI).GetMethods(BindingFlags.NonPublic | BindingFlags.Static))
            {
                if (method.IsDefined(typeof(RuntimeInitializeOnLoadMethodAttribute)))
                    method.Invoke(null, null);
            }

            Stopwatch clock = Stopwatch.StartNew();
            Task playing = play();
            while (!playing.IsCompleted)
            {
                Time.frameCount++;
                Time.unscaledTime = (float)clock.Elapsed.TotalSeconds;
                foreach (MonoBehaviour component in Components)
                    Send(component, "Update");

                TaskCompletionSource passed = frame;
                frame = new TaskCompletionSource();
                passed.SetResult();
                RunPosted();
                Thread.Sleep(5);
            }

            playing.GetAwaiter().GetResult();
        }

        public static void Quit()
        {
            foreach (MonoBehaviour component in Components)
                Send(component, "OnApplicationQuit");

            foreach (MonoBehaviour component in Components)
                Send(component, "OnDestroy");
        }

        private static void Send(MonoBehaviour component, string message)
        {
            component.GetType().GetMethod(message, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(component, null);
        }

        private static void RunPosted()
        {
            while (true)
            {
                (SendOrPostCallback Callback, object? State) next;
                lock (Posted)
                {
                    if (!Posted.TryDequeue(out next))
                        return;
                }

                next.Callback(next.State);
            }
        }

        private sealed class MainThread : SynchronizationContext
        {
            public override void Post(SendOrPostCallback d, object? state)
            {
                lock (Posted)
                    Posted.Enqueue((d, state));
            }
        }
    }
}
