// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using Newtonsoft.Json;
using osu.Game.Rulesets.Replays;

namespace osu.Game.Tournament.Player.Connectors.Packets.SpectateData
{
    public class SpectateBundle
    {
        public string Username;
        public double Score = 0;
        public double Accuracy = 0;
        public int Combo = 0;
        public List<ReplayFrame> Frames = new List<ReplayFrame>();

        [JsonIgnore]
        public double StartAt => Frames.Count == 0 ? -1 : Frames[0].Time;

        [JsonIgnore]
        public double EndAt => Frames.Count == 0 ? -1 : Frames[Frames.Count - 1].Time;
    }
}
