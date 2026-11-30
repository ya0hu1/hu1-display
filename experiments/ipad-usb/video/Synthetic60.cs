// Windows-only offline timing probe. No USB, network, monitor or capture APIs.
using System;
using System.Diagnostics;
using System.IO;
using Windows.Foundation;
using System.Threading;
using Windows.Media.Core;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage.Streams;

namespace Hu1.VideoLab {
    internal static class Synthetic60 {
        const int Width=960, Height=540, Fps=60, Frames=240;
        // 3x5 decimal frame counter in the video itself (000..239, not a player overlay).
        static readonly int[] Digits={0x7b6f,0x2492,0x73e7,0x73cf,0x5bc9,0x79cf,0x79ef,0x7249,0x7bef,0x7bcf};
        static void DrawCounter(byte[] y,int n){
            for(int row=0;row<32;row++)for(int col=0;col<76;col++)y[(40+row)*Width+32+col]=32;
            for(int digit=2;digit>=0;digit--,n/=10)for(int bit=0;bit<15;bit++){
                if((Digits[n%10] & (1<<(14-bit)))==0)continue;
                for(int dy=0;dy<5;dy++)for(int dx=0;dx<5;dx++)
                    y[(44+(bit/3)*5+dy)*Width+38+digit*23+(bit%3)*5+dx]=226;
            }
        }
        static long Pts(int i){return (long)i*TimeSpan.TicksPerSecond/Fps;}
        static void Wait(IAsyncInfo job){
            var timeout=Stopwatch.StartNew();
            while(job.Status==AsyncStatus.Started){if(timeout.ElapsedMilliseconds>=30000){job.Cancel();throw new TimeoutException();}Thread.Sleep(5);}
        }
        static void Run(string path){
            if(!String.Equals(Path.GetExtension(path),".mp4",StringComparison.OrdinalIgnoreCase) || File.Exists(path))
                throw new IOException("Choose a new .mp4 path.");
            // A scrolling synthetic document with a moving marker; no user pixels. Each submitted
            // sample owns its buffer so the encoder cannot observe mutation of an in-flight frame.
            var page=new byte[Width*(Height*2)];
            for(int y=0,i=0;y<Height*2;y++)for(int x=0;x<Width;x++)
                page[i++]=(byte)(x>=48 && x<Width-80 && y%27<12 && (x/5+y/27)%8<6?55:211);
            var input=VideoEncodingProperties.CreateUncompressed(MediaEncodingSubtypes.Nv12,Width,Height);
            input.FrameRate.Numerator=Fps; input.FrameRate.Denominator=1;
            var stream=new MediaStreamSource(new VideoStreamDescriptor(input));
            stream.CanSeek=false;stream.BufferTime=TimeSpan.Zero;stream.Duration=TimeSpan.FromTicks(Pts(Frames));
            int requested=0;
            stream.Starting+=(s,e)=>e.Request.SetActualStartPosition(TimeSpan.Zero);
            stream.SampleRequested+=(s,e)=>{
                int i=Interlocked.Increment(ref requested)-1;
                if(i>=Frames){e.Request.Sample=null;return;}
                var nv12=new byte[Width*Height*3/2];
                System.Buffer.BlockCopy(page,(i*3%Height)*Width,nv12,0,Width*Height);
                for(int p=Width*Height;p<nv12.Length;p++)nv12[p]=128;
                int mark=12+i*3;
                for(int y=0;y<32;y++)for(int x=mark;x<mark+8;x++)nv12[y*Width+x]=32;
                DrawCounter(nv12,i);
                IBuffer pixels;using(var writer=new DataWriter()){writer.WriteBytes(nv12);pixels=writer.DetachBuffer();}
                var sample=MediaStreamSample.CreateFromBuffer(pixels,TimeSpan.FromTicks(Pts(i)));
                sample.Duration=TimeSpan.FromTicks(Pts(i+1)-Pts(i));e.Request.Sample=sample;
            };
            var output=MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD720p);output.Audio=null;
            output.Video.Width=Width;output.Video.Height=Height;output.Video.Bitrate=6000000;
            output.Video.FrameRate.Numerator=Fps;output.Video.FrameRate.Denominator=1;
            var encoder=new MediaTranscoder{HardwareAccelerationEnabled=true};
            using(var memory=new InMemoryRandomAccessStream()){
                var watch=Stopwatch.StartNew();
                var prepare=encoder.PrepareMediaStreamSourceTranscodeAsync(stream,memory,output);Wait(prepare);var job=prepare.GetResults();
                if(!job.CanTranscode)throw new InvalidOperationException("Cannot transcode: "+job.FailureReason);
                var action=job.TranscodeAsync();Wait(action);action.GetResults();watch.Stop();
                if(requested<Frames || memory.Size==0 || memory.Size>16*1024*1024)throw new InvalidDataException("Incomplete test clip");
                using(var reader=new DataReader(memory.GetInputStreamAt(0))){
                    var load=reader.LoadAsync((uint)memory.Size);Wait(load);
                    if(load.GetResults()!=memory.Size)throw new IOException("Incomplete memory stream");
                    var mp4=new byte[(int)memory.Size];reader.ReadBytes(mp4);
                    using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))file.Write(mp4,0,mp4.Length);
                }
                Console.WriteLine("synthetic samples={0}, offline transcode+setup={1} ms; verify MP4 timing separately",Frames,watch.ElapsedMilliseconds);
            }
        }
        [MTAThread] static int Main(string[] args){try{if(args.Length!=1)return 2;Run(args[0]);return 0;}
            catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
    }
}
