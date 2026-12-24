namespace UFeel.Tests
{
    internal sealed class Presenter : IEyeTrackingCalibrationPresenter, IEmotionCalibrationPresenter
    {
        public bool IsShown { get; private set; }

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;

        public void ShowTarget(float x, float y)
        {
        }

        public void ShowEmotion(EmotionType emotion)
        {
        }

        public void ShowProgress(float fraction)
        {
        }

        public void ShowInstruction(string text)
        {
        }

        public void ShowStatus(string text)
        {
        }
    }
}
