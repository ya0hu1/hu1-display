using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Hu1.IpadLab {
    internal sealed class DesktopQuality {
        internal static readonly DesktopQuality Smooth=new DesktopQuality(0,960,540,6000000);
        internal static readonly DesktopQuality Sharp=new DesktopQuality(1,1280,720,10000000);
        internal static readonly DesktopQuality FullHd=new DesktopQuality(2,1920,1080,18000000,60,12);
        internal static readonly DesktopQuality QuadHd=new DesktopQuality(3,2560,1440,22000000,30,6);
        internal readonly byte WireId;
        internal readonly int Width,Height,Bitrate,Fps,SlotsPerPart;
        internal int PartMs {get{return 1000*SlotsPerPart/Fps;}}
        internal int SampleLimit {get{return (WireId<2?1:4)*1024*1024;}}
        internal int PartLimit {get{return (WireId<2?2:6)*1024*1024;}}
        internal bool FitsSource(Route source){return WireId<2 || source==null || source.W>=Width || source.H>=Height;}
        DesktopQuality(byte wireId,int width,int height,int bitrate,int fps=60,int slotsPerPart=15){
            WireId=wireId;Width=width;Height=height;Bitrate=bitrate;Fps=fps;SlotsPerPart=slotsPerPart;
        }
    }
    // Windows x64, synchronous Microsoft H.264 MFT, no drivers/third-party codec or disk I/O.
    // COM slots below follow IMFTransform, IMFAttributes, IMFSample and IMFMediaBuffer in the Windows SDK.
    internal sealed class MfEncoder : IDisposable {
        readonly DesktopQuality quality;
        [DllImport("ole32")]static extern int CoInitializeEx(IntPtr reserved,uint apartment);
        [DllImport("ole32")]static extern void CoUninitialize();
        [DllImport("ole32")]static extern int CoCreateInstance(ref Guid cls,IntPtr outer,uint context,ref Guid iid,out IntPtr obj);
        [DllImport("mfplat")]static extern int MFStartup(int version,int flags);
        [DllImport("mfplat")]static extern int MFShutdown();
        [DllImport("mfplat")]static extern int MFCreateMediaType(out IntPtr t);
        [DllImport("mfplat")]static extern int MFCreateSample(out IntPtr s);
        [DllImport("mfplat")]static extern int MFCreateMemoryBuffer(int size,out IntPtr b);
        [StructLayout(LayoutKind.Sequential)]struct Info {public int Flags,Size,Alignment;}
        [StructLayout(LayoutKind.Sequential)]struct Output {public int Stream;public IntPtr Sample;public int Status;public IntPtr Events;}
        delegate int SetG(IntPtr p,ref Guid k,ref Guid v);delegate int SetI(IntPtr p,ref Guid k,int v);delegate int SetL(IntPtr p,ref Guid k,long v);
        delegate int GetP(IntPtr p,out IntPtr v);delegate int TypeFn(IntPtr p,int id,IntPtr t,int flags);delegate int StreamInfo(IntPtr p,int id,out Info info);
        delegate int Msg(IntPtr p,int id,IntPtr n);delegate int Input(IntPtr p,int id,IntPtr s,int flags);delegate int Pull(IntPtr p,int flags,int count,ref Output o,out int status);
        delegate int Add(IntPtr p,IntPtr b);delegate int SetLong(IntPtr p,long n);delegate int SetInt(IntPtr p,int n);
        delegate int Lock(IntPtr p,out IntPtr mem,out int max,out int length);delegate int Simple(IntPtr p);
        static class Methods<T> where T:class {internal static readonly Dictionary<IntPtr,T> Cache=new Dictionary<IntPtr,T>();}
        static T Fn<T>(IntPtr obj,int slot) where T:class {
            IntPtr method=Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size);T fn;
            var cache=Methods<T>.Cache;lock(cache){if(!cache.TryGetValue(method,out fn)){fn=(T)(object)Marshal.GetDelegateForFunctionPointer(method,typeof(T));cache.Add(method,fn);}}return fn;
        }
        static void Ok(int hr,string what){if(hr<0)throw new IOException(what+" (0x"+hr.ToString("X8")+")");}
        static void Free(ref IntPtr p){if(p!=IntPtr.Zero){Marshal.Release(p);p=IntPtr.Zero;}}
        static void Set(IntPtr p,string key,string val){Guid k=new Guid(key),v=new Guid(val);Ok(Fn<SetG>(p,24)(p,ref k,ref v),"SetGUID");}
        static void Set(IntPtr p,string key,int val){Guid k=new Guid(key);Ok(Fn<SetI>(p,21)(p,ref k,val),"SetUINT32");}
        static void Ratio(IntPtr p,string key,int a,int b){Guid k=new Guid(key);Ok(Fn<SetL>(p,22)(p,ref k,((long)a<<32)|(uint)b),"SetUINT64");}
        IntPtr mft,outputSample,outputBuffer;bool com,mf;
        internal MfEncoder(DesktopQuality quality=null){this.quality=quality??DesktopQuality.Smooth;try{
            if(IntPtr.Size!=8)throw new PlatformNotSupportedException("x64 only");
            Ok(CoInitializeEx(IntPtr.Zero,0),"MTA");com=true;Ok(MFStartup(0x20070,0),"MFStartup");mf=true;
            var cls=new Guid("6ca50344-051a-4ded-9779-a43305165e35");var iid=new Guid("bf94c121-5b05-4e6f-8000-ba598961414d");
            Ok(CoCreateInstance(ref cls,IntPtr.Zero,1,ref iid,out mft),"Microsoft H.264 encoder");
            IntPtr attrs;Ok(Fn<GetP>(mft,8)(mft,out attrs),"MFT attributes");try{Set(attrs,"9c27891a-ed7a-40e1-88e8-b22727a024ee",1);}finally{Free(ref attrs);}
            Configure(true);Configure(false);Info info;Ok(Fn<StreamInfo>(mft,7)(mft,0,out info),"stream info");
            if((info.Flags&0x100)!=0 || info.Size<0 || info.Size>16*1024*1024)throw new IOException("Unsupported MFT buffer requirements");
            Sample(Math.Max(info.Size,this.quality.SampleLimit),out outputSample,out outputBuffer);
            Message(0x10000000);Message(0x10000003);
        }catch{Dispose();throw;}}
        void Message(int m){Ok(Fn<Msg>(mft,23)(mft,m,IntPtr.Zero),"MFT message");}
        void Configure(bool output){IntPtr t;Ok(MFCreateMediaType(out t),"media type");try{
            Set(t,"48eba18e-f8c9-4687-bf11-0a74c9f96a8f","73646976-0000-0010-8000-00aa00389b71");
            Set(t,"f7e34c9a-42e8-4714-b74b-cb29d72c35e5",(output?"34363248":"3231564e")+"-0000-0010-8000-00aa00389b71");
            Ratio(t,"1652c33d-d6b2-4012-b834-72030849a37d",quality.Width,quality.Height);Ratio(t,"c459a2e8-3d2c-4e44-b132-fee5156c7bb0",quality.Fps,1);
            Ratio(t,"c6376a1e-8d0a-4027-be45-6d9a0ad39bb6",1,1);Set(t,"e2724bb8-e676-4806-b4b2-a8d6efb44ccd",2);
            if(output){Set(t,"20332624-fb0d-4d9e-bd0d-cbf6786c102e",quality.Bitrate);Set(t,"ad76a80b-2d5c-4e0b-b375-64e520137036",66);}
            Ok(Fn<TypeFn>(mft,output?16:15)(mft,0,t,0),output?"AVC output":"NV12 input");
        }finally{Free(ref t);}}
        static void Sample(int capacity,out IntPtr sample,out IntPtr buffer){buffer=IntPtr.Zero;Ok(MFCreateSample(out sample),"sample");
            Ok(MFCreateMemoryBuffer(capacity,out buffer),"buffer");Ok(Fn<Add>(sample,42)(sample,buffer),"add buffer");}
        byte[] CopyBuffer(IntPtr buffer,byte[] input){IntPtr mem;int max,len;Ok(Fn<Lock>(buffer,3)(buffer,out mem,out max,out len),"lock buffer");
            try{if(input!=null){if(input.Length>max)throw new IOException("Input size");Marshal.Copy(input,0,mem,input.Length);return null;}
                if(len<=0 || len>max || len>quality.SampleLimit)throw new IOException("AVC sample size");var b=new byte[len];Marshal.Copy(mem,b,0,len);return b;
            }finally{Ok(Fn<Simple>(buffer,4)(buffer),"unlock buffer");}}
        internal byte[] Encode(byte[] nv12,long slot){
            if(nv12.Length!=quality.Width*quality.Height*3/2)throw new IOException("NV12 length");IntPtr s=IntPtr.Zero,b=IntPtr.Zero;
            try{Sample(nv12.Length,out s,out b);CopyBuffer(b,nv12);Ok(Fn<SetInt>(b,6)(b,nv12.Length),"input length");
                long pts=slot*10000000L/quality.Fps;
                Ok(Fn<SetLong>(s,36)(s,pts),"PTS");Ok(Fn<SetLong>(s,38)(s,(slot+1)*10000000L/quality.Fps-pts),"duration");
                Ok(Fn<Input>(mft,24)(mft,0,s,0),"ProcessInput");}finally{Free(ref s);Free(ref b);}
            var o=new Output{Sample=outputSample};try{
                Ok(Fn<SetInt>(outputBuffer,6)(outputBuffer,0),"reset output length");int flags;
                int hr=Fn<Pull>(mft,25)(mft,0,1,ref o,out flags);Ok(hr,"synchronous ProcessOutput");
                if(o.Sample!=outputSample || o.Status!=0)throw new IOException("Unexpected MFT output sample");return CopyBuffer(outputBuffer,null);
            }finally{if(o.Sample!=outputSample)Free(ref o.Sample);Free(ref o.Events);}
        }
        public void Dispose(){Free(ref mft);Free(ref outputSample);Free(ref outputBuffer);if(mf){MFShutdown();mf=false;}if(com){CoUninitialize();com=false;}}
    }
}
