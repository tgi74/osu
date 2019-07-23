// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;

namespace osu.Server.Multiplayer.Rooms
{
    public static class RoomManager
    {
        private static int nextRoomId;
        private static readonly Dictionary<int, Room> rooms = new Dictionary<int, Room>();

        public static Room CreateRoom()
        {
            var room = new Room(nextRoomId++);
            rooms.Add(room.Id, room);
            return room;
        }

        public static Room GetById(int id) => rooms.ContainsKey(id) ? rooms[id] : null;
    }
}
