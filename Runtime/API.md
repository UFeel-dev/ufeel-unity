# API reference

> [<- Back to README](../README.md)

`UFeelAPI` is created before the first scene and lives across scene loads. UFeel works on its own thread, so reading a result never makes the game wait.

A feature only runs while the game reads it, and stops about 2 seconds after the last read. Speech is the exception, it runs between `StartDetection` and `StopDetection`. The camera stays open from the consent until it is withdrawn, but no picture is taken while no camera feature is read.

## Emotion

```csharp
EmotionType? dominant = UFeelAPI.Emotion.Dominant; // null without a face
EmotionResult current = UFeelAPI.Emotion.Current;  // Status, Scores ("happy" = 0.82, ...)
FaceBox? face = current.Face;                      // normalized to the camera frame, null without a face
float happy = current.Probabilities["happy"];      // every emotion's probability for the frame
Affect? affect = current.Affect;                   // Valence and Arousal, null without a face
```

`Valence` goes from -1 (unpleasant) to 1 (pleasant) and `Arousal` from -1 (calm) to 1 (excited). A neutral face stays close to 0 without being exactly 0, so leave a margin around it.

Emotions come from a general model until the player calibrates them. The calibration takes about a minute. The player acts each emotion for a few seconds, and the model, valence and arousal adapt to their face. The saved profile (`~/.local/share/UFeel/emotion-profile-v1.txt`) loads at startup. A profile recorded with another emotion model is ignored. To run a calibration, write a presenter that shows the camera, the emotion to act and the texts it receives:

```csharp
EmotionCalibrationResult result = await UFeelAPI.Emotion.CalibrateAsync(presenter); // IEmotionCalibrationPresenter, saves the profile on success
UFeelAPI.Emotion.CancelCalibration();
bool profileRemoved = await UFeelAPI.Emotion.ResetCalibrationAsync(); // back to the general model, false when the profile could not be deleted
bool calibrated = UFeelAPI.Emotion.IsCalibrated;
bool running = UFeelAPI.Emotion.IsCalibrating;
bool inUse = UFeelAPI.Emotion.IsInUse; // read during the last second
```

While it runs, `Current.Status` is `EmotionStatus.Calibrating` and no emotion is reported. Cancelling or failing keeps the previous calibration. `result.HardestEmotion` names an emotion that was hard to tell apart, so the player can recalibrate with a clearer expression.

## Eye tracking

```csharp
EyeTrackingDirection directions = UFeelAPI.EyeTracking.Directions;
bool left = directions.HasDirection(EyeTrackingDirection.Left);
Vector2 gaze = UFeelAPI.EyeTracking.Gaze;         // -1..1, 1 = right/bottom screen edge
UFeelAPI.EyeTracking.HeadWeight = 1f;             // 0 = eyes only (default), 1 = eyes + head
bool closed = UFeelAPI.EyeTracking.IsBlinking;    // both eyes closed
uint blinks = UFeelAPI.EyeTracking.BlinkCount;    // +1 per blink, compare with the previous value

Vector2 position = UFeelAPI.EyeTracking.Position; // 0..1, origin top-left
```

Blinks and gaze direction work without a calibration, which only makes the direction more precise. The screen position needs one. The saved profile (`~/.local/share/UFeel/eyeTracking-profile-v4.txt`, shared with the ufeel test harnesses) loads at startup. To run a calibration, write a presenter that shows its targets and texts:

```csharp
EyeTrackingCalibrationResult result = await UFeelAPI.EyeTracking.CalibrateAsync(presenter); // IEyeTrackingCalibrationPresenter, saves the profile on success
UFeelAPI.EyeTracking.CancelCalibration();
bool calibrated = UFeelAPI.EyeTracking.IsCalibrated;
bool running = UFeelAPI.EyeTracking.IsCalibrating;
bool inUse = UFeelAPI.EyeTracking.IsInUse; // read during the last second
```

When the player selects a target by looking at it, pass its position. Later estimates around it are corrected toward it until the next calibration. Targets spread over the screen also correct the whole screen.

```csharp
UFeelAPI.EyeTracking.CorrectDrift(target); // 0..1, origin top-left
```

## Hand tracking

```csharp
Hand? hand = UFeelAPI.HandTracking.Primary;          // the hand tracked the longest, null without a hand
Vector2? pointer = UFeelAPI.HandTracking.PointerPosition;    // 0..1, origin top-left, follows the palm
bool pinching = UFeelAPI.HandTracking.IsPinching;    // thumb and index together
Hand? left = UFeelAPI.HandTracking.Find(Handedness.Left);
HandTrackingResult hands = UFeelAPI.HandTracking.Current; // every hand: Landmarks, Gesture, FingerCurl, LastSwipe...
UFeelAPI.HandTracking.MaxHands = 1;                  // 2 by default, 1 is faster
bool inUse = UFeelAPI.HandTracking.IsInUse;          // read during the last second
```

`hand.PinchCount` and `hand.SwipeCount` grow by one each time. Compare them with the previous value, with the same `hand.Id`, to miss none between two frames. `UFeelText.HandPlacement(hand.Feedback)` tells the player how to move a hand that is too close, too far or at an edge of the view.

`SetPointerArea` changes the part of the mirrored camera view that covers the whole screen. A smaller area needs smaller moves:

```csharp
UFeelAPI.HandTracking.SetPointerArea(new FaceBox(0.25f, 0.2f, 0.5f, 0.45f));
```

## Body tracking

```csharp
Body? body = UFeelAPI.BodyTracking.Body;             // the largest body in view, null without one
float? left = body?.LeftArm.Angle;                   // degrees, 0 hanging down, 90 straight out, 180 straight up
float? bend = body?.RightArm.Bend;                   // degrees at the elbow, 0 for a straight arm
BodyPoint? wrist = body?.Landmarks[BodyLandmark.LeftWrist]; // 0..1 on the camera picture
bool inUse = UFeelAPI.BodyTracking.IsInUse;          // read during the last second
```

Left and right are the player's own. Check `Visibility` before using an arm or a landmark that may be out of view. `UFeelText.BodyPlacement(body.Feedback)` tells the player how to move to keep both arms in the picture.

## Face recognition

Remembers the players who ask for it and gives each one their own eye-tracking and emotion calibrations. Off by default.

```csharp
UFeelAPI.FaceRecognition.IsEnabled = true;                    // saved for the next start
uint player = await UFeelAPI.FaceRecognition.RememberAsync(); // the closest face, 0 when cancelled
uint current = UFeelAPI.FaceRecognition.PersonId;             // whose calibrations are used, 0 for the shared ones
UFeelAPI.FaceRecognition.Rename(player, "Zoé");               // NameOf(player) reads it, null without a name
UFeelAPI.FaceRecognition.CanChangePerson = false;             // during a round
await UFeelAPI.FaceRecognition.ForgetAsync(player);           // removes the face, name and calibrations
```

`PersonChanged` is raised when another player is recognized. Ask the player before remembering them, this is biometric data. The face is stored as numbers in `~/.local/share/UFeel/people-v1.txt`, without a picture. Withdrawing the consent removes every player. A photo is recognized like the person, so do not use it as a login.

## Speech to text

```csharp
UFeelAPI.SpeechToText.SetVocabulary(new[] { "ouvre la porte", "allume la lumière" }); // only these phrases, ClearVocabulary() restores dictation
UFeelAPI.SpeechToText.SetClearDelay(TimeSpan.FromSeconds(1)); // how long Current keeps a text (3 s by default)
UFeelAPI.SpeechToText.StartDetection();
string? text = UFeelAPI.SpeechToText.Current; // null while stopped
UFeelAPI.SpeechToText.StopDetection();
```

For commands, read the utterances instead of `Current`. A final one lists its words with their confidence, and `[unk]` marks speech outside the vocabulary:

```csharp
UFeelAPI.SpeechToText.SetEndpointer(new SpeechEndpointer(SpeechEndpointerMode.Fast, 0.25f)); // an utterance ends after 0.25 s of silence
while (UFeelAPI.SpeechToText.TryDequeueUtterance(out SpeechUtterance? utterance)) // each frame
    if (utterance.IsFinal)
        Handle(utterance.Words); // SpeechWord: Text, Confidence, IsUnknown
bool known = await UFeelAPI.SpeechToText.IsWordKnownAsync("porte"); // false: the model cannot recognize it
```

French is used until another language is picked. The package has French, English and German models:

```csharp
bool loaded = await UFeelAPI.SpeechToText.SetLanguageAsync(SpeechLanguage.English); // false when the package has no model for it
SpeechLanguage language = UFeelAPI.SpeechToText.Language;
```

Loading a model takes a few seconds and clears the vocabulary. `UFeelAPI.SpeechToText.LanguageChanged` is raised once it is loaded, so set the vocabulary again there. The choice is saved and restored at startup.

The system default microphone is used until another one is selected:

```csharp
IReadOnlyList<MicrophoneDevice> microphones = await UFeelAPI.SpeechToText.GetMicrophonesAsync();
await UFeelAPI.SpeechToText.SelectMicrophoneAsync(microphones[0].Id); // null: default microphone
string? selected = UFeelAPI.SpeechToText.SelectedMicrophoneId; // null: default microphone
```

`IsDefault` marks the system default microphone. The choice is saved in `PlayerPrefs` and restored at startup. Listing restarts a running detection to rescan the devices. `UFeelAPI.SpeechToText.MicrophonesChanged` is raised when a microphone is plugged, unplugged or becomes the system default. A selected microphone that disappears falls back to the default one until it comes back.

## Camera

```csharp
IReadOnlyList<CameraDevice> cameras = await UFeelAPI.Cameras.GetAsync(); // Id (stable), Name, IsInfrared
await UFeelAPI.Cameras.SelectAsync(cameras[0].Id, highResolution: true); // null: camera 0, true: 1280x720 MJPG
string? selected = UFeelAPI.Cameras.SelectedId;
```

The choice is saved in `PlayerPrefs` and restored at startup. Without a saved choice, an infrared first camera is skipped for the first color one.

## Camera feed

```csharp
UFeelAPI.CameraFeed.IsCapturing = true;
Texture2D? frame = UFeelAPI.CameraFeed.Frame; // null until the first frame, top row first
image.uvRect = new Rect(1f, 1f, -1f, -1f);    // on a RawImage: upright, and mirrored like the hand pointer
```

## Heart rate

```csharp
uint bpm = UFeelAPI.HeartRate.Current; // 0 without a valid reading
HeartRateStatus status = UFeelAPI.HeartRate.Result.Status; // WrongPairingCode when the watch app sends another code
float? rmssd = UFeelAPI.HeartRate.Variability; // ms, Bluetooth straps and watches only
float? stress = UFeelAPI.HeartRate.Stress;     // 0..1: variability drop from the calmest point of the run
```

## Status

```csharp
bool started = UFeelAPI.IsAvailable;         // false before consent or when the library failed to start
string? reason = UFeelAPI.StartError;         // why it failed
UFeelStatus camera = UFeelAPI.FrameStatus;    // CameraUnavailable while unplugged or busy, reopened every second
string? message = UFeelAPI.StatusMessage;     // e.g. "Camera unavailable, reconnecting"
FeatureTiming timing = UFeelAPI.Timing(DetectionType.Emotions); // CapturedAt (Clock timestamp), ProcessingTime
float brightness = UFeelAPI.CameraFeed.Brightness; // 0..1, -1 without a frame, while capturing
var size = UFeelAPI.CameraFeed.FrameSize;          // (Width, Height) the camera delivers, null without a frame, while capturing
string code = UFeelAPI.HeartRate.PairingCode;  // to enter in the watch app, drawn once and saved
UFeelAPI.HeartRate.RenewPairingCode();         // new code, e.g. after a public demo
```

UFeel starts once the player consents, which is saved in `PlayerPrefs`:

```csharp
UFeelAPI.Consent.Give();     // saves it and starts UFeel
UFeelAPI.Consent.Withdraw(); // forgets it and the remembered players, and stops UFeel, false when they could not be removed
```

The calibrations of the player stay in `~/.local/share/UFeel` (`%LOCALAPPDATA%\UFeel` on Windows), shared by every game that uses UFeel. Delete the folder to remove them.

`--ufeel-video PATH` (or `UFEEL_VIDEO=PATH`) plays a looping video instead of the camera: `UFeelAPI.DemoVideo`. It reads MJPEG .avi videos and image sequences (`frame_000.png`). Convert another video with `ffmpeg -i input.mp4 -c:v mjpeg -q:v 3 -an demo.avi`. Native messages go to the game log.

## Performance

UFeel runs on its own thread, and only the features the game reads. When a demanding game drops frames, `Light` mode runs hand tracking, body tracking, eye tracking, emotions and face recognition about half as often.

```csharp
UFeelAPI.Performance = PerformanceMode.Light; // at any time, for example from the graphics settings
UFeelAPI.Performance = PerformanceMode.Full;  // the default
```

Hand, body and eye tracking then update about 15 times per second instead of 30. Smooth a pointer that follows the hand, and expect to miss some quick blinks. Capping the frame rate of the game at the refresh rate of the screen also leaves UFeel more room.

## Version

The package is pinned to one ufeel version, written in `UFEEL_VERSION`. UFeel does not start when the native library is another version, and `UFeelAPI.StartError` says why. The editor logs an error when `UFEEL_VERSION` and the C# adapter differ.

A game pins the ufeel version it is written for before the first scene loads. UFeel then does not start with a package pinned to another version:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
private static void RequireUFeel() => UFeelAPI.RequireVersion("2.4.0");
```

## Rules

Each facade can register condition to action rules, evaluated once per frame on the main thread:

```csharp
RuleKey key = UFeelAPI.Emotion.TriggerActionOnEmotionContinuous(EmotionType.Happy, OnHappy);
UFeelAPI.SpeechToText.TriggerActionOnSpeechOnce("ouvre", OpenDoor); // case-insensitive "contains"
UFeelAPI.HeartRate.TriggerActionOnHeartRateOnce(100, Scare, tolerance: 5);
UFeelAPI.EyeTracking.TriggerActionOnDirectionOnce(EyeTrackingDirection.Left, TurnLeft);
UFeelAPI.HandTracking.TriggerActionOnGestureOnce(HandGesture.ThumbUp, Accept);
UFeelAPI.RemoveRule(key);
```

`*Once` rules are removed after firing. `*Continuous` rules fire every frame while the condition holds.

## Native files

| Path | Role |
| --- | --- |
| `Runtime/Plugins/Linux-x86_64/` | `libufeel_wrapper.so`, `dependencies/` (found through RUNPATH), `models/` and the licenses |
| `Runtime/Plugins/Windows-x86_64/` | `ufeel_wrapper.dll` and the DLLs it loads, `models/` and the licenses |
| `Runtime/Core/` | C# adapter from the ufeel release. Change it in the ufeel repository, not here. |

Linux and Windows player builds get the models and the licenses copied to `StreamingAssets/UFeel`, and Linux players `dependencies/` next to the library. Windows players get the DLLs next to `ufeel_wrapper.dll` as plugins.

For other targets, Unity logs a warning that names the build target and the supported platforms. The build can finish without UFeel.

## Updating the native library

Set the version in `UFEEL_VERSION`, then run `Tools~/update-ufeel.sh` (see the [README](../README.md#update-the-native-library)).
