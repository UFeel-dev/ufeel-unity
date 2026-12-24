using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;

namespace UFeel.Tests
{
    internal static class Program
    {
        private static int failed;

        public static int Main(string[] arguments)
        {
            string suite = arguments[0];
            Application.streamingAssetsPath = Environment.GetEnvironmentVariable("UFEEL_STREAMING_ASSETS")!;
            NativeLibrary.SetDllImportResolver(
                typeof(UFeelAPI).Assembly,
                (_, _, _) => NativeLibrary.Load(UFeelPackagePaths.NativeRoot + "/libufeel_wrapper.so"));
            if (suite is nameof(DamagedPreferences) or nameof(BrokenVideo))
                PlayerPrefs.SetInt("UFeel.Consent", 1);

            if (suite == nameof(DamagedPreferences))
            {
                PlayerPrefs.SetString("UFeel.WatchPairingCode", "4:21");
                PlayerPrefs.SetInt("UFeel.SpeechLanguage", 57);
                PlayerPrefs.SetString("UFeel.Microphone", "unplugged");
            }

            Player.Run(() => RunSuite(typeof(Program).Assembly.GetType($"UFeel.Tests.{suite}", throwOnError: true)!));
            return failed == 0 ? 0 : 1;
        }

        private static async Task RunSuite(Type suite)
        {
            MethodInfo[] tests = suite.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            foreach (MethodInfo test in tests)
            {
                Stopwatch watch = Stopwatch.StartNew();
                try
                {
                    if (test.Invoke(null, null) is Task running)
                        await running.WaitAsync(TimeSpan.FromSeconds(60));

                    Console.WriteLine($"[pass] {suite.Name}.{test.Name} ({watch.ElapsedMilliseconds} ms)");
                }
                catch (Exception exception)
                {
                    failed++;
                    Exception cause = (exception as TargetInvocationException)?.InnerException ?? exception;
                    Console.WriteLine($"[FAIL] {suite.Name}.{test.Name}: {cause}");
                }
            }

            Console.WriteLine($"{suite.Name}: {tests.Length - failed} passed, {failed} failed");
        }
    }
}
