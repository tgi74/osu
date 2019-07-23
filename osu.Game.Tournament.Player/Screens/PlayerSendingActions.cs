// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.SpectateData;

namespace osu.Game.Tournament.Player.Screens
{
    public class PlayerSendingActions : Game.Screens.Play.Player, IKeyBindingHandler
    {
        private const double bundle_time_distance = 500;
        private LiveMultiplayerClient client;

        private SpectateBundle bundle = new SpectateBundle();

        [BackgroundDependencyLoader]
        private void load(LiveMultiplayerClient client)
        {
            this.client = client;
            client.Send(new SpectateNewPlay
            {
                BeatmapHash = Beatmap.Value.BeatmapInfo.Hash,
                Mods = Mods.Value,
                RulesetInfo = Ruleset.Value
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            client.Send(bundle);
        }

        protected override void Update()
        {
            base.Update();

            // Can't create a replay with no ruleset, duh!
            if (DrawableRuleset == null)
                return;

            // GameplayClock is not ready yet
            if (GameplayClockContainer?.GameplayClock == null || !GameplayClockContainer.GameplayClock.IsRunning)
                return;

            // We wait enough to create a 60 fps replay (at least)
            if (bundle.EndAt + 16.667f <= GameplayClockContainer.GameplayClock.CurrentTime)
                addFrame();

            // If the bundle isn't empty and has frames from 1 second ago, we send it
            if (bundle.StartAt != -1 && bundle.StartAt + bundle_time_distance < GameplayClockContainer.GameplayClock.CurrentTime)
            {
                client.Send(bundle);
                bundle = new SpectateBundle
                {
                    Score = ScoreProcessor.GetStandardisedScore(),
                    Accuracy = ScoreProcessor.Accuracy.Value,
                    Combo = ScoreProcessor.Combo.Value
                };
            }
        }

        protected override bool OnKeyDown(KeyDownEvent e)
        {
            addFrame();

            return base.OnKeyDown(e);
        }

        protected override bool OnMouseDown(MouseDownEvent e)
        {
            addFrame();

            return base.OnMouseDown(e);
        }

        private void addFrame()
        {
            var frame = DrawableRuleset?.GenerateFrame;
            if (frame != null)
                bundle.Frames.Add(frame);
        }
    }
}
