// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Input.Events;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Game.Graphics.Containers;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osu.Game.Tournament.Player.Screens;
using osu.Game.Tournament.Player.Screens.Lobby;
using osu.Game.Tournament.Player.Screens.Login;
using osu.Game.Tournament.Player.Screens.MultiSpec;
using osuTK.Input;

namespace osu.Game.Tournament.Player
{
    public class TournamentPlayerGame : OsuGame
    {
        private DependencyContainer dependencies;
        private LiveMultiplayerClient connector;
        private readonly Stream icon;

        public TournamentPlayerGame(Stream icon = null, string[] args = null)
            : base(args)
        {
            this.icon = icon;
        }

        public override void SetHost(GameHost host)
        {
            base.SetHost(host);

            if (!(host.Window is DesktopGameWindow desktopWindow))
                return;

            desktopWindow.CursorState |= CursorState.Hidden;
            desktopWindow.Title = Name;
            if (icon != null)
                desktopWindow.SetIconFromStream(icon);

            desktopWindow.FileDrop += fileDrop;
        }

        private void fileDrop(object sender, FileDropEventArgs e)
        {
            var filePaths = e.FileNames;

            var firstExtension = Path.GetExtension(filePaths.First());

            if (filePaths.Any(f => Path.GetExtension(f) != firstExtension)) return;

            Task.Factory.StartNew(() => Import(filePaths), TaskCreationOptions.LongRunning);
        }

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent) =>
            dependencies = (DependencyContainer)base.CreateChildDependencies(parent);

        [BackgroundDependencyLoader]
        private void load()
        {
            Add(connector = new LiveMultiplayerClient());

            dependencies.CacheAs(this);
            dependencies.Cache(connector);

            connector.OnPacket += connectorOnPacket;
        }

        private void connectorOnPacket(object sender, object packet)
        {
            switch (packet)
            {
                case RoomPresence invite:
                    if (stack.CurrentScreen is LobbyScreen)
                        return;

                    if (!(stack.CurrentScreen is MainMenu || stack.CurrentScreen is Intro))
                        stack.Exit();
                    if (invite.Presence)
                        stack.Push(new LobbyScreen(invite.RoomId, invite.Username));
                    break;
            }
        }

        protected override bool OnKeyDown(KeyDownEvent e)
        {
            switch (e.Key)
            {
                case Key.P:
                    if (e.ControlPressed)
                    {
                        if (!connector.IsConnected)
                        {
                            Logger.LogPrint("Not connected to MP!!! Reconnecting...");
                            connector.Reconnect();
                            return false;
                        }

                        stack.Push(new PlayerSendingActions());
                        return true;
                    }

                    break;

                case Key.S:
                    if (e.ControlPressed)
                    {
                        if (!connector.IsConnected)
                        {
                            Logger.LogPrint("Not connected to MP!!! Reconnecting...");
                            connector.Reconnect();
                            return false;
                        }

                        stack.Push(new PlayerReceivingActions("tgi74000"));
                        return true;
                    }

                    break;

                case Key.B:
                    if (e.ControlPressed)
                    {
                        if (!connector.IsConnected)
                        {
                            Logger.LogPrint("Not connected to MP!!! Reconnecting...");
                            connector.Reconnect();
                            return false;
                        }

                        stack.Push(new SpectatingScreen("tgi74000"));
                        return true;
                    }

                    break;

                case Key.L:
                    if (e.ControlPressed)
                    {
                        stack.Push(new TournamentLoginScreen());
                        return true;
                    }

                    break;

                case Key.M:
                    if (e.ControlPressed)
                    {
                        stack.Push(new MultiSpecScreen());
                        return true;
                    }

                    break;
            }

            return base.OnKeyDown(e);
        }

        private ScreenStack stack => Children.OfType<ScalingContainer>().First().Children.OfType<OsuScreenStack>().First();
    }
}
