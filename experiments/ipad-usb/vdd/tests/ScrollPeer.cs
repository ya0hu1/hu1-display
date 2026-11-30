using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
namespace Hu1.IpadLab {
    // Same repeatable moving document, by elapsed time (not by frame count), for both builds.
    internal static class ScrollPeer {
        static int Main(string[] args){
            const int w=960,h=540,stride=w*4;
            var page=new byte[2*h*stride];var frame=new byte[h*stride];var rng=new Random(17);
            for(int y=0;y<2*h;y++)for(int x=0;x<w;x+=4){
                byte shade=(byte)((y%28<14 && x>50 && x<900 && rng.Next(5)!=0)?45:245);
                for(int z=0;z<4;z++){int i=y*stride+4*(x+z);page[i]=page[i+1]=page[i+2]=shade;page[i+3]=255;}
            }
            using(var c=new TcpClient()){
                c.Connect(IPAddress.Loopback,int.Parse(args[0]));c.NoDelay=true;c.SendTimeout=c.ReceiveTimeout=5000;
                var s=c.GetStream();
#if COMPACT_BENCH
                Session.Pair(s,"012345",CompactFrame.Greeting);
#else
                Session.Pair(s,"012345",LiveSession.Greeting);
#endif
                var clock=Stopwatch.StartNew();
                var counts=LiveSession.Run(s,()=>{
                    int offset=(int)(clock.ElapsedMilliseconds/5%h);Buffer.BlockCopy(page,offset*stride,frame,0,frame.Length);return frame;
                },()=>clock.ElapsedMilliseconds>=12000,cnt=>{},true
#if COMPACT_BENCH
                    ,new LivePacing{Fast=args.Length>1 && args[1]=="20"},true
#endif
                );
                Console.WriteLine("{0} {1} {2}",counts.Images,counts.Heartbeats,clock.ElapsedMilliseconds);
            }return 0;
        }
    }
}
