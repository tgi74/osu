// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Game.Online.Chat;
using osu.Game.Users;

namespace osu.Game.Tournament.Player.Screens.Lobby.LobbyComponents
{
    public class LobbyChat : StandAloneChatDisplay
    {
        private readonly Channel channel;
        private int fakeIdOffset = 1;

        public LobbyChat()
        {
            Channel.Value = channel = new Channel();

            SendMessageAsSystem("You were moved to a tournament lobby");
        }

        public void SendMessage(string username, string color, string message)
        {
            channel.AddNewMessages(new Message(fakeIdOffset++)
            {
                Content = message,
                Sender = new User
                {
                    Id = 4834038,
                    Username = username,
                    Colour = color
                },
                Timestamp = DateTimeOffset.Now
            });
        }

        public void SendMessageAsSystem(string message)
        {
            SendMessage("LogBot", "#4287f5", message);
        }
    }
}
