using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace UFeel.Tests
{
    internal static class Check
    {
        public static void True(bool condition, [CallerArgumentExpression(nameof(condition))] string text = "")
        {
            if (!condition)
                throw new InvalidOperationException($"Expected: {text}");
        }

        public static void Equal<T>(T expected, T actual, [CallerArgumentExpression(nameof(actual))] string text = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException($"{text} is {actual?.ToString() ?? "null"}, expected {expected?.ToString() ?? "null"}");
        }

        public static void Throws<T>(Action action, [CallerArgumentExpression(nameof(action))] string text = "")
            where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }

            throw new InvalidOperationException($"{text} did not throw {typeof(T).Name}");
        }

        public static async Task Eventually(Func<bool> condition, double seconds = 15, [CallerArgumentExpression(nameof(condition))] string text = "")
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (!condition())
            {
                if (watch.Elapsed.TotalSeconds > seconds)
                    throw new TimeoutException($"Not true after {seconds} s: {text}");

                await Frames(1);
            }
        }

        public static async Task Frames(int count)
        {
            for (int i = 0; i < count; i++)
                await Player.NextFrame();
        }
    }
}
