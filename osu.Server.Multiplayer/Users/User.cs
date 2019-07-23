// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Server.Multiplayer.Users
{
    public class User
    {
        public string Name;
        public string Password;
        public UserRank Rank;
    }

    public enum UserRank
    {
        None,
        Player,
        Referee,
        Admin
    }
}
