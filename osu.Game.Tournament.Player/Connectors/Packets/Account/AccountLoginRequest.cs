// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Tournament.Player.Connectors.Packets.Account
{
    public class AccountLoginRequest
    {
        public string Username;
        public string Phrase;
        public int Version;
    }
}
