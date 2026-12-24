#nullable enable

using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class HeartRate
        {
            private const string PairingCodeKey = "UFeel.WatchPairingCode";

            private static string? pairingCode;
            private static float calmestVariability;

            public static HeartRateResult Result => Read(DetectionType.HeartRate).HeartRate;

            /// <summary>Gets the code to enter in the watch app. Packets without it are ignored.</summary>
            public static string PairingCode => pairingCode ??= LoadPairingCode();

            /// <summary>Gets the beats per minute, or 0 without a valid reading.</summary>
            public static uint Current
            {
                get
                {
                    HeartRateResult result = Result;
                    return result.IsValid ? result.Bpm : 0;
                }
            }

            /// <summary>Draws and saves a new code, for example after a public demo. The watch app needs it.</summary>
            public static string RenewPairingCode()
            {
                string code = NewPairingCode();
                pairingCode = code;
                session?.ExecuteAsync(processor => processor.SetHeartRatePairingCode(code)).ContinueWith(
                    task => Debug.LogException(task.Exception),
                    TaskContinuationOptions.OnlyOnFaulted);
                return code;
            }

            private static string LoadPairingCode()
            {
                string code = PlayerPrefs.GetString(PairingCodeKey, string.Empty);
                return code.Length == 4 && code.All(digit => digit is >= '0' and <= '9') ? code : NewPairingCode();
            }

            private static string NewPairingCode()
            {
                string code = UnityEngine.Random.Range(1000, 10000).ToString(System.Globalization.CultureInfo.InvariantCulture);
                PlayerPrefs.SetString(PairingCodeKey, code);
                PlayerPrefs.Save();
                return code;
            }

            /// <summary>Gets the RMSSD of the last minute's RR intervals in milliseconds, null without a Bluetooth source.</summary>
            public static float? Variability => Result.VariabilityMilliseconds;

            /// <summary>
            /// Gets the stress estimate (0..1): how far the variability fell below the highest one of this run.
            /// Null without a Bluetooth source.
            /// </summary>
            public static float? Stress
            {
                get
                {
                    if (Variability is not float current || current <= 0f)
                        return null;

                    calmestVariability = Math.Max(calmestVariability, current);
                    return Math.Clamp(1f - (current / calmestVariability), 0f, 1f);
                }
            }

            public static RuleKey TriggerActionOnHeartRate(int rate, Action action, bool onlyOnce, int tolerance = 0)
            {
                return AddRule(
                    () =>
                    {
                        HeartRateResult result = Result;
                        return result.IsValid && Math.Abs(result.Bpm - rate) <= tolerance;
                    },
                    action,
                    onlyOnce);
            }

            public static RuleKey TriggerActionOnHeartRateOnce(int rate, Action action, int tolerance = 0)
            {
                return TriggerActionOnHeartRate(rate, action, true, tolerance);
            }

            public static RuleKey TriggerActionOnHeartRateContinuous(int rate, Action action, int tolerance = 0)
            {
                return TriggerActionOnHeartRate(rate, action, false, tolerance);
            }
        }
    }
}
