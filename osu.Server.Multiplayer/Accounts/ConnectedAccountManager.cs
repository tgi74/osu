// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using osu.Game.Tournament.Player.Connectors.Packets.Room;
using osu.Server.Multiplayer.Middlewares;
using osu.Server.Multiplayer.Rooms;
using osu.Server.Multiplayer.Users;

namespace osu.Server.Multiplayer.Accounts
{
    public static class ConnectedAccountManager
    {
        private static readonly ConcurrentDictionary<string, ConnectedAccount> account_sockets = new ConcurrentDictionary<string, ConnectedAccount>();

        public static ConnectedAccount LinkSocketToAccount(string socketId, string username)
        {
            var account = new ConnectedAccount
            {
                Username = username,
                SocketId = socketId
            };
            account_sockets.TryAdd(username, account);
            account_sockets.TryAdd(socketId, account);
            return account;
        }

        public static void DisconnectSocket(string socket)
        {
            var account = account_sockets[socket];
            if (account != null)
                account_sockets.TryRemove(account.Username, out _);
            account_sockets.TryRemove(socket, out _);
        }

        public static string GetSocketIdFromUsername(string username) => account_sockets.ContainsKey(username) ? account_sockets[username].SocketId : null;

        public static ConnectedAccount GetAccountFromSocketId(string socket) => account_sockets.ContainsKey(socket) ? account_sockets[socket] : null;

        public static ConnectedAccount GetAccountFromUsername(string username) => account_sockets.ContainsKey(username) ? account_sockets[username] : null;
    }

    public class ConnectedAccount
    {
        public string Username;
        public string SocketId;
        public int RoomId = -1;
        public List<string> Spectators = new List<string>();

        public async Task SendPacketToSpectatorsAsync(ClientWebsocketHandler handler, object data)
        {
            foreach (var username in Spectators.ToArray())
            {
                var socket = handler.GetSocketByUsername(username);

                if (socket == null)
                {
                    Spectators.Remove(username);
                    Console.WriteLine($"Spectator {username} disconnected while spectating {Username}, removing...");
                    continue;
                }

                await handler.SendPacketAsync(socket, data);
            }
        }

        public async Task SwitchToRoom(ClientWebsocketHandler handler, int roomId)
        {
            var room = RoomManager.GetById(roomId);
            // Not a room, or already in room
            if (room == null || room.GetUserStateByUsername(Username) != null)
                return;

            // Make sure we leave the current room
            await LeaveRoom(handler);

            var userState = new RoomUserState
            {
                Username = Username,
                RoomId = roomId,
                Team = (short)(UserManager.HasRank(Username, UserRank.Referee) ? -1 : 0),
                Status = RoomUserStatus.None
            };
            RoomId = room.Id;
            room.Add(userState);
            await room.SendPacketToEveryoneInRoomAsync(handler, new RoomPresence
            {
                RoomId = roomId,
                Username = Username,
                Presence = true
            });
            await room.SendPacketToEveryoneInRoomAsync(handler, userState);
        }

        public async Task LeaveRoom(ClientWebsocketHandler handler)
        {
            var room = RoomManager.GetById(RoomId);
            if (room?.GetUserStateByUsername(Username) == null)
                return;

            await room.SendPacketToEveryoneInRoomAsync(handler, new RoomPresence
            {
                RoomId = RoomId,
                Username = Username,
                Presence = false
            });
            room.Remove(Username);
            RoomId = -1;
        }
    }
}
