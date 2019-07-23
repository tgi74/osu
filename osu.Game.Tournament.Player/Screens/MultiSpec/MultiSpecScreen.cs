// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Screens;
using osu.Game.Graphics.Sprites;
using osu.Game.Screens;
using osu.Game.Screens.Play;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Tournament.Player.Screens.MultiSpec
{
    public class MultiSpecScreen : OsuScreen
    {
        private readonly List<RoomUserState> users = new List<RoomUserState>();
        private readonly FillFlowContainer<ScreenStack> stacks;

        public MultiSpecScreen()
        {
            InternalChild = stacks = new FillFlowContainer<ScreenStack>
            {
                RelativeSizeAxes = Axes.Both
            };
        }

        [BackgroundDependencyLoader]
        private void load(LiveMultiplayerClient client)
        {
            client.OnPacket += clientOnPacket;

            users.Add(new RoomUserState
            {
                RoomId = 0,
                Status = RoomUserStatus.Preloaded,
                Team = 0,
                Username = "BlackShark"
            });
            users.Add(new RoomUserState
            {
                RoomId = 0,
                Status = RoomUserStatus.Preloaded,
                Team = 1,
                Username = "tgi74000"
            });
            users.Add(new RoomUserState
            {
                RoomId = 0,
                Status = RoomUserStatus.Preloaded,
                Team = 0,
                Username = "Gadfour"
            });
            users.Add(new RoomUserState
            {
                RoomId = 0,
                Status = RoomUserStatus.Preloaded,
                Team = 1,
                Username = "Atlas_SD"
            });

            updateStackSize(users.Count);
            updateNames();
        }

        private void clientOnPacket(object sender, object packet)
        {
            switch (packet)
            {
                case RoomUserState state:
                    var current = users.FirstOrDefault(s => s.Username == state.Username);

                    if (current == null)
                        users.Add(state);

                    if (state.Team == -1 && current != null)
                        users.Remove(current);
                    break;

                case RoomPresence presence:
                    if (!presence.Presence)
                        users.RemoveAll(s => s.Username == presence.Username);
                    break;
            }
        }

        private void updateStackSize(int size)
        {
            var specSize = Vector2.One;
            if (size > 8)
                specSize = new Vector2(0.125f, 0.125f);
            else if (size > 4)
                specSize = new Vector2(0.25f, 0.25f);
            else if (size > 2)
                specSize = new Vector2(0.5f, 0.5f);
            else if (size == 2)
                specSize = new Vector2(0.5f, 1);

            // Remove the overflowing ones
            if (stacks.Count > size)
                foreach (var s in stacks.TakeLast(stacks.Count - size))
                    stacks.Remove(s);
            // Add the missing ones
            for (int i = stacks.Count; i < size; i++)
                stacks.Add(new ScreenStack(new SimplifiedSpectatingScreen())
                {
                    RelativeSizeAxes = Axes.Both
                });
            // Resize all
            foreach (var child in stacks)
                child.Size = specSize;
        }

        private void updateNames()
        {
            foreach (var child in stacks)
                ((SpectatingScreen)child.CurrentScreen).Username = null;

            for (int i = 0; i < stacks.Count; i++)
            {
                var spec = (SimplifiedSpectatingScreen)stacks[i].CurrentScreen;
                var user = users[i];
                spec.Team = user.Team;
                spec.Username = user.Username;
            }
        }

        private class SimplifiedSpectatingScreen : SpectatingScreen
        {
            private int team;

            public int Team
            {
                get => team;
                set
                {
                    var player = (SimplifiedPlayerReceivingActions)Player;
                    if (player != null)
                        player.Team = value;
                    team = value;
                }
            }

            protected override PlayerReceivingActions CreatePlayer() => new SimplifiedPlayerReceivingActions(Username) { Team = Team };

            private class SimplifiedPlayerReceivingActions : PlayerReceivingActions
            {
                private int team;

                public int Team
                {
                    get => team;
                    set
                    {
                        if (team == value)
                            return;

                        team = value;
                        if (text != null)
                            text.Colour = team == 0 ? Color4.Red : Color4.Blue;
                    }
                }

                private OsuSpriteText text;

                public SimplifiedPlayerReceivingActions(string username)
                    : base(username)
                {
                    Masking = true;
                }

                [BackgroundDependencyLoader]
                private void load()
                {
                    AddInternal(text = new OsuSpriteText
                    {
                        Text = Username,
                        Font = FontUsage.Default.With(size: 80),
                        Anchor = Anchor.BottomRight,
                        Origin = Anchor.BottomRight,
                        Colour = team == 0 ? Color4.Red : Color4.Blue
                    });
                }

                protected override void LoadComplete()
                {
                    base.LoadComplete();

                    HUDOverlay.HoldToQuit.Action = null;
                    HUDOverlay.HoldToQuit.LifetimeEnd = -1000;

                    GameplayClockContainer.Remove(GameplayClockContainer.Children.OfType<SkipOverlay>().First());
                    GameplayClockContainer.Remove(GameplayClockContainer.Children.OfType<HotkeyRetryOverlay>().First());
                    GameplayClockContainer.Remove(GameplayClockContainer.Children.OfType<HotkeyExitOverlay>().First());

                    HUDOverlay.PlayerSettingsOverlay.LifetimeEnd = -1000;
                    ScoreProcessor.Combo.ValueChanged += comboOnValueChanged;
                }

                private void comboOnValueChanged(ValueChangedEvent<int> v)
                {
                    if (v.NewValue == 0 && v.OldValue > 20)
                        text.ScaleTo(1.2f, 100).FlashColour(Color4.DarkRed, 1000).Delay(100).ScaleTo(1, 1000, Easing.OutBounce);
                }
            }
        }
    }
}
