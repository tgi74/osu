// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using osu.Game.Tournament.Player.Connectors;
using osu.Game.Tournament.Player.Connectors.Packets.Account;
using osu.Game.Tournament.Player.Connectors.Packets.Chat;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osu.Game.Tournament.Player.Connectors.Packets.SpectateData;
using osu.Server.Multiplayer.Accounts;
using osu.Server.Multiplayer.Helpers;
using osu.Server.Multiplayer.Rooms;
using osu.Server.Multiplayer.Users;

namespace osu.Server.Multiplayer.Middlewares
{
    public class ClientWebsocketHandler : WebSocketHandler
    {
        private readonly Random random = new Random();
        private readonly Dictionary<string, RoomPreload> mapPool;

        public ClientWebsocketHandler(WebSocketConnectionManager webSocketConnectionManager)
            : base(webSocketConnectionManager)
        {
            UserManager.Initialize();
            RoomManager.CreateRoom();
            mapPool = JsonConvert.DeserializeObject<Dictionary<string, RoomPreload>>(File.ReadAllText("var/mappool.json"));
        }

        public override async Task OnConnected(WebSocket socket)
        {
            await base.OnConnected(socket);

            var socketId = WebSocketConnectionManager.GetId(socket);
            Console.WriteLine($"New Connection as {socketId}");
        }

        public override async Task OnDisconnected(WebSocket socket)
        {
            var socketId = WebSocketConnectionManager.GetId(socket);
            Console.WriteLine($"Lost Connection from {socketId}");
            var account = ConnectedAccountManager.GetAccountFromSocketId(socketId);

            if (account != null)
            {
                await account.SendPacketToSpectatorsAsync(this, new SpectateUserState
                {
                    Username = account.Username,
                    Spectating = false
                });
                await account.LeaveRoom(this);
                ConnectedAccountManager.DisconnectSocket(socketId);
            }

            await base.OnDisconnected(socket);
        }

        public override async Task ReceiveAsync(WebSocket socket, WebSocketReceiveResult result, byte[] buffer)
        {
            try
            {
                var message = Encoding.ASCII.GetString(buffer, 0, result.Count);
                //Console.WriteLine(message);
                object packet = JsonConvert.DeserializeObject(message, LiveMultiplayerClient.JsonSettings);
                await handlePacket(packet, socket);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        private async Task handlePacket(object packet, WebSocket socket)
        {
            var socketId = WebSocketConnectionManager.GetId(socket);
            var account = ConnectedAccountManager.GetAccountFromSocketId(socketId);
            var room = account == null || account.RoomId == -1 ? null : RoomManager.GetById(account.RoomId);

            if (account == null)
            {
                switch (packet)
                {
                    case AccountLoginRequest request:
                        if (request.Version < LiveMultiplayerClient.NETWORK_VERSION)
                        {
                            await SendPacketAsync(socket, new AccountLoginStatus
                            {
                                Code = AccountLoginCode.OLD
                            });
                            return;
                        }

                        try
                        {
                            if (!UserManager.Login(request.Username, request.Phrase))
                            {
                                await SendPacketAsync(socket, new AccountLoginStatus
                                {
                                    Code = AccountLoginCode.CREDENTIALS
                                });
                                return;
                            }

                            // Kick connected account
                            var dup = WebSocketConnectionManager.GetSocketById(ConnectedAccountManager.GetSocketIdFromUsername(request.Username));
                            if (dup != null)
                                await Disconnect(dup);

                            account = ConnectedAccountManager.LinkSocketToAccount(socketId, request.Username);
                            await SendPacketAsync(socket, new AccountLoginStatus
                            {
                                Code = AccountLoginCode.OK,
                                Message = "Welcome to the Tournament server!",
                                Username = request.Username
                            });
                            Console.WriteLine($"{request.Username} logged in successfully");

                            if (UserManager.HasRank(account.Username, UserRank.Referee))
                            {
                                await account.SwitchToRoom(this, 0);
                                Console.WriteLine("Referee, switching to Room 0");
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(ex);
                            await SendPacketAsync(socket, new AccountLoginStatus
                            {
                                Code = AccountLoginCode.ERROR
                            });
                        }

                        return;
                }

                return;
            }

            switch (packet)
            {
                case SpectateUserState spec:
                    var spectatedAccount = ConnectedAccountManager.GetAccountFromUsername(spec.Username);

                    // Exit spec if the spectated user is not there
                    if (spectatedAccount == null)
                    {
                        spec.Spectating = false;
                        await SendPacketAsync(socket, spec);
                        return;
                    }

                    if (spec.Spectating)
                        spectatedAccount.Spectators.Add(account.Username);
                    else
                        spectatedAccount.Spectators.Remove(account.Username);

                    Console.WriteLine($"{account.Username} changed spectate state on {spec.Username} to {spec.Spectating}");
                    return;

                case SpectateBundle bundle:
                    bundle.Username = account.Username;
                    await account.SendPacketToSpectatorsAsync(this, bundle);
                    // Send score over to room subscribers
                    if (room != null)
                        await room.SendPacketToEveryoneInRoomAsync(this, new RoomUserScore
                        {
                            User = room.GetUserStateByUsername(account.Username),
                            Score = bundle.Score
                        });
                    return;

                case SpectateNewPlay newPlay:
                    Console.WriteLine($"{account.Username} advertised its new play on beatmap {newPlay.BeatmapHash}");

                    newPlay.Username = account.Username;
                    await account.SendPacketToSpectatorsAsync(this, newPlay);
                    return;

                case AccountLoginRequest _:
                    await SendPacketAsync(socket, new AccountLoginStatus
                    {
                        Code = AccountLoginCode.UNKNOWN
                    });
                    return;
            }

            if (room != null)
            {
                switch (packet)
                {
                    case ChatMessage chat:
                        var args = chat.Message.Split(' ');

                        Console.WriteLine($"[{room.Id}] {account.Username}> {chat.Message}");

                        chat.Username = account.Username;
                        await room.SendPacketToEveryoneInRoomAsync(this, chat);

                        if (chat.Message.StartsWith("!roll"))
                            await room.ChatAsBot(this, $"{chat.Username} rolled {random.Next(101)}");

                        if (chat.Message.StartsWith("!map") && UserManager.HasRank(account.Username, UserRank.Referee))
                        {
                            Console.WriteLine($"[{room.Id}] {account.Username} has sent a preload request to the room");

                            if (args.Length > 1 && mapPool.ContainsKey(args[1]))
                            {
                                var map = mapPool[args[1]];
                                await room.ChatAsBot(this, $"Changing beatmap to {map.BeatmapDisplay}");
                                await room.SendPacketToEveryoneInRoomAsync(this, map);
                            }
                        }

                        if (chat.Message.StartsWith("!bid") && UserManager.HasRank(account.Username, UserRank.Referee))
                        {
                            Console.WriteLine($"[{room.Id}] {account.Username} has sent a preload request to the room");
                            var preload = new RoomPreload
                            {
                                Ruleset = "osu",
                                Mods = new string[0]
                            };

                            if (args.Length > 1)
                                preload.BeatmapId = int.Parse(args[1]);
                            if (args.Length > 2)
                                preload.Ruleset = args[2];
                            if (args.Length > 3)
                                preload.Mods = args.ToList().GetRange(3, args.Length - 3).ToArray();

                            await room.ChatAsBot(this, $"Changing beatmap id to {preload.BeatmapId}");
                            await room.SendPacketToEveryoneInRoomAsync(this, preload);
                        }

                        if (chat.Message.StartsWith("!team") && UserManager.HasRank(account.Username, UserRank.Referee))
                        {
                            if (args.Length >= 3)
                            {
                                string username = args[1];
                                short team = short.Parse(args[2]);
                                var state = room.GetUserStateByUsername(username);
                                state.Team = team;
                                room.Update(state);
                                await room.SendPacketToEveryoneInRoomAsync(this, state);
                                Console.WriteLine($"[{room.Id}] {account.Username} has moved {username} to team {team}");
                            }
                        }

                        if (chat.Message.StartsWith("!invite") && UserManager.HasRank(account.Username, UserRank.Referee))
                        {
                            if (args.Length >= 2)
                            {
                                string username = args[1];
                                await ConnectedAccountManager.GetAccountFromUsername(username).SwitchToRoom(this, room.Id);
                                Console.WriteLine($"[{room.Id}] {account.Username} moved {username}");
                            }
                        }

                        if (chat.Message.StartsWith("!start") && UserManager.HasRank(account.Username, UserRank.Referee))
                        {
                            await room.ChatAsBot(this, "Get ready, the match will be starting soon!");
                            await room.SendPacketToPlayersInRoomAsync(this, new RoomStart());
                            Console.WriteLine($"[{room.Id}] {account.Username} has started the room");
                        }

                        return;

                    case RoomPresence presence:
                        Console.WriteLine($"[{room.Id}] {account.Username} has {(presence.Presence ? "joined" : "left")} the room");

                        if (presence.Presence)
                            foreach (var state in room.Players)
                                await SendPacketAsync(socket, state);
                        else
                            await account.LeaveRoom(this);
                        return;

                    case RoomUserState state:
                        Console.WriteLine($"[{room.Id}] {account.Username} has changed status ({state.Status})");
                        var original = room.GetUserStateByUsername(account.Username);
                        original.Status = state.Status;

                        room.Update(original);
                        await room.SendPacketToEveryoneInRoomAsync(this, original);
                        return;
                }
            }
        }

        protected async Task Disconnect(WebSocket socket)
        {
            await OnDisconnected(socket);
        }

        public async Task SendPacketAsync(WebSocket socket, object data)
        {
            await SendMessageAsync(socket, JsonConvert.SerializeObject(data, LiveMultiplayerClient.JsonSettings));
        }

        public WebSocket GetSocketByUsername(string username) => WebSocketConnectionManager.GetSocketById(ConnectedAccountManager.GetSocketIdFromUsername(username));
    }
}
