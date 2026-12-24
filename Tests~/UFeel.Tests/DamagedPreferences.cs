using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace UFeel.Tests
{
    /// <summary>A returning player whose saved values are damaged, with a video of a hand. Program writes them.</summary>
    internal static class DamagedPreferences
    {
        public static void UFeelStartsWithTheSavedConsent()
        {
            Check.Equal(null, UFeelAPI.StartError);
            Check.True(UFeelAPI.IsAvailable);
        }

        public static void AnInvalidPairingCodeIsReplaced()
        {
            string code = UFeelAPI.HeartRate.PairingCode;

            Check.True(code.Length == 4 && code.All(char.IsAsciiDigit), $"{code} has 4 digits");
            Check.Equal(code, PlayerPrefs.GetString("UFeel.WatchPairingCode", string.Empty));
        }

        public static void AnUnknownLanguageBecomesFrench()
        {
            Check.Equal(SpeechLanguage.French, UFeelAPI.SpeechToText.Language);
        }

        public static async Task AMissingMicrophoneFallsBackToTheDefaultOne()
        {
            await UFeelAPI.Session!.ExecuteAsync(_ => true);

            Check.Equal(null, UFeelAPI.SpeechToText.SelectedMicrophoneId);
        }

        public static async Task TheHandIsTracked()
        {
            int opened = 0;
            UFeelAPI.HandTracking.TriggerActionOnGestureOnce(HandGesture.OpenPalm, () => opened++);
            await Check.Eventually(() => opened == 1);

            Hand hand = UFeelAPI.HandTracking.Primary!;
            Check.Equal(Handedness.Left, hand.Handedness);
            Check.Equal(hand, UFeelAPI.HandTracking.Find(Handedness.Left));
            Check.Equal(null, UFeelAPI.HandTracking.Find(Handedness.Right));
            Check.Equal(hand.PointerX, UFeelAPI.HandTracking.PointerPosition!.Value.x);
            Check.True(!UFeelAPI.HandTracking.IsPinching && UFeelAPI.HandTracking.IsInUse);
        }
    }
}
