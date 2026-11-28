using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Hu1.IpadLab {
    // Acts as both a fake mux and a reference RGBX consumer on an OS-assigned loopback port.
    // Does not bind 27015 or rely on Apple software. The reference checks bytes, not sender counters.
    internal static class LoopbackTest {
        static byte[] Read(Stream s,int size) {
            var buf=new byte[size]; int pos=0;
            while(pos<size) { int n=s.Read(buf,pos,size-pos); if(n==0)throw new EndOfStreamException();pos+=n; }
            return buf;
        }
        static void Write(Stream s,byte[] data){s.Write(data,0,data.Length);}
        static void Need(bool ok){if(!ok)throw new InvalidDataException("Loopback fixture mismatch");}
        static string Get(XElement dict,string key) {
            return dict.Elements("key").Single(k=>k.Value==key).ElementsAfterSelf().First().Value;
        }
        static void Reply(Stream s,bool list) {
            byte[] h=Read(s,16);int size=BitConverter.ToInt32(h,0);
            Need(size>=16 && size<=4096 && BitConverter.ToInt32(h,4)==1 && BitConverter.ToInt32(h,8)==8);
            var dict=XElement.Parse(Encoding.UTF8.GetString(Read(s,size-16))).Element("dict");
            Need(Get(dict,"MessageType")== (list ? "ListDevices" : "Connect"));
            if(!list) Need(Get(dict,"DeviceID")=="15" && Get(dict,"PortNumber")=="52922");
            var body=Encoding.UTF8.GetBytes("<plist version=\"1.0\"><dict>"+(list ?
                "<key>DeviceList</key><array><dict><key>Properties</key><dict><key>ConnectionType</key><string>USB</string><key>DeviceID</key><integer>15</integer></dict></dict></array>" :
                "<key>MessageType</key><string>Result</string><key>Number</key><integer>0</integer>")+"</dict></plist>");
            Array.Copy(BitConverter.GetBytes(16+body.Length),h,4); Write(s,h);Write(s,body);
        }
        static void Serve(TcpListener listener) {
            for(int i=0;i<2;i++) using(var c=listener.AcceptTcpClient()) {
                c.NoDelay=true;c.ReceiveTimeout=c.SendTimeout=5000;var s=c.GetStream();Reply(s,i==0);
                if(i==0)continue;
                Write(s,Encoding.ASCII.GetBytes("HUIR0001"));Need(Encoding.ASCII.GetString(Read(s,6))=="012345");Write(s,Encoding.ASCII.GetBytes("OK"));
                for(int n=1;n<=50;n++) {
                    Need(BitConverter.ToUInt32(Read(s,4),0)==n);var pixels=Read(s,57600);
                    // Inspect a complete row in each frame, including both edges of the moving stripe.
                    for(int x=0;x<160;x++) {
                        int p=(45*160+x)*4;
                        bool white=pixels[p]==255 && pixels[p+1]==255 && pixels[p+2]==255;
                        Need(pixels[p+3]==255 && white==(x>=3*n && x<3*n+5));
                    }
                    Write(s,BitConverter.GetBytes(n));
                }
                Need(s.ReadByte()==-1); // Sender closed its own tunnel after the final acknowledgement.
            }
        }
        internal static int Run() {
            var listener=new TcpListener(IPAddress.Loopback,0); listener.Start();
            try {
                int port=((IPEndPoint)listener.LocalEndpoint).Port;
                var server=Task.Run(()=>Serve(listener));
                using(var a=new TcpClient("127.0.0.1",port)) Need(UsbMux.Inspect(a.GetStream()).Usb.SequenceEqual(new uint[]{15}));
                using(var b=new TcpClient("127.0.0.1",port)) {
                    b.NoDelay=true; b.SendTimeout=5000;var s=b.GetStream();UsbMux.Tunnel(s,15);int ack=0;
                    Pattern.Send(s,"012345",n=>Need(n==++ack),false);Need(ack==50);
                }
                Need(server.Wait(6000));Console.WriteLine("PASS socket loopback: 50 RGBX frames, 2,880,000 pixel bytes, 50 ordered ACKs, clean EOF (not an iPad)");return 0;
            } finally {listener.Stop();}
        }
    }
}
