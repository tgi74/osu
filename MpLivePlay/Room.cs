using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MpLivePlay
{
    class Room
    {
        private List<Socket> clients = new List<Socket>();

        public Room()
        {

        }

        public void StartRoom()
        {
            
        }

        public void Send()
        {
            clients[0].Send();
        }
    }
}
