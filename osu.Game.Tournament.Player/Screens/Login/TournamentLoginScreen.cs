// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Screens;
using osu.Game.Graphics.UserInterface;
using osu.Game.Screens;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.Account;

namespace osu.Game.Tournament.Player.Screens.Login
{
    public class TournamentLoginScreen : OsuScreen
    {
        private LiveMultiplayerClient client;
        private readonly TextFlowContainer statusText;
        private readonly OsuTextBox loginBox;
        private readonly OsuTextBox phraseBox;
        private readonly Button okButton;

        public TournamentLoginScreen()
        {
            InternalChild = new FillFlowContainer
            {
                Origin = Anchor.Centre,
                Anchor = Anchor.Centre,
                AutoSizeAxes = Axes.Both,
                Direction = FillDirection.Vertical,
                Children = new Drawable[]
                {
                    new TextFlowContainer
                    {
                        Text = "Please enter your osu! username:",
                        AutoSizeAxes = Axes.Both
                    },
                    loginBox = new OsuTextBox
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 40
                    },
                    new TextFlowContainer
                    {
                        Text = "Please enter the pass phrase you received from the tournament staff:",
                        AutoSizeAxes = Axes.Both
                    },
                    phraseBox = new OsuPasswordTextBox
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 40
                    },
                    statusText = new TextFlowContainer
                    {
                        AutoSizeAxes = Axes.Both
                    },
                    okButton = new OsuButton
                    {
                        RelativeSizeAxes = Axes.X,
                        Text = "Connect",
                        Action = login
                    }
                }
            };
        }

        [BackgroundDependencyLoader]
        private void load(LiveMultiplayerClient client)
        {
            this.client = client;
            if (!client.IsConnected)
                client.Reconnect();
            client.OnPacket += clientOnPacket;
        }

        private void clientOnPacket(object sender, object packet)
        {
            if (!(packet is AccountLoginStatus status))
                return;

            Schedule(() =>
            {
                switch (status.Code)
                {
                    case AccountLoginCode.CREDENTIALS:
                        statusText.Text = "Please verify the entered informations!";
                        break;

                    case AccountLoginCode.OLD:
                        statusText.Text = "Your version is too old! Reach out to the tournament staff for more details!";
                        break;

                    case AccountLoginCode.ERROR:
                        statusText.Text = "Internal server error, Please check a bit later!";
                        break;

                    case AccountLoginCode.UNKNOWN:
                        statusText.Text = "Unknown error, are you already logged-in?";
                        break;

                    case AccountLoginCode.OK:
                        statusText.Text = status.Message;
                        Scheduler.AddDelayed(this.Exit, 1000);
                        return;
                }

                okButton.Enabled.Value = true;
            });
        }

        private void login()
        {
            okButton.Enabled.Value = false;
            client.Username = loginBox.Text;
            client.PassPhrase = phraseBox.Text;
            client.Login();
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            client.OnPacket -= clientOnPacket;
        }
    }
}
