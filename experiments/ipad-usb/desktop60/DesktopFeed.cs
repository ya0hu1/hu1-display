using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Hu1.IpadLab {
    internal sealed class Group {internal byte[] Packet;internal int Pictures,Changes;}
    internal sealed class DesktopReport {
        internal bool Ended,Fullscreen,FullscreenSeen;
        internal long Part,Captured,Changed,Presented,SpanMs,Drops,PeakLeadMs;
        internal double Fps {get{return SpanMs>0?(Presented-1)*1000.0/SpanMs:0;}}
    }
    internal sealed class DesktopFrameBudgetExceeded:TimeoutException {
        internal DesktopFrameBudgetExceeded(string message):base(message) { }
    }
    internal sealed class DesktopPlaybackStalled:TimeoutException {
        internal DesktopPlaybackStalled():base("Receiver playback stalled.") { }
    }
    internal static class DesktopFeed {
        const int Count=256;
        const int LiveIoTimeoutMs=1500;
        internal static bool Equal(byte[] a,byte[] b){if(b==null || b.Length!=a.Length)return false;for(int j=0;j<a.Length;j++)if(a[j]!=b[j])return false;return true;}
        // The producer owns the DC, COM apartment and all reusable pixel buffers. If a slot is
        // missed, extend the previous picture's duration, never make a fake catch-up picture.
        static void Produce(Func<long,byte[]> capture,Action<Group> emit,CancellationToken token,bool continuous,DesktopQuality quality,bool bgra){
            int w=quality.Width,h=quality.Height,slots=quality.SlotsPerPart;
            byte[] previous=new byte[w*h*4],nv=new byte[w*h*3/2];bool seen=false;
            try{using(var enc=new MfEncoder(quality))using(var clock=new FrameClock(quality.Fps)){
                for(long seq=0;continuous || seq<Count;seq++){
                    var starts=new List<long>(slots);var samples=new List<byte[]>(slots);int changes=0;long begin=seq*slots,end=begin+slots;
                    for(long next=begin;next<end;){
                        token.ThrowIfCancellationRequested();clock.Wait(next);long slot=Math.Max(next,clock.Slot);if(slot>=end)break;
                        byte[] pixels=capture(slot);
                        if(!seen || !Equal(pixels,previous)){
                            changes++;Buffer.BlockCopy(pixels,0,previous,0,pixels.Length);seen=true;
                            Color420.Convert(pixels,nv,w,h,quality!=DesktopQuality.Smooth,bgra);
                        }
                        var sample=enc.Encode(nv,slot);
                        starts.Add(starts.Count==0?begin:slot);samples.Add(sample);next=slot+1;
                    }
                    if(samples.Count==0)throw new DesktopFrameBudgetExceeded("采集或编码落后一整个分片，停止而不补造画面。");
                    using(var mem=new MemoryStream())using(var bw=new BinaryWriter(mem)){
                        bw.Write((byte)samples.Count);
                        for(int i=0;i<samples.Count;i++){
                            if(mem.Length+5+samples[i].Length>quality.PartLimit)throw new IOException("分片超过上限。");
                            bw.Write((byte)((i+1<samples.Count?starts[i+1]:end)-starts[i]));bw.Write(samples[i].Length);bw.Write(samples[i]);}
                        emit(new Group{Packet=mem.ToArray(),Pictures=samples.Count,Changes=changes});
                    }
                }
            }}finally{Array.Clear(previous,0,previous.Length);Array.Clear(nv,0,nv.Length);}
        }
        internal static void Send(Stream s,string code,Route[] all,Route selected,Func<long,byte[]> testSource,Func<bool> stop,Action paired=null,Action<DesktopReport> progress=null,bool continuous=false,CancellationToken stopToken=default(CancellationToken),DesktopQuality quality=null){
            bool testing=testSource!=null;if(!testing && !Route.Eligible(all,selected))throw new ArgumentException("非独立 MttVDD");
            quality=quality??DesktopQuality.Smooth;
            if(!continuous && quality!=DesktopQuality.Smooth)throw new ArgumentException("HD requires Studio.");
            if(!testing && !quality.FitsSource(selected))throw new ArgumentException("虚拟屏分辨率低于所选画质。");
            string greeting=!continuous?Session.Pair(s,code,"HUID0001"):
                quality.WireId>=2?Session.Pair(s,code,"HUIS0003"):
                quality==DesktopQuality.Sharp?Session.Pair(s,code,"HUIS0003","HUIS0002"):
                Session.Pair(s,code,"HUIS0003","HUIS0002","HUIS0001");
            bool highReceiver=greeting=="HUIS0003";
            if(highReceiver || greeting=="HUIS0002"){
                s.WriteByte(quality.WireId);
                if(UsbMux.ReadExact(s,1)[0]!=quality.WireId)throw new ReceiverMismatch();
            }
            // No desktop DC is opened until an explicitly selected compatible receiver pairs.
            if(stop())throw new OperationCanceledException();if(paired!=null)paired();
            if(continuous && s.CanTimeout)s.WriteTimeout=LiveIoTimeoutMs;
            using(var queue=new BlockingCollection<Group>(1))using(var cancel=CancellationTokenSource.CreateLinkedTokenSource(stopToken)){
                Exception error=null;var worker=new Thread(()=>{
                    try{using(var dpi=testing?null:new Inventory.PhysicalPixels())using(var source=testing?null:new Capture(all,selected,true,true,quality.Width,quality.Height)){
                        Produce(testSource??(i=>source.Read(false)),g=>{if(!queue.TryAdd(g,250,cancel.Token))throw new TimeoutException("发送端落后，不堆积旧桌面。");},cancel.Token,continuous,quality,!testing);
                    }}catch(Exception e){error=e;cancel.Cancel();}finally{queue.CompleteAdding();}
                });worker.IsBackground=true;worker.SetApartmentState(ApartmentState.MTA);
                long captured=0,changed=0,lastFrames=0;worker.Start();try{
                    for(long seq=1;;seq++){
                        Group g=null;bool finishing=!continuous && seq>Count;
                        while(!finishing){
                            if(stop() || stopToken.IsCancellationRequested){
                                if(!continuous)throw new OperationCanceledException();
                                cancel.Cancel();finishing=true;break;
                            }
                            if((cancel.IsCancellationRequested || queue.IsCompleted) && !stopToken.IsCancellationRequested)throw error??new IOException("采集提前结束。");
                            if(queue.TryTake(out g,50))break;
                        }
                        if(!finishing && (stop() || stopToken.IsCancellationRequested)){
                            if(!continuous)throw new OperationCanceledException();
                            cancel.Cancel();finishing=true;g=null;
                        }
                        if(!finishing && cancel.IsCancellationRequested && !stopToken.IsCancellationRequested)throw error??new IOException("采集失败。");
                        if(!finishing && !testing)Route.RequireUnchanged(all,Inventory.Read());
                        uint size=g==null?0:(uint)g.Packet.Length;
                        var hdr=new byte[continuous?12:8];UsbMux.Put(hdr,0,(uint)seq);
                        if(continuous)UsbMux.Put(hdr,4,(uint)(seq>>32));UsbMux.Put(hdr,hdr.Length-4,size);s.Write(hdr,0,hdr.Length);
                        if(g!=null){s.Write(g.Packet,0,g.Packet.Length);captured+=g.Pictures;changed+=g.Changes;}
                        var a=UsbMux.ReadExact(s,continuous?72:32,continuous?LiveIoTimeoutMs:5000);
                        Func<int,long> field=i=>continuous?BitConverter.ToInt64(a,i*8):BitConverter.ToInt32(a,i*4);
                        long frames=field(1),span=field(2),pos=field(3),drops=field(4),first=field(5),lead=field(6),ended=field(7);
                        long sent=finishing?seq-1:seq;long view=continuous?field(8):0;
                        if((view & ~(highReceiver?31L:15L))!=0 || ((view&1)!=0 && (view&2)==0) || ((view&8)!=0 && (view&1)==0))throw new InvalidDataException("显示模式回报无效。");
                        long mediaMs=sent*quality.PartMs;
                        if(field(0)!=seq || frames<lastFrames || frames>captured || span<0 || span>mediaMs+36000 || pos<0 || pos>mediaMs || drops< -1 || drops>sent*quality.SlotsPerPart+10000 || first<0 || first>sent || lead<0 || lead>mediaMs || ended<0 || ended>1)throw new InvalidDataException("播放器回报无效。");
                        if((view&16)!=0)throw new DesktopPlaybackStalled();
                        if(finishing && ended!=1)throw new InvalidDataException("接收端未确认结束。");
                        if(finishing && !continuous && (first<1 || first>24 || frames<2 || span<60000 || pos<63000))throw new InvalidDataException("没有持续播放到结束的证据。");
                        if(continuous && !finishing && ended!=0)throw new InvalidDataException("接收端意外结束。");
                        lastFrames=frames;
                        if(progress!=null && (seq==1 || seq%4==0 || finishing))progress(new DesktopReport{Part=seq,Captured=captured,Changed=changed,Presented=frames,SpanMs=span,Drops=drops,PeakLeadMs=lead,Ended=finishing,Fullscreen=(view&1)!=0,FullscreenSeen=(view&2)!=0});
                        if(progress==null && (seq==1 || seq%16==0 || finishing))Console.WriteLine(String.Format(CultureInfo.InvariantCulture,
                            "{0} part={1} captured={2} changed={3} presented={4} span_ms={5} drops={6} first_part={7} peak_lead_ms={8} compositor_fps={9:F2}",
                            finishing?"DESKTOP_END":"DESKTOP",seq,captured,changed,frames,span,drops,first,lead,span>0?(frames-1)*1000.0/span:0));
                        if(finishing)break;
                    }
                }finally{cancel.Cancel();worker.Join();}
            }
        }
    }
}
