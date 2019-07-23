// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Logging;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.SpectateData;
using osu.Game.Users;

namespace osu.Game.Tournament.Player.Screens
{
    public class PlayerReceivingActions : ReplayPlayer
    {
        private Score score;
        private LiveMultiplayerClient client;
        private readonly BindableBool buffering = new BindableBool();
        private readonly List<SpectateBundle> bundlesToProcess = new List<SpectateBundle>();

        protected override bool StopPlayingWhenFailed => false;

        public string Username;

        public PlayerReceivingActions(string username = "Player")
            : base(new Score
            {
                ScoreInfo = new ScoreInfo
                {
                    User = new User
                    {
                        Username = username
                    }
                }
            }, false)
        {
            Username = username;
        }

        [BackgroundDependencyLoader]
        private void load(LiveMultiplayerClient client)
        {
            this.client = client;
            client.OnPacket += clientOnPacket;
        }

        private void clientOnPacket(object sender, object packet)
        {
            if (!(packet is SpectateBundle bundle) || bundle.Username != score.ScoreInfo.User.Username)
                return;

            Logger.LogPrint($"Bundle is {1000 / ((bundle.EndAt - bundle.StartAt) / bundle.Frames.Count)}fps");
            bundlesToProcess.Add(bundle);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score = DrawableRuleset?.ReplayScore;
            buffering.ValueChanged += bufferingOnValueChanged;
        }

        private void bufferingOnValueChanged(ValueChangedEvent<bool> e)
        {
            Logger.LogPrint($"Buffering is now {e.NewValue}! We have {remainingFrames} left!");
            if (e.NewValue)
                GameplayClockContainer.Stop();
            else
                GameplayClockContainer.Start();
        }

        protected override void Update()
        {
            updateBufferState();

            base.Update();
        }

        private void updateBufferState()
        {
            // We need a Clock and a score to trigger buffering
            if (GameplayClockContainer?.GameplayClock == null || score == null)
                return;

            // Don't buffer if there are frames left to play
            if (remainingFrames != 0)
            {
                buffering.Value = false;
                return;
            }

            // Buffer if we don't have bundles to add
            if (bundlesToProcess.Count == 0)
            {
                buffering.Value = true;
                return;
            }

            // Add bundles
            addBundleToScore(bundlesToProcess[0]);
            bundlesToProcess.RemoveAt(0);
            // We need to make sure we are good to go
            updateBufferState();
        }

        private void addBundleToScore(SpectateBundle bundle)
        {
            ScoreProcessor.TotalScore.Value = bundle.Score;
            ScoreProcessor.Accuracy.Value = bundle.Accuracy;
            ScoreProcessor.Combo.Value = bundle.Combo;

            score.Replay.Frames.AddRange(bundle.Frames);
        }

        private int remainingFrames => score.Replay.Frames.Count(f => f.Time > GameplayClockContainer.GameplayClock.CurrentTime);

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            client.OnPacket -= clientOnPacket;
        }
    }
}
