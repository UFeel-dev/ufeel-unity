#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class SpeechToText
        {
            private const string MicrophonePreferenceKey = "UFeel.Microphone";
            private const string LanguagePreferenceKey = "UFeel.SpeechLanguage";

            private static int microphonesChanged;
            private static SpeechLanguage? language;

            /// <summary>Raised on the main thread when a microphone was added or removed, or the system default changed.</summary>
            public static event Action? MicrophonesChanged;

            /// <summary>Raised on the main thread once the speech model of the new language is loaded.</summary>
            public static event Action? LanguageChanged;

            /// <summary>Gets the language of the speech model, French unless another one was picked.</summary>
            public static SpeechLanguage Language => language ??= SavedLanguage();

            public static bool IsRunning => session?.IsSpeechToTextEnabled ?? false;

            /// <summary>Gets the current speech-to-text result.</summary>
            /// <remarks>Empty when silent, null while detection is stopped.</remarks>
            public static string? Current => IsRunning ? Snapshot.SpeechToText.Text : null;

            /// <summary>Gets the ID of the currently selected microphone.</summary>
            /// <summary>Null while the default microphone is used.</summary>
            public static string? SelectedMicrophoneId => session?.SelectedMicrophoneId;

            public static void StartDetection() => SetEnabled(true);

            public static void StopDetection() => SetEnabled(false);

            /// <summary>Restricts recognition to these phrases (lowercase words of the speech language). Empty restores free dictation.</summary>
            /// <param name="phrases">The phrases the player may say.</param>
            public static void SetVocabulary(IReadOnlyList<string> phrases)
            {
                if (phrases is null)
                    throw new ArgumentNullException(nameof(phrases));

                string[] copy = new string[phrases.Count];
                for (int i = 0; i < copy.Length; i++)
                    copy[i] = phrases[i];

                session?.ExecuteAsync(p => p.SetSpeechVocabulary(copy)).ContinueWith(task =>
                {
                    if (task.IsFaulted)
                        Debug.LogException(task.Exception);
                    else if (task.IsCompletedSuccessfully && !task.Result)
                        Debug.LogWarning("No speech vocabulary phrase is known by the speech model, the previous vocabulary stays.");
                });
            }

            public static void ClearVocabulary() => SetVocabulary(Array.Empty<string>());

            /// <summary>Sets how long a recognized text stays in <see cref="Current"/> after it was heard (3 s by default).</summary>
            /// <param name="delay">The delay, zero or more.</param>
            public static void SetClearDelay(TimeSpan delay)
            {
                session?.ExecuteAsync(p => p.SetSpeechClearDelay(delay)).ContinueWith(
                    task => Debug.LogException(task.Exception),
                    TaskContinuationOptions.OnlyOnFaulted);
            }

            /// <summary>
            /// Takes the oldest utterance event heard while detection runs: partials while the player speaks, then
            /// one final per <see cref="SpeechUtterance.Id"/>. The 64 latest events are kept.
            /// </summary>
            /// <param name="utterance">The event, null when none is queued.</param>
            /// <returns>True if an event was taken.</returns>
            public static bool TryDequeueUtterance([NotNullWhen(true)] out SpeechUtterance? utterance)
            {
                utterance = null;
                return session != null && session.TryDequeueSpeechUtterance(out utterance);
            }

            public static void ClearUtterances() => session?.ClearSpeechUtterances();

            /// <summary>Sets how fast an utterance ends once the player stops speaking. Kept across language changes.</summary>
            /// <param name="endpointer">The end-of-utterance detection.</param>
            public static void SetEndpointer(SpeechEndpointer endpointer)
            {
                session?.SetSpeechEndpointerAsync(endpointer).ContinueWith(
                    task => Debug.LogException(task.Exception),
                    TaskContinuationOptions.OnlyOnFaulted);
            }

            /// <summary>Whether the speech model of the current language can recognize this lowercase word.</summary>
            /// <param name="word">The word to check.</param>
            /// <returns>False while UFeel is not running.</returns>
            public static Task<bool> IsWordKnownAsync(string word)
            {
                return session?.IsSpeechWordKnownAsync(word) ?? Task.FromResult(false);
            }

            /// <summary>Restarts a running detection to rescan the devices.</summary>
            /// <returns>True if the detection was restarted, false if it was not running.</returns>
            public static Task<IReadOnlyList<MicrophoneDevice>> GetMicrophonesAsync()
            {
                return session?.GetMicrophonesAsync() ??
                    Task.FromResult<IReadOnlyList<MicrophoneDevice>>(Array.Empty<MicrophoneDevice>());
            }

            /// <summary>
            /// Null selects the default microphone. On success, the choice is saved and applied at the next startups.
            /// Call it from the main thread.
            /// </summary>
            /// <param name="id">The microphone ID, or null for the default one.</param>
            /// <returns>True if the microphone was selected, false if it was unavailable.</returns
            public static async Task<bool> SelectMicrophoneAsync(string? id)
            {
                if (session is null || !await session.SelectMicrophoneAsync(id))
                    return false;

                if (string.IsNullOrEmpty(id))
                    PlayerPrefs.DeleteKey(MicrophonePreferenceKey);
                else
                    PlayerPrefs.SetString(MicrophonePreferenceKey, id);

                PlayerPrefs.Save();
                Debug.Log($"Speech microphone: {id ?? "default"}");
                return true;
            }

            /// <summary>
            /// Loads the speech model of the language, which clears the vocabulary. The choice is saved and applied
            /// at the next startups. Call it from the main thread.
            /// </summary>
            /// <param name="value">The new language.</param>
            /// <returns>False when the package has no model for the language or it failed to load.</returns>
            public static async Task<bool> SetLanguageAsync(SpeechLanguage value)
            {
                if (value == Language)
                    return true;

                if (session != null)
                {
                    string? model = layout?.SpeechModelPathFor(value);
                    try
                    {
                        if (model is null || !await session.SetSpeechModelAsync(model))
                        {
                            Debug.LogWarning($"No usable {value} speech model in the UFeel package.");
                            return false;
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        return false;
                    }
                    catch (InvalidOperationException exception)
                    {
                        Debug.LogException(exception);
                        return false;
                    }
                }

                language = value;
                PlayerPrefs.SetInt(LanguagePreferenceKey, (int)value);
                PlayerPrefs.Save();
                Debug.Log($"Speech language: {value}");
                LanguageChanged?.Invoke();
                return true;
            }

            /// <summary>Case-insensitive "contains" match.</summary>
            /// <param name="text">The text to match.</param>
            /// <param name="action">The action to invoke when the match is found.</param>
            /// <param name="onlyOnce">True to invoke the action only once, false to invoke it every frame while the match is found.</param>
            /// <returns>A rule key that can be used to remove the rule.</returns>
            /// <exception cref="ArgumentException">Thrown when the text is null or empty.</exception>
            public static RuleKey TriggerActionOnSpeech(string text, Action action, bool onlyOnce)
            {
                if (string.IsNullOrWhiteSpace(text))
                    throw new ArgumentException("A non-empty text is required.", nameof(text));

                return AddRule(
                    () => Current?.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0,
                    action,
                    onlyOnce);
            }

            public static RuleKey TriggerActionOnSpeechOnce(string text, Action action)
            {
                return TriggerActionOnSpeech(text, action, true);
            }

            public static RuleKey TriggerActionOnSpeechContinuous(string text, Action action)
            {
                return TriggerActionOnSpeech(text, action, false);
            }

            internal static UFeelPackageLayout LayoutFor(string root)
            {
                UFeelPackageLayout saved = UFeelPackageLayout.FromRoot(root, Language);
                if (saved.SpeechModelPath != null || Language == SpeechLanguage.French)
                    return saved;

                Debug.LogWarning($"No {Language} speech model in the UFeel package, using French.");
                language = SpeechLanguage.French;
                return UFeelPackageLayout.FromRoot(root);
            }

            internal static void RestoreMicrophone(UFeelSession running)
            {
                string id = PlayerPrefs.GetString(MicrophonePreferenceKey, string.Empty);
                if (id.Length == 0)
                    return;

                running.SelectMicrophoneAsync(id).ContinueWith(task =>
                {
                    if (task.IsFaulted)
                        Debug.LogException(task.Exception);
                    else if (task.IsCompletedSuccessfully && !task.Result)
                        Debug.LogWarning($"Saved microphone \"{id}\" is unavailable, using the default one.");
                });
            }

            internal static void WatchMicrophones(UFeelSession running)
            {
                running.MicrophonesChanged += () => Interlocked.Exchange(ref microphonesChanged, 1);
            }

            internal static void RaiseMicrophonesChanged()
            {
                if (Interlocked.Exchange(ref microphonesChanged, 0) == 1)
                    MicrophonesChanged?.Invoke();
            }

            private static SpeechLanguage SavedLanguage()
            {
                SpeechLanguage saved = (SpeechLanguage)PlayerPrefs.GetInt(LanguagePreferenceKey, (int)SpeechLanguage.French);
                return Enum.IsDefined(typeof(SpeechLanguage), saved) ? saved : SpeechLanguage.French;
            }

            private static void SetEnabled(bool enabled)
            {
                if (session is null)
                    return;

                session.SetSpeechToTextEnabledAsync(enabled).ContinueWith(
                    task => Debug.LogException(task.Exception),
                    TaskContinuationOptions.OnlyOnFaulted);

                Debug.Log(enabled ? "Speech detection started." : "Speech detection stopped.");
            }
        }
    }
}
