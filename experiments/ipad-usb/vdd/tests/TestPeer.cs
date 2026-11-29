using System;
using System.Net;
using System.Net.Sockets;
namespace Hu1.IpadLab {
    // Tests only: generated pixels, never a display source or usbmux connection.
    internal static class TestPeer {
        static int Main(string[] args){
            try {using(var c=new TcpClient()){ c.Connect(IPAddress.Loopback,int.Parse(args[0])); c.ReceiveTimeout=c.SendTimeout=3000;
                var s=c.GetStream(); Session.Pair(s,"012345");int seq=0;
                var bytes=new byte[Session.Bytes]; Session.StreamFrames(s,()=>{bytes[0]=(byte)++seq;bytes[1]=12;bytes[2]=34;bytes[bytes.Length-4]=(byte)(255-seq);return bytes;},n=>{},false);
            } return 0;}catch(Exception){return 1;}
        }
    }
}
