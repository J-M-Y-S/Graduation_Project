namespace InstrumentAnimation.Guidance
{
    // Only observations belong here. The guide never drives the instrument.
    public enum GuideStep
    {
        Move = 1, Approach, Raise, Fill, SetTemperature, Heat, OpenScreen,
        Speed, Schedule, Review, Drawer, Take, Place, Lower, Start,
        Observe, Stop, Clean, Summary
    }

    public sealed class GuideState
    {
        public bool Moved, Near, Raised, Down, TargetValid, Warm, Panel, SpeedValid;
        public bool Holding, DrawerOpen, Running, SamplesDone, ScreenOpened;
        public int Filled, Loaded, MissingSchedule;
        public bool Finished { get; private set; }
        bool wasRunning, cleaned;

        // Track transitions even when the HUD is hidden. AllSamplesDone alone
        // remains true after a run and is also true for an empty schedule.
        public void TrackRun()
        {
            if (Running) ResetReview();
            else if (wasRunning) Finished = true;
            wasRunning = Running;
            if (!Finished) return;
            if (Filled == 0 && Raised) cleaned = true;
            if (cleaned && Filled > 0) ResetReview();
        }

        public void ResetReview()
        {
            Finished = cleaned = false;
        }

        public GuideStep Next()
        {
            if (Running) return SamplesDone ? GuideStep.Stop : GuideStep.Observe;
            if (Finished) return cleaned ? GuideStep.Summary : GuideStep.Clean;

            if (Filled == 0 && !Panel && !Holding)
            {
                // 出生点可能已经靠近仪器，仍需先完成首次移动提示。
                if (!Moved) return GuideStep.Move;
                // 靠近出生点不能代替实际打开屏幕，避免第二步被距离判定跳过。
                if (!Near || !ScreenOpened) return GuideStep.Approach;
            }
            if (Loaded < 4 && !Raised) return GuideStep.Raise;
            if (Filled < 4) return GuideStep.Fill;
            if (!TargetValid) return GuideStep.SetTemperature;
            if (!Warm) return GuideStep.Heat;
            if (!Panel && (!SpeedValid || MissingSchedule >= 0)) return GuideStep.OpenScreen;
            if (!SpeedValid) return GuideStep.Speed;
            if (MissingSchedule >= 0) return GuideStep.Schedule;
            if (Loaded < 4)
            {
                if (Panel) return GuideStep.Review;
                if (Holding) return GuideStep.Place;
                return DrawerOpen ? GuideStep.Take : GuideStep.Drawer;
            }
            return Down ? GuideStep.Start : GuideStep.Lower;
        }
    }
}
