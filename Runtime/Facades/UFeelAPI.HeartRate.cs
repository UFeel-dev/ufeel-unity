#nullable enable

using System;
using UnityEngine;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class HeartRate
        {
            private const string PairingCodeKey = "UFeel.WatchPairingCode";

            private static string? pairingCode;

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

            private static string LoadPairingCode()
            {
                string code = PlayerPrefs.GetString(PairingCodeKey, string.Empty);
                if (code.Length == 4)
                    return code;

                code = UnityEngine.Random.Range(1000, 10000).ToString(System.Globalization.CultureInfo.InvariantCulture);
                PlayerPrefs.SetString(PairingCodeKey, code);
                PlayerPrefs.Save();
                return code;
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
