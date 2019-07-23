// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace osu.Server.Multiplayer.Helpers
{
    public class WebSocketConnectionManager
    {
        public static WebSocketConnectionManager Instance;
        private readonly ConcurrentDictionary<string, WebSocket> _sockets = new ConcurrentDictionary<string, WebSocket>();

        public WebSocketConnectionManager()
        {
            Instance = this;
        }

        public WebSocket GetSocketById(string id)
        {
            return _sockets.FirstOrDefault(p => p.Key == id).Value;
        }

        public ConcurrentDictionary<string, WebSocket> GetAll() => _sockets;

        public string GetId(WebSocket socket)
        {
            return _sockets.FirstOrDefault(p => p.Value == socket).Key;
        }

        public void AddSocket(WebSocket socket)
        {
            _sockets.TryAdd(createConnectionId(), socket);
        }

        public async Task RemoveSocket(string id)
        {
            _sockets.TryRemove(id, out var socket);

            try
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure,
                    "Closed by the WebSocketManager",
                    CancellationToken.None);
            }
            catch (Exception)
            {
                // Closing may crash here if already closed, ignoring
            }
        }

        private string createConnectionId() => Guid.NewGuid().ToString();
    }
}
