using System;
using System.Net;
using System.Net.Sockets;
namespace Hu1.IpadLab {class DesktopLoopPeer {
    static int Main(string[] args){try{using(var stop=new System.Threading.CancellationTokenSource())using(var c=new TcpClient()){
        c.Connect(IPAddress.Loopback,int.Parse(args[0]));c.NoDelay=true;c.ReceiveTimeout=c.SendTimeout=5000;
        var buf=new byte[960*540*4];var page=new byte[buf.Length*2];bool live=args.Length==2;int seconds=live?int.Parse(args[1]):0;
        for(int y=0,p=0;y<1080;y++)for(int x=0;x<960;x++,p+=4){byte b=(byte)((y%28<14 && (x/8+y/28)%7<5)?45:241);page[p]=b;page[p+1]=b;page[p+2]=(byte)(b-10);page[p+3]=255;}
        DesktopFeed.Send(c.GetStream(),"012345",null,null,slot=>{Buffer.BlockCopy(page,(int)(slot*3%540)*960*4,buf,0,buf.Length);return buf;},()=>stop.IsCancellationRequested,()=>{if(live)stop.CancelAfter(TimeSpan.FromSeconds(seconds));},null,live,stop.Token);return 0;
    }}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
}}
