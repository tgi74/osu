// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using osu.Game.Tournament.Player.Connectors.Packets.Chat;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osu.Server.Multiplayer.Middlewares;

namespace osu.Server.Multiplayer.Rooms
{
    public class Room
    {
        public int Id;
        private readonly List<RoomUserState> players = new List<RoomUserState>();

        public RoomUserState[] Players => players.ToArray();

        public Room(int id)
        {
            Id = id;
        }

        public RoomUserState GetUserStateByUsername(string username) => Players.ToList().Find(state => state.Username == username);

        public void Add(RoomUserState state)
        {
            players.Add(state);
        }

        public void Remove(string username)
        {
            players.RemoveAll(s => s.Username == username);
        }

        public void Update(RoomUserState state)
        {
            Remove(state.Username);
            Add(state);
        }

        private async Task sendPacketInRoomAsync(ClientWebsocketHandler handler, IEnumerable<RoomUserState> states, object data)
        {
            foreach (var player in states)
            {
                var socket = handler.GetSocketByUsername(player.Username);

                if (socket == null)
                {
                    Remove(player.Username);
                    Console.WriteLine($"MP Player {player.Username} disconnected while subscribed on it, removing...");
                    continue;
                }

                await handler.SendPacketAsync(socket, data);
            }
        }

        public async Task SendPacketToEveryoneInRoomAsync(ClientWebsocketHandler handler, object data)
            => await sendPacketInRoomAsync(handler, Players, data);

        public async Task SendPacketToPlayersInRoomAsync(ClientWebsocketHandler handler, object data)
            => await sendPacketInRoomAsync(handler, Players.Where(state => state.Team != -1), data);

        public async Task ChatAsBot(ClientWebsocketHandler handler, string message)
        {
            var msg = new ChatMessage
            {
                Username = "Tournament Bot",
                Message = message
            };
            await SendPacketToEveryoneInRoomAsync(handler, msg);
        }
    }
}
