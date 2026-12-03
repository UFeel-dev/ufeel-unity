#nullable enable

using System;
using System.Threading;
using UnityEngine;

namespace UFeel
{
    [DefaultExecutionOrder(-1000)]
    public sealed partial class UFeelAPI : MonoBehaviour
    {
        private static readonly RuleSet Rules = new() { ErrorHandler = Debug.LogException };
        private static readonly UFeelFrameCapture FrameCapture = new();

        private static UFeelAPI? instance;
        private static UFeelSession? session;
        private static UFeelPackageLayout? layout;
        private static EyeTrackingCalibrationProfileStore? eyeTrackingProfiles;
        private static EmotionCalibrationProfileStore? emotionProfiles;
        private static UFeelSnapshot frameSnapshot = UFeelSnapshot.Initial;
        private static int frameSnapshotFrame = -1;
        private static string? startError;

        /// <remarks>Null when the native library failed to start or the player has not consented yet.</remarks>
        public static UFeelSession? Session => session;

        public static bool IsAvailable => session != null;

        /// <summary>Gets why UFeel failed to start, null when it started or has not started yet.</summary>
        public static string? StartError => startError;

        /// <summary>Gets the video played instead of the camera, from <c>--ufeel-video PATH</c> or <c>UFEEL_VIDEO</c>.</summary>
        public static string? DemoVideo { get; } = FindDemoVideo();

        /// <summary>Gets <see cref="UFeelStatus.CameraUnavailable"/> while the camera is unplugged or used by another app.</summary>
        public static UFeelStatus FrameStatus => Snapshot.FrameStatus;

        /// <summary>Gets the session status message, null when the last step succeeded.</summary>
        public static string? StatusMessage => Snapshot.Message;

        public static RuleKey AddRule(Func<bool> condition, Action action, bool onlyOnce)
        {
            return Rules.Add(condition, action, onlyOnce);
        }

        public static void RemoveRule(RuleKey key) => Rules.Remove(key);

        internal static UFeelSnapshot Snapshot
        {
            get
            {
                int frame = Time.frameCount;
                if (frame != frameSnapshotFrame)
                {
                    frameSnapshot = session?.Latest ?? UFeelSnapshot.Initial;
                    frameSnapshotFrame = frame;
                }

                return frameSnapshot;
            }
        }

        public static FeatureTiming Timing(DetectionType feature)
        {
            UFeelSnapshot snapshot = Snapshot;
            return feature switch
            {
                DetectionType.Emotions => snapshot.EmotionsTiming,
                DetectionType.EyeTracking => snapshot.EyeTrackingTiming,
                DetectionType.SpeechToText => snapshot.SpeechToTextTiming,
                DetectionType.HeartRate => snapshot.HeartRateTiming,
                _ => default,
            };
        }

        /// <summary>Also keeps <paramref name="feature"/> running.</summary>
        /// <param name="feature">The feature to read.</param>
        /// <returns>The latest snapshot of the requested feature.</returns>
        internal static UFeelSnapshot Read(DetectionType feature)
        {
            session?.Demand.Request(feature);
            return Snapshot;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance == null)
                new GameObject(nameof(UFeelAPI)).AddComponent<UFeelAPI>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            Begin();
        }

        private void OnEnable()
        {
            if (instance != null)
                return;

            instance = this;
            Begin();
        }

        private static void Begin()
        {
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
#endif
            if (Consent.IsGiven)
                StartUFeel();
        }

        private static void StartUFeel()
        {
            if (session != null || instance == null)
                return;

            try
            {
                startError = null;
                StartSession();
            }
            catch (Exception exception)
            {
                startError = exception.Message;
                Debug.LogError($"UFeel is unavailable: {exception.Message}");
                Debug.LogException(exception);
            }
        }

        private static void StartSession()
        {
            UFeelLog.SetHandler(LogNative);
            FrameSource source = DemoVideo is null ? FrameSource.Camera() : FrameSource.VideoFile(DemoVideo);
            layout = SpeechToText.LayoutFor(UFeelPackagePaths.NativeRoot);
            UFeelProcessor processor = new(layout, source);
            try
            {
                processor.SetHeartRatePairingCode(HeartRate.PairingCode);
                eyeTrackingProfiles = EyeTrackingCalibrationProfileStore.CreateDefault();
                emotionProfiles = EmotionCalibrationProfileStore.CreateDefault();
                ProfileLoadResult eyeTrackingProfile = eyeTrackingProfiles.Load(processor);
                ProfileLoadResult emotionProfile = emotionProfiles.Load(processor);
                EyeTracking.Calibrated = eyeTrackingProfile == ProfileLoadResult.Loaded;
                Emotion.Calibrated = emotionProfile == ProfileLoadResult.Loaded;
                processor.SetEyeTrackingHeadWeight(EyeTracking.HeadWeight);
                Debug.Log(
                    $"UFeel started (eye-tracking profile: {eyeTrackingProfile}, {eyeTrackingProfiles.Path}; " +
                    $"emotion profile: {emotionProfile}, {emotionProfiles.Path}" +
                    (DemoVideo is null ? ")" : $"; demo video: {DemoVideo})"));

                session = new UFeelSession(processor, frameObserver: FrameCapture);
            }
            catch
            {
                processor.Dispose();
                throw;
            }

            SpeechToText.WatchMicrophones(session);
            session.Start();
            SpeechToText.RestoreMicrophone(session);
            Cameras.Restore(session);
        }

        private static void LogNative(UFeelLogLevel level, string message)
        {
            string text = "UFeel: " + message;
            switch (level)
            {
                case UFeelLogLevel.Error:
                    Debug.LogError(text);
                    break;
                case UFeelLogLevel.Warning:
                    Debug.LogWarning(text);
                    break;
                default:
                    Debug.Log(text);
                    break;
            }
        }

        private static string? FindDemoVideo()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; i++)
            {
                if (arguments[i] == "--ufeel-video" && i + 1 < arguments.Length)
                    return arguments[i + 1];

                if (arguments[i].StartsWith("--ufeel-video=", StringComparison.Ordinal))
                    return arguments[i].Substring("--ufeel-video=".Length);
            }

            string? variable = Environment.GetEnvironmentVariable("UFEEL_VIDEO");
            return string.IsNullOrWhiteSpace(variable) ? null : variable;
        }

        private void Update()
        {
            SpeechToText.RaiseMicrophonesChanged();
            CameraFeed.Upload();
            Rules.Evaluate();
        }

        private void OnApplicationQuit() => Shutdown();

        private void OnDestroy()
        {
            if (instance != this)
                return;

#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Shutdown;
#endif
            Shutdown();
            instance = null;
        }

        private static void Shutdown()
        {
            EyeTracking.CancelCalibration();
            Emotion.CancelCalibration();
            UFeelSession? running = session;
            session = null;
            frameSnapshotFrame = -1;
            Rules.Clear();
            CameraFeed.Release();

            running?.Dispose();
            if (running != null)
                UFeelLog.SetHandler(null);
        }
    }
}
