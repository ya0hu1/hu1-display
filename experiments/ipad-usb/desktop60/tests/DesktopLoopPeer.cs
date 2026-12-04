using System;
using System.Net;
using System.Net.Sockets;
namespace Hu1.IpadLab {class DesktopLoopPeer {
    static int Main(string[] args){try{using(var stop=new System.Threading.CancellationTokenSource())using(var c=new TcpClient()){
        c.Connect(IPAddress.Loopback,int.Parse(args[0]));c.NoDelay=true;c.ReceiveTimeout=c.SendTimeout=5000;
        bool live=args.Length>=2;int seconds=live?int.Parse(args[1]):0;
        string profile=args.Length==3?args[2]:"";
        var mode=profile=="1440"?DesktopQuality.QuadHd:profile=="1080"?DesktopQuality.FullHd:profile=="hd"?DesktopQuality.Sharp:DesktopQuality.Smooth;
        int w=mode.Width,h=mode.Height;var buf=new byte[w*h*4];var page=new byte[buf.Length*2];
        for(int y=0,p=0;y<h*2;y++)for(int x=0;x<w;x++,p+=4){
            if(x<w/2){byte b=(byte)((y%28<14 && (x/8+y/28)%7<5)?45:241);page[p]=b;page[p+1]=b;page[p+2]=(byte)(b-10);}
            else {int bar=(x-w/2)*5/(w/2);page[p]=(byte)(bar==1||bar==2?255:0);page[p+1]=(byte)(bar==1||bar==3?255:0);page[p+2]=(byte)(bar==1||bar==4?255:0);}
            page[p+3]=255;
        }
        DesktopFeed.Send(c.GetStream(),"012345",null,null,slot=>{Buffer.BlockCopy(page,(int)(slot*3%h)*w*4,buf,0,buf.Length);return buf;},()=>stop.IsCancellationRequested,()=>{if(live)stop.CancelAfter(TimeSpan.FromSeconds(seconds));},null,live,stop.Token,mode);return 0;
    }}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
}}
