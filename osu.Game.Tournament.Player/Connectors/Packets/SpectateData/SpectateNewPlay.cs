// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Tournament.Player.Connectors.Packets.SpectateData
{
    public class SpectateNewPlay
    {
        public string Username;
        public string BeatmapHash = "";
        public RulesetInfo RulesetInfo;
        public IReadOnlyList<Mod> Mods;
    }
}
