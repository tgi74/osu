// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Logging;
using osu.Framework.Screens;
using osu.Game.Beatmaps;
using osu.Game.Graphics.UserInterface;
using osu.Game.Rulesets;
using osu.Game.Screens.Play;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.Chat;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osu.Game.Tournament.Player.Screens.Lobby.LobbyComponents;

namespace osu.Game.Tournament.Player.Screens.Lobby
{
    public class LobbyScreen : ScreenWithBeatmapBackground
    {
        private BeatmapManager beatmapManager;
        private RulesetStore rulesetStore;
        private LiveMultiplayerClient client;

        private readonly FillFlowContainer players;
        private readonly LobbyChat chat;
        private MultiplayerPlayerSendingActions player;
        private readonly Bindable<RoomUserState> state;

        public override bool AllowBackButton => false;

        private RoomPreload preloadRequest;

        public LobbyScreen(int roomId, string username = null)
        {
            state = new Bindable<RoomUserState>(new RoomUserState
            {
                RoomId = roomId,
                Status = RoomUserStatus.None,
                Team = 0,
                Username = username
            });

            InternalChildren = new Drawable[]
            {
                new FillFlowContainer
                {
                    Origin = Anchor.Centre,
                    Anchor = Anchor.Centre,
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Children = new Drawable[]
                    {
                        new TextFlowContainer
                        {
                            Origin = Anchor.Centre,
                            Anchor = Anchor.Centre,
                            Text = "Users in the room:",
                            AutoSizeAxes = Axes.Both
                        },
                        players = new FillFlowContainer
                        {
                            Origin = Anchor.Centre,
                            Anchor = Anchor.Centre,
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical
                        },
                        new OsuButton
                        {
                            Origin = Anchor.Centre,
                            Anchor = Anchor.Centre,
                            Action = toggleReady,
                            Text = "Ready",
                            RelativeSizeAxes = Axes.X,
                            Height = 50
                        }
                    }
                },
                chat = new LobbyChat
                {
                    Origin = Anchor.BottomCentre,
                    Anchor = Anchor.BottomCentre,
                    RelativeSizeAxes = Axes.X,
                    Height = 200,
                    Y = -40
                },
                new FocusedTextBox
                {
                    Origin = Anchor.BottomCentre,
                    Anchor = Anchor.BottomCentre,
                    RelativeSizeAxes = Axes.X,
                    Height = 40,
                    Exit = this.Exit,
                    PlaceholderText = "type your message",
                    OnCommit = postMessage,
                    ReleaseFocusOnCommit = false,
                    HoldFocus = true
                }
            };
        }

        [BackgroundDependencyLoader]
        private void load(LiveMultiplayerClient client, BeatmapManager beatmapManager, RulesetStore rulesetStore)
        {
            this.beatmapManager = beatmapManager;
            this.rulesetStore = rulesetStore;
            this.client = client;

            client.OnPacket += clientOnPacket;
            state.Value.Username = client.Username;
            client.Send(new RoomPresence
            {
                Username = client.Username,
                RoomId = state.Value.RoomId,
                Presence = true
            });

            beatmapManager.ItemAdded += beatmapManagerOnItemAdded;

            updateState();
        }

        private void beatmapManagerOnItemAdded(BeatmapSetInfo info)
        {
            Schedule(() =>
            {
                Logger.LogPrint("Imported a new beatmap, checking for preload state...");
                if (state.Value.Status.HasFlag(RoomUserStatus.Preloaded))
                    return;

                if (preloadRequest.BeatmapHash == null ? switchFromId(preloadRequest.BeatmapId) : switchFromHash(preloadRequest.BeatmapHash))
                    preload();
            });
        }

        private void postMessage(TextBox sender, bool newtext)
        {
            client.Send(new ChatMessage
            {
                Message = sender.Text,
                Username = client.Username
            });
            sender.Text = "";
        }

        private void clientOnPacket(object sender, object packet)
        {
            Schedule(() =>
            {
                switch (packet)
                {
                    case RoomUserState userState:
                        Console.WriteLine($"Updating {userState}");
                        if (userState.Username == state.Value.Username)
                            state.Value = userState;

                        var existing = getLobbyUserFromUsername(userState.Username);
                        if (existing == null)
                            players.Add(new DrawableLobbyUser(userState));
                        else
                            existing.User.Value = userState;
                        break;

                    case ChatMessage msg:
                        Console.WriteLine($"Received message {msg.Username}>{msg.Message}");
                        string color = "#4287f5";
                        var lobbyUser = getLobbyUserFromUsername(msg.Username);
                        if (lobbyUser != null)
                            color = lobbyUser.User.Value.Team == 0 ? "#FF0000" : "#00FFFF";
                        chat.SendMessage(msg.Username, color, msg.Message);
                        break;

                    case RoomPreload load:
                        Console.WriteLine("Preloading a new play");
                        abort();
                        Ruleset.Value = rulesetStore.GetRuleset(load.Ruleset);
                        Mods.Value = Ruleset.Value.CreateInstance().GetAllMods().Where(m => load.Mods.Contains(m.Name)).ToList();

                        if (load.BeatmapHash != null)
                        {
                            if (switchFromHash(load.BeatmapHash))
                                preload();
                            else
                                tryDownload(load);
                        }
                        else
                        {
                            if (switchFromId(load.BeatmapId))
                                preload();
                            else
                                tryDownload(load);
                        }

                        break;

                    case RoomStart _:
                        Console.WriteLine("Starting the room");
                        start();
                        break;

                    case RoomPresence presence:
                        if (!presence.Presence)
                            players.Remove(getLobbyUserFromUsername(presence.Username));
                        break;
                }
            });
        }

        public override void OnResuming(IScreen last)
        {
            base.OnResuming(last);

            state.Value.Status = RoomUserStatus.None;
            updateState();

            Beatmap.Value.Track.Start();
            if (Beatmap.Value.Track.CurrentTime == Beatmap.Value.Track.Length)
                Beatmap.Value.Track.Restart();
        }

        private void abort()
        {
            player?.Exit();
            player?.Dispose();
            state.Value.Status = RoomUserStatus.None;
            updateState();

            Beatmap.Value.Track.Looping = false;
            Ruleset.Disabled = false;
            Mods.Disabled = false;
            Beatmap.Disabled = false;
        }

        private void preload()
        {
            LoadComponentAsync(player = new MultiplayerPlayerSendingActions(), _ =>
            {
                state.Value.Status |= RoomUserStatus.Preloaded;
                updateState();
            });
            Beatmap.Value.Track.Looping = true;
            Beatmap.Value.Track.Start();

            Background.Beatmap = Beatmap.Value;

            Ruleset.Disabled = true;
            Mods.Disabled = true;
            Beatmap.Disabled = true;
        }

        private void tryDownload(RoomPreload load)
        {
            preloadRequest = load;

            if (load.BeatmapSetId != 0)
                beatmapManager.Download(new BeatmapSetInfo
                {
                    OnlineBeatmapSetID = load.BeatmapSetId,
                    Metadata = new BeatmapMetadata
                    {
                        Title = load.BeatmapDisplay
                    }
                }, true);
            else if (load.BeatmapId != 0)
                (Game as OsuGame)?.ShowBeatmap(load.BeatmapId);
            else
                chat.SendMessageAsSystem($"Could not identify a way to download the given beatmap{(load.BeatmapDisplay != null ? $" ({load.BeatmapDisplay})" : "")}...");
        }

        private void start()
        {
            Beatmap.Value.Track.Looping = false;
            this.Push(player);
            state.Value.Status = RoomUserStatus.Playing;
            updateState();
        }

        private void updateState()
        {
            client.Send(state.Value);
        }

        private void toggleReady()
        {
            state.Value.Status ^= RoomUserStatus.Ready;
            updateState();
        }

        private bool switchFromHash(string hash)
        {
            var queriedBeatmap = beatmapManager.QueryBeatmap(q => q.Hash == hash);
            if (queriedBeatmap == null)
                return false;

            Beatmap.Value = beatmapManager.GetWorkingBeatmap(queriedBeatmap, Beatmap.Value);
            return true;
        }

        private bool switchFromId(int onlineBeatmapId)
        {
            var queriedBeatmap = beatmapManager.QueryBeatmap(q => q.OnlineBeatmapID == onlineBeatmapId);
            if (queriedBeatmap == null)
                return false;

            Beatmap.Value = beatmapManager.GetWorkingBeatmap(queriedBeatmap, Beatmap.Value);
            return true;
        }

        private DrawableLobbyUser getLobbyUserFromUsername(string username) => players.Children.OfType<DrawableLobbyUser>().FirstOrDefault(u => u.User.Value.Username == username);

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            client.OnPacket -= clientOnPacket;
        }

        public override bool OnExiting(IScreen next)
        {
            client.Send(new RoomPresence
            {
                Username = client.Username,
                RoomId = state.Value.RoomId,
                Presence = false
            });
            abort();

            return base.OnExiting(next);
        }
    }
}
