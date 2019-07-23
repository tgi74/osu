// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics.Sprites;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osuTK.Graphics;

namespace osu.Game.Tournament.Player.Screens.Lobby.LobbyComponents
{
    public class DrawableLobbyUser : CompositeDrawable
    {
        public Bindable<RoomUserState> User;

        private OsuSpriteText usernameText;
        private Box background;

        public DrawableLobbyUser(RoomUserState state)
        {
            Masking = true;
            CornerRadius = 10;
            Width = 100;
            Height = 50;
            User = new Bindable<RoomUserState>(state);
            User.ValueChanged += userOnValueChanged;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren = new Drawable[]
            {
                background = new Box
                {
                    RelativeSizeAxes = Axes.Both
                },
                usernameText = new OsuSpriteText
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Text = User.Value.Username,
                    Font = FontUsage.Default.With(size: 20)
                }
            };

            User.TriggerChange();
        }

        private void userOnValueChanged(ValueChangedEvent<RoomUserState> bindable)
        {
            if (bindable.NewValue.Status.HasFlag(RoomUserStatus.Playing))
                background.FadeColour(Color4.Aqua, 0.1);
            else if (bindable.NewValue.Status.HasFlag(RoomUserStatus.Ready))
                background.FadeColour(Color4.Green, 0.1);
            else if (bindable.NewValue.Status.HasFlag(RoomUserStatus.Preloaded))
                background.FadeColour(Color4.Orange, 0.1);
            else
                background.FadeColour(Color4.Gray, 0.1);

            if (bindable.NewValue.Team == -1)
                usernameText.FadeColour(Color4.Purple, 0.1);
            else
                usernameText.FadeColour(bindable.NewValue.Team == 0 ? Color4.Red : Color4.Blue, 0.1);
        }
    }
}
