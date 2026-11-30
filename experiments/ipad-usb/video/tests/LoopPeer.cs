using System;
using System.Net;
using System.Net.Sockets;
namespace Hu1.IpadLab {
    internal static class LoopPeer {
        static int Main(string[] args){try{using(var c=new TcpClient()){
            c.Connect(IPAddress.Loopback,int.Parse(args[0]));c.NoDelay=true;c.ReceiveTimeout=c.SendTimeout=5000;
            FragmentFeed.Send(c.GetStream(),"012345");return 0;}}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
    }
}
