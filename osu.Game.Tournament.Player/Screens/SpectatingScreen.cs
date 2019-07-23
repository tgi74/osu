// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Screens;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Screens;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.SpectateData;

namespace osu.Game.Tournament.Player.Screens
{
    public class SpectatingScreen : OsuScreen
    {
        private LiveMultiplayerClient client;
        private BeatmapManager beatmaps;
        private ScreenStack stack;
        private RulesetStore rulesetStore;

        private string username;

        public string Username
        {
            get => username;
            set
            {
                if (username == value)
                    return;

                if (Username != null)
                    client?.Send(new SpectateUserState
                    {
                        Username = Username,
                        Spectating = false
                    });
                username = value;
                if (value != null)
                    client?.Send(new SpectateUserState
                    {
                        Username = value,
                        Spectating = true
                    });
            }
        }

        public SpectatingScreen(string username = null)
        {
            this.username = username;
        }

        [BackgroundDependencyLoader]
        private void load(LiveMultiplayerClient client, BeatmapManager beatmaps, RulesetStore rulesetStore)
        {
            this.client = client;
            client.OnPacket += clientOnPacket;
            string user = username;
            username = null;
            Username = user;

            this.beatmaps = beatmaps;
            this.rulesetStore = rulesetStore;

            InternalChild = stack = new ScreenStack
            {
                RelativeSizeAxes = Axes.Both
            };
        }

        private void clientOnPacket(object sender, object packet)
        {
            switch (packet)
            {
                case SpectateNewPlay newPlay:
                    if (newPlay.Username != Username)
                        break;

                    Schedule(() =>
                    {
                        quitPlayer();
                        Ruleset.Value = rulesetStore.GetRuleset(newPlay.RulesetInfo.ShortName);
                        Mods.Value = newPlay.Mods;
                        Beatmap.Value = beatmaps.GetWorkingBeatmap(beatmaps.QueryBeatmap(q => q.Hash == newPlay.BeatmapHash), Beatmap.Value);
                        startPlayer();
                    });
                    break;

                case SpectateUserState state:
                    if (state.Username != Username)
                        break;

                    Schedule(this.Exit);
                    break;
            }
        }

        private void quitPlayer()
        {
            if (stack.CurrentScreen != null)
                stack.Exit();
        }

        private void startPlayer()
        {
            stack.Push(CreatePlayer());
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (client != null)
            {
                client.OnPacket -= clientOnPacket;
                Username = null;
            }
        }

        protected virtual PlayerReceivingActions CreatePlayer() => new PlayerReceivingActions(Username);

        public PlayerReceivingActions Player => stack?.CurrentScreen as PlayerReceivingActions;
    }
}
