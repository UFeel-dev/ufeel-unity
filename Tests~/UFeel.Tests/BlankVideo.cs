namespace UFeel.Tests
{
    /// <summary>A new player who passes --ufeel-video without a path.</summary>
    internal static class BlankVideo
    {
        public static void TheCameraIsUsed()
        {
            Check.Equal(null, UFeelAPI.DemoVideo);
        }
    }
}
