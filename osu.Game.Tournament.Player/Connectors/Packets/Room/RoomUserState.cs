// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;

namespace osu.Game.Tournament.Player.Connectors.Packets.Room
{
    public class RoomUserState
    {
        public int RoomId;
        public string Username;
        public RoomUserStatus Status;
        public short Team;
    }

    [Flags]
    public enum RoomUserStatus
    {
        None = 0,
        Ready = 1 << 0,
        Playing = 1 << 1,
        Preloaded = 1 << 2,
    }
}
