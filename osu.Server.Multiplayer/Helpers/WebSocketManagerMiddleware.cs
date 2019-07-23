// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace osu.Server.Multiplayer.Helpers
{
    public class WebSocketManagerMiddleware
    {
        private readonly RequestDelegate next;
        private WebSocketHandler webSocketHandler { get; }

        public WebSocketManagerMiddleware(RequestDelegate next,
                                          WebSocketHandler webSocketHandler)
        {
            this.next = next;
            this.webSocketHandler = webSocketHandler;
        }

        public async Task Invoke(HttpContext context)
        {
            if (!context.WebSockets.IsWebSocketRequest)
                return;

            var socket = await context.WebSockets.AcceptWebSocketAsync();
            await webSocketHandler.OnConnected(socket);

            await receive(socket, async (result, buffer) =>
            {
                switch (result.MessageType)
                {
                    case WebSocketMessageType.Text:
                        await webSocketHandler.ReceiveAsync(socket, result, buffer);
                        return;

                    case WebSocketMessageType.Close:
                        await webSocketHandler.OnDisconnected(socket);
                        return;
                }
            });
        }

        private async Task receive(WebSocket socket, Action<WebSocketReceiveResult, byte[]> handleMessage)
        {
            try
            {
                var buffer = new byte[1024 * 512];

                while (socket.State == WebSocketState.Open)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                    try
                    {
                        handleMessage(result, buffer);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex);
                    }
                }
            }
            catch (Exception)
            {
                handleMessage(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true), null);
            }
        }
    }
}
