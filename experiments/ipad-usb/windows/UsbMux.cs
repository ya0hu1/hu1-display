using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Hu1.IpadLab {
    internal sealed class UsbTunnelRejected:IOException {
        internal readonly uint Result;
        internal UsbTunnelRejected(uint result):base("Apple USB Connect returned "+result){Result=result;}
    }
    // Only two usbmux plist operations, always on Windows loopback. No pairing/lockdown API.
    internal static class UsbMux {
        internal const int ReceiverPort = 47822;
        const int MaxMessage = 256 * 1024;

        internal static TcpClient Open() {
            var client = new TcpClient(AddressFamily.InterNetwork);
            try {
                var result = client.BeginConnect(IPAddress.Loopback, 27015, null, null);
                using (var handle = result.AsyncWaitHandle) {
                    if (!handle.WaitOne(3000)) throw new TimeoutException("Apple USB service timed out.");
                    client.EndConnect(result);
                }
                client.ReceiveTimeout = client.SendTimeout = 5000;
                client.NoDelay = true;
                return client;
            } catch { client.Close(); throw; }
        }

        internal static byte[] ReadExact(Stream s, int n,int timeoutMs=5000) {
            var buf = new byte[n]; var watch = Stopwatch.StartNew();
            for (int i = 0; i < n;) {
                int left = timeoutMs - (int)watch.ElapsedMilliseconds;
                if (left <= 0) throw new TimeoutException("Timed out waiting for a complete message.");
                if (s.CanTimeout) s.ReadTimeout = left;
                int read = s.Read(buf, i, n - i);
                if (read == 0) throw new EndOfStreamException("Connection closed early.");
                i += read;
            }
            return buf;
        }

        // All header fields are uint32 little-endian; the Connect port inside the XML is htons(port).
        internal static uint U32(byte[] b, int i) {
            return (uint)(b[i] | b[i+1] << 8 | b[i+2] << 16 | b[i+3] << 24);
        }
        internal static void Put(byte[] b, int i, uint v) {
            for (int j=0; j<4; j++) b[i+j] = (byte)(v >> (8*j));
        }
        static XElement Exchange(Stream stream, string type, params XElement[] extra) {
            var dict = new XElement("dict", new XElement("key", "MessageType"), new XElement("string", type),
                new XElement("key", "ProgName"), new XElement("string", "Hu1IpadProbe"),
                new XElement("key", "ClientVersionString"), new XElement("string", "Hu1IpadProbe/1"), extra);
            var body = Encoding.UTF8.GetBytes(new XElement("plist", new XAttribute("version", "1.0"),dict).ToString(SaveOptions.DisableFormatting));
            var h = new byte[16]; Put(h,0,(uint)(16+body.Length)); Put(h,4,1); Put(h,8,8); Put(h,12,1);
            stream.Write(h,0,16); stream.Write(body,0,body.Length);
            h = ReadExact(stream,16); uint size = U32(h,0);
            if (size <= 16 || size > MaxMessage || U32(h,4)!=1 || U32(h,8)!=8 || U32(h,12)!=1)
                throw new InvalidDataException("Unexpected usbmux response header.");
            var data = ReadExact(stream,(int)size-16);
            using (var input = new MemoryStream(data))
            using (var xml = XmlReader.Create(input,new XmlReaderSettings { DtdProcessing=DtdProcessing.Ignore,
                        XmlResolver=null, MaxCharactersInDocument=MaxMessage })) {
                var root=XDocument.Load(xml).Root;
                if (root==null || root.Name!="plist" || root.Elements().Count()!=1 || root.Element("dict")==null)
                    throw new InvalidDataException("Expected a usbmux plist dictionary.");
                return root.Element("dict");
            }
        }
        static XElement Field(XElement dict,string key) {
            XElement value=null; var fields=dict.Elements().ToArray();
            if (dict.Name!="dict" || fields.Length%2!=0) throw new InvalidDataException("Malformed plist dictionary.");
            for(int i=0;i<fields.Length;i+=2) {
                if(fields[i].Name!="key") throw new InvalidDataException("Malformed plist key.");
                if(fields[i].Value!=key) continue;
                if(value!=null) throw new InvalidDataException("Duplicate plist field.");
                value=fields[i+1];
            }
            return value;
        }
        static uint Number(XElement el) {
            uint n;
            if(el==null || el.Name!="integer" || !UInt32.TryParse(el.Value,NumberStyles.None,CultureInfo.InvariantCulture,out n))
                throw new InvalidDataException("Expected an unsigned usbmux integer.");
            return n;
        }
        internal sealed class Inventory {
            internal uint[] Usb;
            internal int Network, Unclassified;
        }
        internal static Inventory Inspect(Stream stream) {
            var list=Field(Exchange(stream,"ListDevices"),"DeviceList");
            if(list==null || list.Name!="array") throw new InvalidDataException("Apple service did not provide a device list.");
            var ids=new SortedSet<uint>();var inventory=new Inventory();
            foreach(var row in list.Elements()) {
                var props=Field(row,"Properties");
                var link=props!=null && props.Name=="dict" ? Field(props,"ConnectionType") : null;
                if(link==null || link.Name!="string" || link.Value!="USB") {
                    if(link!=null && link.Name=="string" && link.Value=="Network") inventory.Network++;
                    else inventory.Unclassified++;
                    continue;
                }
                uint id=Number(Field(props,"DeviceID") ?? Field(row,"DeviceID"));
                var outer=Field(row,"DeviceID");
                if(id==0 || (outer!=null && Number(outer)!=id) || !ids.Add(id)) throw new InvalidDataException("Ambiguous USB handle.");
            }
            inventory.Usb=ids.ToArray();
            return inventory; // No UDIDs, friendly names, network addresses or persistent trust store.
        }
        internal static void Tunnel(Stream stream,uint id) {
            var reply=Exchange(stream,"Connect",new XElement("key","DeviceID"),new XElement("integer",id),
                new XElement("key","PortNumber"),new XElement("integer",unchecked((ushort)IPAddress.HostToNetworkOrder(unchecked((short)ReceiverPort)))));
            var type=Field(reply,"MessageType");
            if(type==null || type.Name!="string" || type.Value!="Result") throw new InvalidDataException("Missing usbmux result.");
            uint result=Number(Field(reply,"Number"));
            if(result!=0) throw new UsbTunnelRejected(result);
        }
    }
}
