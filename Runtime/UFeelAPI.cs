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
        private static PeopleRecognition? people;
        private static UFeelSnapshot frameSnapshot = UFeelSnapshot.Initial;
        private static int frameSnapshotFrame = -1;
        private static string? startError;
        private static string? requiredVersion;
        private static PerformanceMode performance;

        /// <remarks>Null when the native library failed to start or the player has not consented yet.</remarks>
        public static UFeelSession? Session => session;

        public static bool IsAvailable => session != null;

        /// <summary>Gets or sets how much processor time UFeel takes from the game, at any time.</summary>
        public static PerformanceMode Performance
        {
            get => performance;
            set
            {
                performance = value;
                if (session != null)
                    session.Scheduler.Mode = value;
            }
        }

        /// <summary>Gets why UFeel failed to start, null when it started or has not started yet.</summary>
        public static string? StartError => startError;

        /// <summary>Refuses to run UFeel unless the package is pinned to <paramref name="version"/>, the ufeel version of the host.</summary>
        /// <remarks>Call it before the first scene loads (<see cref="RuntimeInitializeLoadType.SubsystemRegistration"/>), so that UFeel never starts with another version.</remarks>
        /// <param name="version">The exact ufeel version the host is written for, e.g. 2.3.0.</param>
        public static void RequireVersion(string version)
        {
            requiredVersion = version;
            if (VersionMismatch() is not { } mismatch)
                return;

            if (session != null)
                Shutdown();

            Refuse(mismatch);
        }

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
                DetectionType.HandTracking => snapshot.HandTrackingTiming,
                DetectionType.BodyTracking => snapshot.BodyTrackingTiming,
                DetectionType.FaceRecognition => snapshot.FaceRecognitionTiming,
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

            if (VersionMismatch() is { } mismatch)
            {
                Refuse(mismatch);
                return;
            }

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

        private static string? VersionMismatch()
        {
            return requiredVersion == null || requiredVersion == NativeVersion.Required
                ? null
                : $"this game needs UFeel {requiredVersion}, the UFeel package is pinned to {NativeVersion.Required}";
        }

        private static void Refuse(string reason)
        {
            startError = reason;
            Debug.LogError($"UFeel is unavailable: {reason}");
        }

        private static void RequirePinnedNativeLibrary()
        {
            string? native = NativeVersion.Loaded();
            if (native != NativeVersion.Required)
            {
                throw new InvalidOperationException(
                    $"the UFeel native library is version {native ?? "older than 2.0.0"}, the UFeel package is pinned to {NativeVersion.Required}");
            }
        }

        private static void StartSession()
        {
            RequirePinnedNativeLibrary();
            UFeelLog.SetHandler(LogNative);
            FrameSource source = DemoVideo is null ? FrameSource.Camera() : FrameSource.VideoFile(DemoVideo);
            layout = SpeechToText.LayoutFor(UFeelPackagePaths.NativeRoot);
            UFeelProcessor processor = new(layout, source);
            try
            {
                processor.SetHeartRatePairingCode(HeartRate.PairingCode);
                EyeTrackingCalibrationProfileStore eyeTrackingProfiles = EyeTrackingCalibrationProfileStore.CreateDefault();
                EmotionCalibrationProfileStore emotionProfiles = EmotionCalibrationProfileStore.CreateDefault();
                UFeelSession starting = new(processor, frameObserver: FrameCapture);
                starting.Scheduler.Mode = performance;
                PeopleRecognition recognition = new(starting, PeopleStore.CreateDefault(), eyeTrackingProfiles, emotionProfiles);
                FaceRecognition.Start(recognition, processor);
                processor.SetEyeTrackingHeadWeight(EyeTracking.HeadWeight);
                HandTracking.Configure(processor);
                Debug.Log(
                    $"UFeel started (eye-tracking profile: {recognition.EyeTrackingProfile}, {eyeTrackingProfiles.Path}, " +
                    $"emotion profile: {recognition.EmotionProfile}, {emotionProfiles.Path}" +
                    (DemoVideo is null ? ")" : $", demo video: {DemoVideo})"));

                session = starting;
            }
            catch
            {
                FaceRecognition.Stop();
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
                    return NullIfBlank(arguments[i + 1]);

                if (arguments[i].StartsWith("--ufeel-video=", StringComparison.Ordinal))
                    return NullIfBlank(arguments[i].Substring("--ufeel-video=".Length));
            }

            return NullIfBlank(Environment.GetEnvironmentVariable("UFEEL_VIDEO"));
        }

        private static string? NullIfBlank(string? path) => string.IsNullOrWhiteSpace(path) ? null : path;

        private void Update()
        {
            SpeechToText.RaiseMicrophonesChanged();
            CameraFeed.Upload();
            FaceRecognition.Update();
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
            Rules.Clear();
            instance = null;
        }

        private static void Shutdown()
        {
            EyeTracking.CancelCalibration();
            Emotion.CancelCalibration();
            FaceRecognition.Stop();
            UFeelSession? running = session;
            session = null;
            frameSnapshotFrame = -1;

            running?.Dispose();
            CameraFeed.Release();
            if (running != null)
                UFeelLog.SetHandler(null);
        }
    }
}
