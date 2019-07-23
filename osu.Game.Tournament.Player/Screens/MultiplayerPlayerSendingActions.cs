// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Screens;
using osu.Game.Graphics.UserInterface;
using osu.Game.Screens.Play;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Tournament.Player.Screens
{
    public class MultiplayerPlayerSendingActions : PlayerSendingActions
    {
        protected override bool StopPlayingWhenFailed => false;
        private readonly List<RoomUserScore> scores = new List<RoomUserScore>();
        private ScoreCounter redScore;
        private ScoreCounter blueScore;

        [BackgroundDependencyLoader]
        private void load(LiveMultiplayerClient client)
        {
            AddInternal(redScore = new ScoreCounter
            {
                Colour = Color4.Red,
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                TextSize = 40
            });
            AddInternal(blueScore = new ScoreCounter
            {
                Colour = Color4.Blue,
                Anchor = Anchor.TopRight,
                Origin = Anchor.TopRight,
                TextSize = 40
            });

            client.OnPacket += clientOnPacket;
        }

        private void clientOnPacket(object sender, object packet)
        {
            switch (packet)
            {
                case RoomUserScore score:
                    var toUpdate = scores.FirstOrDefault(s => s.User.Username == score.User.Username);

                    if (toUpdate != null)
                    {
                        toUpdate.User = score.User;
                        toUpdate.Score = score.Score;
                    }
                    else
                        scores.Add(score);

                    updateScores();
                    break;
            }
        }

        private void updateScores()
        {
            var teamScore = new Dictionary<int, double> { { 0, 0 }, { 1, 0 } };

            foreach (var score in scores)
                if (teamScore.ContainsKey(score.User.Team))
                    teamScore[score.User.Team] += score.Score;

            redScore.Current.Value = (int)teamScore[0];
            blueScore.Current.Value = (int)teamScore[1];

            if (teamScore[0] == teamScore[1])
            {
                redScore.Scale = blueScore.Scale = new Vector2(0.8f);
                return;
            }

            redScore.Scale = new Vector2(teamScore[0] > teamScore[1] ? 1 : 0.8f);
            blueScore.Scale = new Vector2(teamScore[0] > teamScore[1] ? 0.8f : 1);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            HUDOverlay.HoldToQuit.Action = null;
            HUDOverlay.HoldToQuit.LifetimeEnd = -1000;

            GameplayClockContainer.Remove(GameplayClockContainer.Children.OfType<SkipOverlay>().First());
            GameplayClockContainer.Remove(GameplayClockContainer.Children.OfType<HotkeyRetryOverlay>().First());
            GameplayClockContainer.Remove(GameplayClockContainer.Children.OfType<HotkeyExitOverlay>().First());
        }

        public override bool OnExiting(IScreen next) => ValidForResume || base.OnExiting(next);
    }
}
