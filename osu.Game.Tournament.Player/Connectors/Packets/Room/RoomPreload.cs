// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Tournament.Player.Connectors.Packets.Room
{
    public class RoomPreload
    {
        public int BeatmapId;
        public int BeatmapSetId;
        public string BeatmapDisplay;
        public string BeatmapHash;

        public string Ruleset;
        public string[] Mods;
    }
}
