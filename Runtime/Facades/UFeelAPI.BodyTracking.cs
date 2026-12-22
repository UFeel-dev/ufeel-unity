#nullable enable

using UnityEngine;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class BodyTracking
        {
            private const float InUseSeconds = 1.0F;

            public static BodyTrackingResult Current
            {
                get
                {
                    LastReadTime = Time.unscaledTime;
                    return Read(DetectionType.BodyTracking).BodyTracking;
                }
            }

            public static Body? Body => Current.Body;

            /// <summary>Gets a value indicating whether the body was read during the last second.</summary>
            public static bool IsInUse => Time.unscaledTime - LastReadTime < InUseSeconds;

            internal static float LastReadTime { get; private set; } = float.NegativeInfinity;
        }
    }
}
