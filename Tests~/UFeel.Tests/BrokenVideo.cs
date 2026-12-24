using System;

namespace UFeel.Tests
{
    /// <summary>A returning player with a demo video that cannot be opened.</summary>
    internal static class BrokenVideo
    {
        public static void TheReasonIsReported()
        {
            Check.True(!UFeelAPI.IsAvailable);
            Check.True(UFeelAPI.StartError!.Contains("video", StringComparison.OrdinalIgnoreCase), UFeelAPI.StartError);
            Check.True(UFeelAPI.Consent.IsGiven);
        }
    }
}
