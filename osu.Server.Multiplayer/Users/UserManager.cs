// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace osu.Server.Multiplayer.Users
{
    public static class UserManager
    {
        private static Dictionary<string, User> users;

        public static void Initialize()
        {
            users = JsonConvert.DeserializeObject<Dictionary<string, User>>(File.ReadAllText("var/users.json"));
        }

        public static User UserFromUsername(string username) => users.ContainsKey(username) ? users[username] : null;

        public static bool Login(string username, string password) => password != null && UserFromUsername(username)?.Password == password;

        public static bool HasRank(string username, UserRank rank) => UserFromUsername(username).Rank >= rank;
    }
}
