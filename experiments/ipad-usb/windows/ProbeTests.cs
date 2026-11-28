using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Hu1.IpadLab {
    internal static class ProbeTests {
        // Reads arrive in arbitrary fragments, writes are recorded separately. No Apple service needed.
        sealed class Duplex : Stream {
            readonly MemoryStream input; internal readonly MemoryStream Output=new MemoryStream();
            internal Duplex(byte[] input) { this.input=new MemoryStream(input); }
            public override int Read(byte[] b,int o,int n){return input.Read(b,o,Math.Min(3,n));}
            public override void Write(byte[] b,int o,int n){Output.Write(b,o,n);}
            public override bool CanRead {get{return true;}} public override bool CanWrite {get{return true;}}
            public override bool CanSeek {get{return false;}} public override void Flush(){}
            public override long Length {get{throw new NotSupportedException();}}
            public override long Position {get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
            public override long Seek(long n,SeekOrigin o){throw new NotSupportedException();}
            public override void SetLength(long n){throw new NotSupportedException();}
        }
        static byte[] Bytes(string s) {return Encoding.ASCII.GetBytes(s);}
        static byte[] Mux(string dict) {
            var xml=Bytes("<?xml version=\"1.0\"?><!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\"><plist version=\"1.0\"><dict>"+dict+"</dict></plist>");
            var h=new byte[]{0,0,0,0,1,0,0,0,8,0,0,0,1,0,0,0};Array.Copy(BitConverter.GetBytes(xml.Length+16),h,4);return h.Concat(xml).ToArray();
        }
        static string Row(string type,int id) {return "<dict><key>Properties</key><dict><key>DeviceID</key><integer>"+id+"</integer>"+(type==null?"":"<key>ConnectionType</key><string>"+type+"</string>")+"</dict></dict>";}
        static void Check(bool ok){if(!ok)throw new Exception("Assertion failed");}
        static void RejectIO(Action f){try{f();}catch(IOException){return;}catch(InvalidDataException){return;}throw new Exception("Unexpected success");}
        internal static int Run(){
            int pass=0,fail=0;Action<string,Action> test=(name,f)=>{try{f();Console.WriteLine("PASS "+name);pass++;}catch(Exception e){Console.WriteLine("FAIL "+name+": "+e.Message);fail++;}};
            test("ListDevices: only explicit USB; no fallback to Apple network devices",()=>{
                var io=new Duplex(Mux("<key>DeviceList</key><array>"+Row("Network",6)+Row(null,8)+Row("USB",7)+"</array>"));
                var inventory=UsbMux.Inspect(io);Check(inventory.Usb.SequenceEqual(new uint[]{7}) && inventory.Network==1 && inventory.Unclassified==1);var w=io.Output.ToArray();Check(BitConverter.ToUInt32(w,0)==w.Length && Encoding.UTF8.GetString(w,16,w.Length-16).Contains("<string>ListDevices</string>"));});
            test("Empty list is not a protocol error",()=>Check(UsbMux.Inspect(new Duplex(Mux("<key>DeviceList</key><array/>"))).Usb.Length==0));
            test("Duplicate handles rejected",()=>RejectIO(()=>UsbMux.Inspect(new Duplex(Mux("<key>DeviceList</key><array>"+Row("USB",1)+Row("USB",1)+"</array>")))));
            test("Invalid or oversized mux header rejected before body read",()=>{var b=Mux("");b[2]=8;RejectIO(()=>UsbMux.Inspect(new Duplex(b)));});
            test("Response tag must match the request",()=>{var b=Mux("");b[12]=2;RejectIO(()=>UsbMux.Inspect(new Duplex(b)));});
            test("Connect selects only fixed port and chosen handle",()=>{
                var io=new Duplex(Mux("<key>MessageType</key><string>Result</string><key>Number</key><integer>0</integer>"));UsbMux.Tunnel(io,9);
                var w=io.Output.ToArray();string s=Encoding.UTF8.GetString(w,16,w.Length-16);Check(s.Contains("<key>PortNumber</key><integer>52922</integer>") && s.Contains("<key>DeviceID</key><integer>9</integer>"));});
            test("Connect refusal is not a successful tunnel",()=>RejectIO(()=>UsbMux.Tunnel(new Duplex(Mux("<key>MessageType</key><string>Result</string><key>Number</key><integer>3</integer>")),9)));
            test("Foreign endpoint gets neither digits nor pixels",()=>{var io=new Duplex(Bytes("NOT-HU1!"));RejectIO(()=>Pattern.Send(io,"123456",i=>{},false));Check(io.Output.Length==0);});
            test("Wrong code sends no frames",()=>{var io=new Duplex(Bytes("HUIR0001NO"));RejectIO(()=>Pattern.Send(io,"123456",i=>{},false));Check(io.Output.Length==6);});
            test("Partial frame ack / unplug does not count",()=>{int ack=0;RejectIO(()=>Pattern.Send(new Duplex(Bytes("HUIR0001OK\u0001")),"123456",i=>ack++,false));Check(ack==0);});
            test("Stale ack rejected",()=>RejectIO(()=>Pattern.Send(new Duplex(Bytes("HUIR0001OK\0\0\0\0")),"123456",i=>{},false)));
            test("50 ordered frames, known RGBX pixels and moving stripe",()=>{
                var io=new Duplex(Bytes("HUIR0001OK").Concat(Enumerable.Range(1,50).SelectMany(i=>BitConverter.GetBytes(i))).ToArray());
                int n=0;Pattern.Send(io,"012345",i=>Check(i==++n),false);byte[] b=io.Output.ToArray();
                int stride=4+160*90*4;Check(n==50 && b.Length==6+50*stride && Encoding.ASCII.GetString(b,0,6)=="012345");
                Check(BitConverter.ToInt32(b,6)==1 && BitConverter.ToInt32(b,6+49*stride)==50);
                Check(b.Skip(10+3*4).Take(4).SequenceEqual(new byte[]{255,255,255,255}));Check(b.Skip(10+stride+3*4).Take(4).SequenceEqual(new byte[]{0xdd,0xdd,0,255}));});
            Console.WriteLine("RESULT passed="+pass+" failed="+fail);return fail==0 ? 0 : 1;
        }
    }
}
