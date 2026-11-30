using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
namespace Hu1.IpadLab {
    internal static class LivePeer {
        // No display or USB access. Mutate the SAME buffer just like GDI capture does.
        static int Main(string[] args) {
            try {using(var c=new TcpClient()) {
                c.Connect(IPAddress.Loopback,int.Parse(args[0])); c.ReceiveTimeout=c.SendTimeout=5000;
                bool compact=args.Length==3 && args[2]=="compact"; var s=c.GetStream(); Session.Pair(s,"012345",compact?CompactFrame.Greeting:LiveSession.Greeting);
                string mode=args[1]; bool soak=mode=="soak"; var clock=Stopwatch.StartNew(); int calls=0;
                var bytes=new byte[LiveSession.Bytes]; if(compact){bytes[0]=9;bytes[1]=20;bytes[2]=31;bytes[LiveSession.Width*4+2]=219;}
                var counts=LiveSession.Run(s,()=>{
                    calls++;
                    if(mode=="lost-source" && calls==2)throw new InvalidOperationException("route removed");
                    if(calls==1 || (soak?calls%32==0:calls>70))bytes[bytes.Length-4]++;
                    return bytes;
                },()=> mode=="stop-first" || (soak?clock.ElapsedMilliseconds>=95000:calls>135),v=>{},soak,null,compact);
                Console.WriteLine("images={0} idle={1} ms={2}",counts.Images,counts.Heartbeats,clock.ElapsedMilliseconds);
            } return 0;}catch(Exception){return 1;}
        }
    }
}
