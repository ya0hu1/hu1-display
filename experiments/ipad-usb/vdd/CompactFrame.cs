using System;
using System.IO;
using System.IO.Compression;

namespace Hu1.IpadLab {
    // PNG RGB scanlines with filter 0. Send raw DEFLATE; the receiver reuses it for IDAT.
    internal sealed class CompactFrame : IDisposable {
        internal const string Greeting="HUIC0001";
        const int Row=1+3*LiveSession.Width, Raw=Row*LiveSession.Height;
        readonly byte[] rows=new byte[Raw];
        internal readonly byte[] Payload=new byte[Raw+65536];
        readonly MemoryStream output;
        internal CompactFrame(){output=new MemoryStream(Payload,0,Payload.Length,true,true);}
        internal int Encode(byte[] rgbx){
            if(rgbx.Length!=LiveSession.Bytes)throw new InvalidDataException("Unexpected RGBX frame length");
            for(int y=0,src=0;y<LiveSession.Height;y++){
                int dst=y*Row+1, end=(y+1)*Row;
                while(dst<end){rows[dst++]=rgbx[src++];rows[dst++]=rgbx[src++];rows[dst++]=rgbx[src++];src++;}
            }
            output.SetLength(0);output.Position=0;
            using(var deflate=new DeflateStream(output,CompressionLevel.Fastest,true))deflate.Write(rows,0,rows.Length);
            return checked((int)output.Length);
        }
        public void Dispose(){output.Dispose();Array.Clear(rows,0,rows.Length);Array.Clear(Payload,0,Payload.Length);}
    }
}
