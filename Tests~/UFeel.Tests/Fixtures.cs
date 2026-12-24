using System;
using System.IO;
using System.Text;

namespace UFeel.Tests
{
    /// <summary>Writes the pictures of the other suites. A face is remembered only from pictures that change.</summary>
    internal static class Fixtures
    {
        public static void WriteAFaceUnderAChangingLight()
        {
            string directory = Environment.GetEnvironmentVariable("UFEEL_FIXTURES")!;
            using UFeelProcessor processor = new(UFeelPackageLayout.FromRoot(UFeelPackagePaths.NativeRoot), FrameSource.VideoFile(directory + "/face_%03d.jpg"));
            Check.Equal(UFeelStatus.Ok, processor.UpdateFrame());
            FrameData face = processor.GetFrame()!;
            byte[] bgr = face.Data.ToArray();
            for (int light = 0; light < 7; light++)
            {
                using FileStream file = File.Create(Path.Combine(directory, $"moving_{light:D3}.ppm"));
                file.Write(Encoding.ASCII.GetBytes($"P6 {face.Width} {face.Height} 255\n"));
                for (int pixel = 0; pixel < bgr.Length; pixel += 3)
                {
                    for (int channel = 2; channel >= 0; channel--)
                        file.WriteByte((byte)Math.Min(byte.MaxValue, bgr[pixel + channel] + light));
                }
            }
        }
    }
}
