// Local-only fixture: compile with the experiment's unchanged Pattern.cs and UsbMux.cs.
using System;
using System.Net;
using System.Net.Sockets;
namespace Hu1.IpadLab {
    internal static class InteropSender {
        static int Main(string[] args) {
            int port;
            if (args.Length!=1 || !Int32.TryParse(args[0],out port) || port<1024 || port>65535) return 2;
            using(var client=new TcpClient(AddressFamily.InterNetwork)) {
                client.Connect(IPAddress.Loopback,port);client.NoDelay=true;client.SendTimeout=5000;
                int count=0; Pattern.Send(client.GetStream(),"012345",n=>{if(n!=++count) throw new Exception("Bad ACK");},true);
                return count==50 ? 0 : 1;
            }
        }
    }
}
