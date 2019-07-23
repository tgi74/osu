// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using osu.Framework.Graphics;
using osu.Framework.Logging;
using osu.Game.IO.Serialization.Converters;
using osu.Game.Tournament.Player.Connectors.Packets.Account;

namespace osu.Game.Tournament.Player.Connectors
{
    public class LiveMultiplayerClient : Drawable
    {
        public const int NETWORK_VERSION = 1;
        private ClientWebSocket socket;
        private Thread receiveThread;
        private bool reconnecting;

        public string Username = null;
        public string PassPhrase = null;

        public static JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.All,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            Converters = new List<JsonConverter> { new Vector2Converter() }
        };

        public event EventHandler<object> OnPacket;

        public LiveMultiplayerClient()
        {
            Reconnect();
        }

        public void Reconnect()
        {
            new Thread(() =>
            {
                try
                {
                    if (reconnecting || IsConnected || !IsAlive || IsDisposed)
                        return;

                    reconnecting = true;
                    Thread.Sleep(1000);
                    if (receiveThread?.IsAlive ?? false)
                        receiveThread?.Interrupt();

                    socket = new ClientWebSocket();
                    socket.ConnectAsync(new Uri("ws://cantstopamani.com:8080/connect/lazer/", UriKind.Absolute), CancellationToken.None).Wait();
                    //socket.ConnectAsync(new Uri("ws://127.0.0.1:5000/connect/lazer/", UriKind.Absolute), CancellationToken.None).Wait();
                    reconnecting = false;
                    receive();
                    Login();
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Logger.LogPrint($"Could not connect to MP: {ex.Message}");
                    reconnecting = false;
                    Close("Something went wrong");
                    Reconnect();
                }
            }).Start();
        }

        public void Send(object data)
        {
            Task.Run(() =>
            {
                try
                {
                    socket?.SendAsync(new ArraySegment<byte>(Encoding.ASCII.GetBytes(JsonConvert.SerializeObject(data, JsonSettings))), WebSocketMessageType.Text, true, CancellationToken.None).Wait();
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Close("Send crashed");
                    Reconnect();
                }
            });
        }

        public void Login()
        {
            if (Username == null || PassPhrase == null)
                return;

            Send(new AccountLoginRequest
            {
                Username = Username,
                Phrase = PassPhrase,
                Version = NETWORK_VERSION
            });
        }

        private void receive()
        {
            receiveThread = new Thread(() =>
            {
                try
                {
                    while (IsConnected)
                    {
                        var buffer = new byte[1024 * 512];
                        Thread.Sleep(1);

                        socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None).Wait();
                        string json = Encoding.ASCII.GetString(buffer);
                        var obj = JsonConvert.DeserializeObject(json, JsonSettings);
                        OnPacket?.Invoke(this, obj);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Logger.LogPrint($"MP Receive has crashed! {ex.Message}");
                    Close("Receive crashed");
                    Reconnect();
                }
            })
            {
                Name = "Live Multiplayer Client"
            };
            receiveThread.Start();
        }

        public bool IsConnected => socket?.State == WebSocketState.Open && IsAlive;

        public void Close(string reason)
        {
            Logger.LogPrint($"Disconnected from MP!!! Reason is {reason}");

            try
            {
                socket?.CloseAsync(WebSocketCloseStatus.InternalServerError, reason, CancellationToken.None).Wait();
            }
            catch
            {
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            Close("Goodbye");
        }
    }
}
