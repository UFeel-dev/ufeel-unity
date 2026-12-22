#nullable enable

using System;
using System.Threading.Tasks;
using UnityEngine;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class HandTracking
        {
            private const float InUseSeconds = 1.0F;

            private static int maxHands = 2;
            private static FaceBox? pointerArea;

            public static HandTrackingResult Current
            {
                get
                {
                    LastReadTime = Time.unscaledTime;
                    return Read(DetectionType.HandTracking).HandTracking;
                }
            }

            /// <summary>Gets the hand tracked the longest, or null without a hand.</summary>
            public static Hand? Primary => Current.Primary;

            /// <summary>Gets the normalized screen position of the primary hand (0..1, origin top-left), or null without a hand.</summary>
            public static Vector2? PointerPosition => Primary is { } hand ? new Vector2(hand.PointerX, hand.PointerY) : null;

            public static bool IsPinching => Primary is { IsPinching: true };

            /// <summary>Gets or sets how many hands are tracked, 1 or 2 (the default).</summary>
            public static int MaxHands
            {
                get => maxHands;
                set
                {
                    maxHands = Mathf.Clamp(value, 1, 2);
                    Execute(processor => processor.SetHandTrackingMaxHands(maxHands));
                }
            }

            /// <summary>Gets a value indicating whether the hands were read during the last second.</summary>
            public static bool IsInUse => Time.unscaledTime - LastReadTime < InUseSeconds;

            internal static float LastReadTime { get; private set; } = float.NegativeInfinity;

            public static Hand? Find(Handedness handedness) => Current.Find(handedness);

            /// <summary>Sets the part of the mirrored camera view (0..1, origin top-left) that covers the whole screen for the pointer.</summary>
            public static void SetPointerArea(FaceBox area)
            {
                pointerArea = area;
                Execute(processor => processor.SetHandTrackingPointerArea(area));
            }

            public static RuleKey TriggerActionOnGesture(HandGesture gesture, Action action, bool onlyOnce)
            {
                return AddRule(() => Primary?.Gesture == gesture, action, onlyOnce);
            }

            public static RuleKey TriggerActionOnGestureOnce(HandGesture gesture, Action action)
            {
                return TriggerActionOnGesture(gesture, action, true);
            }

            public static RuleKey TriggerActionOnGestureContinuous(HandGesture gesture, Action action)
            {
                return TriggerActionOnGesture(gesture, action, false);
            }

            internal static void Configure(UFeelProcessor processor)
            {
                if ((processor.SupportedFeatures & DetectionType.HandTracking) == 0)
                    return;

                processor.SetHandTrackingMaxHands(maxHands);
                if (pointerArea is { } area)
                    processor.SetHandTrackingPointerArea(area);
            }

            private static void Execute(Action<UFeelProcessor> command)
            {
                session?.ExecuteAsync(command).ContinueWith(
                    task => Debug.LogException(task.Exception),
                    TaskContinuationOptions.OnlyOnFaulted);
            }
        }
    }
}
