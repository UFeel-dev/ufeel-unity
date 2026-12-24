#nullable enable

using UnityEngine;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        /// <summary>UFeel opens no camera or microphone before the player consents.</summary>
        public static class Consent
        {
            private const string PreferenceKey = "UFeel.Consent";

            public static bool IsGiven => PlayerPrefs.GetInt(PreferenceKey, 0) == 1;

            /// <summary>Saves the consent and starts UFeel.</summary>
            public static void Give()
            {
                PlayerPrefs.SetInt(PreferenceKey, 1);
                PlayerPrefs.Save();
                StartUFeel();
            }

            /// <summary>Forgets the consent and the remembered players, and stops UFeel. False when the file of the players could not be removed.</summary>
            public static bool Withdraw()
            {
                PlayerPrefs.DeleteKey(PreferenceKey);
                PlayerPrefs.Save();
                Shutdown();
                return FaceRecognition.Erase();
            }
        }
    }
}
