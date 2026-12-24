using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace UFeel.Tests
{
    /// <summary>A new player, with a video of a face instead of the camera. The tests run in this order.</summary>
    internal static class FirstRun
    {
        public static async Task NothingRunsBeforeTheConsent()
        {
            await Check.Frames(3);

            Check.True(!UFeelAPI.IsAvailable);
            Check.True(!UFeelAPI.Consent.IsGiven);
            Check.Equal(null, UFeelAPI.StartError);
            Check.Equal(false, UFeelAPI.Emotion.Current.FacePresent);
            Check.Equal(null, UFeelAPI.HandTracking.Primary);
            Check.Equal(null, UFeelAPI.HandTracking.PointerPosition);
            Check.Equal(null, UFeelAPI.BodyTracking.Body);
            Check.Equal(null, UFeelAPI.SpeechToText.Current);
            Check.Equal(0U, UFeelAPI.HeartRate.Current);
            Check.Equal(0, UFeelAPI.FaceRecognition.People.Count);
        }

        public static async Task CommandsWithoutUFeelAreHarmless()
        {
            Check.Equal(0, (await UFeelAPI.Cameras.GetAsync()).Count);
            Check.Equal(0, (await UFeelAPI.SpeechToText.GetMicrophonesAsync()).Count);
            Check.True(!await UFeelAPI.Cameras.SelectAsync("camera", true));
            Check.True(!await UFeelAPI.SpeechToText.SelectMicrophoneAsync("microphone"));
            Check.True(!await UFeelAPI.SpeechToText.IsWordKnownAsync("porte"));
            Check.True(!UFeelAPI.SpeechToText.TryDequeueUtterance(out _));
            Check.True(!UFeelAPI.FaceRecognition.Rename(1, "Zoe"));
            UFeelAPI.SpeechToText.StartDetection();
            UFeelAPI.SpeechToText.ClearVocabulary();
            UFeelAPI.EyeTracking.CorrectDrift(new Vector2(0f, 0f));
            UFeelAPI.EyeTracking.CancelCalibration();
            UFeelAPI.Emotion.CancelCalibration();
            UFeelAPI.FaceRecognition.CancelRemembering();

            Check.True(!UFeelAPI.SpeechToText.IsRunning);
            Check.Throws<InvalidOperationException>(() => UFeelAPI.FaceRecognition.RememberAsync());
            Check.Throws<InvalidOperationException>(() => UFeelAPI.EyeTracking.CalibrateAsync(new Presenter()));
            Check.Throws<InvalidOperationException>(() => UFeelAPI.Emotion.CalibrateAsync(new Presenter()));
        }

        public static void AGameWrittenForAnotherVersionDoesNotStart()
        {
            UFeelAPI.RequireVersion("1.0.0");
            UFeelAPI.Consent.Give();

            Check.True(!UFeelAPI.IsAvailable);
            Check.True(UFeelAPI.StartError!.Contains("1.0.0", StringComparison.Ordinal));
            UFeelAPI.Consent.Withdraw();
            UFeelAPI.RequireVersion(NativeVersion.Required);
        }

        public static void TheConsentStartsUFeelAndIsSaved()
        {
            UFeelAPI.HandTracking.MaxHands = 7;
            UFeelAPI.HandTracking.SetPointerArea(new FaceBox(0.25f, 0.2f, 0.5f, 0.45f));
            UFeelAPI.Performance = PerformanceMode.Light;

            UFeelAPI.Consent.Give();

            Check.True(UFeelAPI.IsAvailable);
            Check.Equal(null, UFeelAPI.StartError);
            Check.True(UFeelAPI.Consent.IsGiven);
            Check.Equal(NativeVersion.Required, File.ReadAllText(Environment.GetEnvironmentVariable("UFEEL_PACKAGE")! + "/UFEEL_VERSION").Trim());
            Check.Equal(2, UFeelAPI.HandTracking.MaxHands);
            Check.Equal(PerformanceMode.Light, UFeelAPI.Session!.Scheduler.Mode);
            UFeelAPI.Performance = PerformanceMode.Full;
            Check.Equal(PerformanceMode.Full, UFeelAPI.Session.Scheduler.Mode);
        }

        public static async Task EveryImageFeatureReadsTheFace()
        {
            await Check.Eventually(() => UFeelAPI.Emotion.Dominant != null);
            await Check.Eventually(() => UFeelAPI.EyeTracking.Current.IsTracked);
            await Check.Eventually(() => UFeelAPI.BodyTracking.Body != null);

            Check.True(UFeelAPI.Emotion.Current.Affect != null);
            Check.True(UFeelAPI.Emotion.IsInUse && UFeelAPI.EyeTracking.IsInUse && UFeelAPI.BodyTracking.IsInUse);
            Check.Equal(UFeelStatus.Ok, UFeelAPI.FrameStatus);
            Check.Equal(null, UFeelAPI.StatusMessage);
            foreach (DetectionType feature in new[] { DetectionType.Emotions, DetectionType.EyeTracking, DetectionType.BodyTracking })
                Check.True(UFeelAPI.Timing(feature).ProcessingTime > TimeSpan.Zero, $"{feature} was processed");
        }

        public static async Task AFeatureNobodyReadsStops()
        {
            await Check.Eventually(() => !UFeelAPI.BodyTracking.IsInUse);
            await Task.Delay(1500);
            long stopped = UFeelAPI.Timing(DetectionType.BodyTracking).CapturedAt;
            await Task.Delay(500);

            Check.Equal(stopped, UFeelAPI.Timing(DetectionType.BodyTracking).CapturedAt);
            Check.Equal(UFeelStatus.InvalidFrame, UFeelAPI.FrameStatus);
        }

        public static async Task TheCameraFeedShowsThePictureInItsColors()
        {
            Check.Equal(null, UFeelAPI.CameraFeed.Frame);
            Check.Equal(-1f, UFeelAPI.CameraFeed.Brightness);

            UFeelAPI.CameraFeed.IsCapturing = true;
            await Check.Eventually(() => UFeelAPI.CameraFeed.Frame != null);

            Texture2D frame = UFeelAPI.CameraFeed.Frame!;
            Check.Equal((512, 512), UFeelAPI.CameraFeed.FrameSize);
            Check.True(UFeelAPI.CameraFeed.Brightness is > 0.1f and < 0.9f);
            int orangeSuit = ((400 * frame.width) + 256) * 4;
            Check.True(frame.Bgra[orangeSuit + 2] > frame.Bgra[orangeSuit] + 50, "the orange suit has more red than blue");
            Check.Equal(byte.MaxValue, frame.Bgra[orangeSuit + 3]);
            await Check.Frames(30);
            Check.True(ReferenceEquals(frame, UFeelAPI.CameraFeed.Frame), "the texture is reused");
        }

        public static async Task WithdrawingTheConsentRemovesTheLastPicture()
        {
            Texture2D shown = UFeelAPI.CameraFeed.Frame!;

            UFeelAPI.Consent.Withdraw();
            await Check.Frames(3);

            Check.True(shown.IsDestroyed);
            Check.True(!UFeelAPI.IsAvailable);
            Check.True(!UFeelAPI.Consent.IsGiven);
            Check.True(UFeelAPI.CameraFeed.IsCapturing);
            Check.Equal(null, UFeelAPI.CameraFeed.Frame);
            Check.Equal(null, UFeelAPI.CameraFeed.FrameSize);
            Check.Equal(-1f, UFeelAPI.CameraFeed.Brightness);
            Check.True(!UFeelAPI.Emotion.Current.FacePresent);
        }

        public static async Task ANewConsentStartsUFeelAgain()
        {
            int evaluated = 0;
            RuleKey rule = UFeelAPI.AddRule(() => ++evaluated < 0, () => { }, true);
            UFeelAPI.Consent.Withdraw();
            UFeelAPI.Consent.Give();

            Check.True(UFeelAPI.IsAvailable);
            await Check.Eventually(() => evaluated > 0);
            UFeelAPI.RemoveRule(rule);
            await Check.Eventually(() => UFeelAPI.CameraFeed.Frame != null);
            await Check.Eventually(() => UFeelAPI.Emotion.Dominant != null);
            UFeelAPI.CameraFeed.IsCapturing = false;
        }

        public static async Task TheGazeIsReadInEveryForm()
        {
            await Check.Eventually(() => UFeelAPI.EyeTracking.Current.IsTracked);

            EyeTrackingResult current = UFeelAPI.EyeTracking.Current;
            Check.Equal(current.GazeX, UFeelAPI.EyeTracking.Gaze.x);
            Check.Equal(current.EstimatedY, UFeelAPI.EyeTracking.Position.y);
            Check.Equal(current.BlinkCount, UFeelAPI.EyeTracking.BlinkCount);
            Check.True(!UFeelAPI.EyeTracking.IsBlinking);
        }

        public static void AnInfraredCameraIsAvoidedOnlyWhenItIsTheDefaultOne()
        {
            CameraDevice infrared = new("infrared", "IR camera", isInfrared: true, isDefault: true);
            CameraDevice color = new("color", "Webcam", isInfrared: false);

            Check.Equal("color", UFeelAPI.Cameras.AvoidInfrared(new[] { infrared, color }));
            Check.Equal(null, UFeelAPI.Cameras.AvoidInfrared(new[] { infrared }));
            Check.Equal(null, UFeelAPI.Cameras.AvoidInfrared(new[] { new CameraDevice("first", "Webcam", isInfrared: false, isDefault: true), new CameraDevice("second", "IR camera", isInfrared: true) }));
            Check.Equal(null, UFeelAPI.Cameras.AvoidInfrared(Array.Empty<CameraDevice>()));
        }

        public static async Task RulesRunOnceOrEveryFrame()
        {
            await Check.Eventually(() => UFeelAPI.Emotion.Dominant != null);
            EmotionType shown = UFeelAPI.Emotion.Dominant!.Value;
            int once = 0;
            int always = 0;
            int other = 0;
            UFeelAPI.Emotion.TriggerActionOnEmotionOnce(shown, () => once++);
            RuleKey broken = UFeelAPI.AddRule(() => throw new InvalidOperationException("A broken rule of the test"), () => { }, true);
            RuleKey continuous = UFeelAPI.Emotion.TriggerActionOnEmotionContinuous(shown, () => always++);
            RuleKey never = UFeelAPI.EyeTracking.TriggerActionOnDirectionContinuous(
                EyeTrackingDirection.Left | EyeTrackingDirection.Right, () => other++);

            UFeelAPI.RemoveRule(default);
            await Check.Eventually(() => always > 3);
            UFeelAPI.RemoveRule(broken);
            Check.Equal(1, once);
            Check.Equal(0, other);

            UFeelAPI.RemoveRule(continuous);
            UFeelAPI.RemoveRule(never);
            int stopped = always;
            await Check.Frames(5);
            Check.Equal(stopped, always);
        }

        public static async Task TheWatchNeedsThePairingCode()
        {
            string code = UFeelAPI.HeartRate.PairingCode;
            Check.Equal(4, code.Length);
            string renewed = UFeelAPI.HeartRate.RenewPairingCode();
            Check.Equal(renewed, UFeelAPI.HeartRate.PairingCode);
            Check.Equal(renewed, PlayerPrefs.GetString("UFeel.WatchPairingCode", string.Empty));

            using UdpClient watch = new();
            await Send(watch, "9:150");
            await Send(watch, "150");
            await Task.Delay(300);
            Check.Equal(0U, UFeelAPI.HeartRate.Current);

            int reached = 0;
            int exact = 0;
            UFeelAPI.HeartRate.TriggerActionOnHeartRateOnce(80, () => reached++, tolerance: 5);
            RuleKey resting = UFeelAPI.HeartRate.TriggerActionOnHeartRateContinuous(80, () => exact++);
            await Check.Eventually(() =>
            {
                watch.Send(Packet($"{renewed}:77"), new IPEndPoint(IPAddress.Loopback, 9999));
                return UFeelAPI.HeartRate.Current == 77;
            });
            await Check.Eventually(() => reached == 1);
            Check.Equal(0, exact);
            Check.Equal(null, UFeelAPI.HeartRate.Stress);
            UFeelAPI.RemoveRule(resting);
        }

        public static async Task TheSpeechModelKnowsItsLanguage()
        {
            Check.Equal(SpeechLanguage.French, UFeelAPI.SpeechToText.Language);
            Check.True(await UFeelAPI.SpeechToText.IsWordKnownAsync("porte"));
            Check.True(!await UFeelAPI.SpeechToText.IsWordKnownAsync("xqzzt"));

            int changed = 0;
            void Count() => changed++;
            UFeelAPI.SpeechToText.LanguageChanged += Count;
            Check.True(await UFeelAPI.SpeechToText.SetLanguageAsync(SpeechLanguage.English));
            Check.True(await UFeelAPI.SpeechToText.SetLanguageAsync(SpeechLanguage.English));
            UFeelAPI.SpeechToText.LanguageChanged -= Count;

            Check.Equal(1, changed);
            Check.Equal(SpeechLanguage.English, UFeelAPI.SpeechToText.Language);
            Check.Equal((int)SpeechLanguage.English, PlayerPrefs.GetInt("UFeel.SpeechLanguage", -1));
            Check.True(await UFeelAPI.SpeechToText.IsWordKnownAsync("light"));
        }

        public static async Task SpeechRunsBetweenStartAndStop()
        {
            UFeelAPI.SpeechToText.SetVocabulary(new[] { "turn on the light" });
            UFeelAPI.SpeechToText.SetClearDelay(TimeSpan.FromSeconds(1));
            UFeelAPI.SpeechToText.SetEndpointer(new SpeechEndpointer(SpeechEndpointerMode.Fast, 0.25f));
            UFeelAPI.SpeechToText.StartDetection();
            await Check.Eventually(() => UFeelAPI.SpeechToText.IsRunning);
            Check.True(UFeelAPI.SpeechToText.Current != null);

            UFeelAPI.SpeechToText.StopDetection();
            await Check.Eventually(() => !UFeelAPI.SpeechToText.IsRunning);
            Check.Equal(null, UFeelAPI.SpeechToText.Current);
            Check.Throws<ArgumentNullException>(() => UFeelAPI.SpeechToText.SetVocabulary(null!));
            Check.Throws<ArgumentException>(() => UFeelAPI.SpeechToText.TriggerActionOnSpeechOnce(" ", () => { }));
        }

        public static async Task ACalibrationCanBeCancelled()
        {
            Presenter presenter = new();
            Task<EyeTrackingCalibrationResult> eyes = UFeelAPI.EyeTracking.CalibrateAsync(presenter);
            Check.True(ReferenceEquals(eyes, UFeelAPI.EyeTracking.CalibrateAsync(presenter)));
            await Check.Eventually(() => presenter.IsShown);
            Check.True(UFeelAPI.EyeTracking.IsCalibrating);
            UFeelAPI.EyeTracking.CancelCalibration();
            Check.True((await eyes).Cancelled);
            Check.True(!UFeelAPI.EyeTracking.IsCalibrating && !UFeelAPI.EyeTracking.IsCalibrated && !presenter.IsShown);

            Task<EmotionCalibrationResult> emotions = UFeelAPI.Emotion.CalibrateAsync(presenter);
            await Check.Eventually(() => presenter.IsShown);
            Check.True(UFeelAPI.Emotion.IsCalibrating);
            UFeelAPI.Emotion.CancelCalibration();
            Check.True((await emotions).Cancelled);
            Check.True(!UFeelAPI.Emotion.IsCalibrating && !UFeelAPI.Emotion.IsCalibrated && !presenter.IsShown);
            await UFeelAPI.Emotion.ResetCalibrationAsync();
            Check.True(!UFeelAPI.Emotion.IsCalibrated);
        }

        public static async Task SettingsOutOfRangeAreLimited()
        {
            UFeelAPI.EyeTracking.HeadWeight = 3f;
            Check.Equal(1f, UFeelAPI.EyeTracking.HeadWeight);
            UFeelAPI.EyeTracking.HeadWeight = 0f;
            UFeelAPI.HandTracking.MaxHands = 0;
            Check.Equal(1, UFeelAPI.HandTracking.MaxHands);
            UFeelAPI.HandTracking.MaxHands = 2;
            Check.True(!await UFeelAPI.Cameras.SelectAsync(null, false), "no camera is selected during a demo video");
            Check.True(!UFeelAPI.Cameras.IsHighResolution);
        }

        public static async Task APlayerIsRememberedNamedAndForgotten()
        {
            uint recognized = 0;
            void Recognize(uint person) => recognized = person;
            UFeelAPI.FaceRecognition.PersonChanged += Recognize;
            Check.True(UFeelAPI.FaceRecognition.IsSupported && !UFeelAPI.FaceRecognition.IsEnabled);
            UFeelAPI.FaceRecognition.IsEnabled = true;

            uint player = await UFeelAPI.FaceRecognition.RememberAsync();

            Check.True(player != 0);
            await Check.Eventually(() => UFeelAPI.FaceRecognition.PersonId == player && recognized == player);
            Check.True(UFeelAPI.FaceRecognition.Rename(player, "Zoé"));
            Check.Equal("Zoé", UFeelAPI.FaceRecognition.NameOf(player));
            Check.True(File.Exists(PeopleStore.CreateDefault().Path));

            Check.True(await UFeelAPI.FaceRecognition.ForgetAsync(player));
            Check.Equal(0, UFeelAPI.FaceRecognition.People.Count);
            Check.Equal(null, UFeelAPI.FaceRecognition.NameOf(player));
            UFeelAPI.FaceRecognition.PersonChanged -= Recognize;
        }

        public static async Task WithdrawingTheConsentForgetsThePlayers()
        {
            Check.True(await UFeelAPI.FaceRecognition.RememberAsync() != 0);

            Check.True(UFeelAPI.Consent.Withdraw());

            Check.True(!File.Exists(PeopleStore.CreateDefault().Path));
            Check.True(!UFeelAPI.FaceRecognition.IsEnabled);
            Check.Equal(0, UFeelAPI.FaceRecognition.People.Count);
        }

        public static void PlayersThatCannotBeRemovedAreReported()
        {
            string players = PeopleStore.CreateDefault().Path;
            Directory.CreateDirectory(Path.Combine(players, "blocked"));

            Check.True(!UFeelAPI.Consent.Withdraw());

            Directory.Delete(players, true);
            Check.True(UFeelAPI.Consent.Withdraw());
        }

        public static async Task WithdrawingTheConsentCancelsACalibration()
        {
            UFeelAPI.Consent.Give();
            Presenter presenter = new();
            Task<EyeTrackingCalibrationResult> running = UFeelAPI.EyeTracking.CalibrateAsync(presenter);
            await Check.Eventually(() => presenter.IsShown);

            UFeelAPI.Consent.Withdraw();

            Check.True((await running).Cancelled);
            Check.True(!presenter.IsShown);
        }

        public static void RequiringAnotherVersionStopsUFeel()
        {
            UFeelAPI.Consent.Give();
            Check.True(UFeelAPI.IsAvailable);

            UFeelAPI.RequireVersion("9.9.9");

            Check.True(!UFeelAPI.IsAvailable);
            Check.True(UFeelAPI.StartError!.Contains("9.9.9", StringComparison.Ordinal));
            UFeelAPI.RequireVersion(NativeVersion.Required);
        }

        public static void ASecondComponentRemovesItself()
        {
            GameObject second = new("Second");
            second.AddComponent<UFeelAPI>();

            Check.True(second.IsDestroyed);
        }

        public static void QuittingStopsUFeel()
        {
            UFeelAPI.Consent.Give();
            Check.True(UFeelAPI.IsAvailable);

            Player.Quit();

            Check.True(!UFeelAPI.IsAvailable);
            Check.True(UFeelAPI.Consent.IsGiven);
        }

        private static byte[] Packet(string text) => Encoding.ASCII.GetBytes(text);

        private static async Task Send(UdpClient watch, string text)
        {
            await watch.SendAsync(Packet(text), new IPEndPoint(IPAddress.Loopback, 9999));
        }
    }
}
