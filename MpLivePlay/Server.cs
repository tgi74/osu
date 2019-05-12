using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace MpLivePlay
{
    class Server
    {
        private TcpListener tcp;
        private Room room;

        public Server()
        {
            tcp = new TcpListener(IPAddress.Any, 31335);
        }

        private void listen()
        {
            tcp.Start();
            while(true)
                tcp.AcceptTcpClientAsync().ContinueWith(accept);
        }

        private void accept(Task<TcpClient> client)
        {
            var socket = client.Result.Client;
        }
    }
}
