using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Timing;
using osu.Game.Graphics;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mods;
using osu.Game.Screens.Play;
using osuTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace osu.Game.Screens.Multi.Play
{
    public class PartyPlayer : Player
    {
        private Random random = new Random();

        public PartyPlayer()
        {
            //Scheduler.AddDelayed(applyRandom, 10000, true);
        }

        protected override void LoadComplete()
        {
            ScoreProcessor.AllowFailConditions += (t) => false;
            HUDOverlay.HealthDisplay.Hide();

            ScoreProcessor.Combo.ValueChanged += checkCombo;
            HUDOverlay.ComboCounter.Hide();

            base.LoadComplete();
        }

        private void checkCombo(ValueChangedEvent<int> combo)
        {
            if (combo.NewValue != 0 && combo.NewValue % 25 == 0)
                applyRandom();
        }

        private void applyRandom()
        {
            switch(random.Next(4))
            {
                case 0:
                    applyItemSpin();
                    break;
                case 1:
                    applyItemScale(random.Next(2) == 1 ? 0.8f : 1.2f);
                    break;
                case 2:
                    applyItemCursor();
                    break;
                case 3:
                    applyItemColor(0.5f);
                    break;
            }
        }

        private void applyItemScale(float scale)
        {
            foreach (var h in RulesetContainer.Playfield.AllHitObjects)
                h.ScaleTo(h.Scale * scale, 500).Delay(2000).ScaleTo(h.Scale, 500);
        }

        private void applyItemColor(float gray)
        {
            foreach (var h in RulesetContainer.Playfield.AllHitObjects)
                h.FadeColour(OsuColour.Gray(gray), 500).Delay(2000).FadeColour(h.Colour, 500);
        }

        private void applyItemSpin()
        {
            foreach (var h in RulesetContainer.Playfield.AllHitObjects)
                h.RotateTo(h.Rotation + 180, 500).Delay(2000).RotateTo(h.Rotation, 500);
        }

        private void applyItemCursor()
        {
            RulesetContainer.Playfield.Cursor.FadeOut(500).Delay(2000).FadeIn(500);
        }

        private void applyItemTime()
        {
            /*var gc = ((GameplayClockContainer)InternalChild);
            gc.UserPlaybackRate.Value = 1.25;
            Scheduler.AddDelayed(() => gc.UserPlaybackRate.Value = 0.75, 2000);
            Scheduler.AddDelayed(() => gc.UserPlaybackRate.Value = 1, 4000);*/
        }
    }
}
