using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Hu1.IpadLab {
    // Read-only CCD snapshot. An active path is a source-target association; two paths can
    // share a source (Windows Duplicate). A GDI display number alone is not an identity.
    internal sealed class Route {
        internal string Name, Monitor, Source, Target;
        internal int X,Y,W,H,Rotation;
        internal bool Primary;
        internal uint RateNum,RateDen,Scaling,Technology;
        internal bool IsMtt { get { return Monitor!=null && Monitor.StartsWith(@"\\?\DISPLAY#MTT1337#",StringComparison.OrdinalIgnoreCase); } }
        internal bool Same(Route b) {return Name==b.Name && Monitor==b.Monitor && Source==b.Source && Target==b.Target && X==b.X && Y==b.Y && W==b.W && H==b.H && Rotation==b.Rotation && Primary==b.Primary && RateNum==b.RateNum && RateDen==b.RateDen && Scaling==b.Scaling && Technology==b.Technology;}
        internal static bool Eligible(Route[] all,Route r) {
            if(r==null || !all.Contains(r) || !r.IsMtt || r.Primary || (r.X==0 && r.Y==0) || !Regex.IsMatch(r.Name??"",@"^\\\\\.\\DISPLAY[1-9][0-9]*$") || r.W<1 || r.H<1 || r.W>16384 || r.H>16384) return false;
            if(all.Count(a=>a.Primary)!=1 || !all.Any(a=>a.Primary && !a.IsMtt) || all.Any(a=>a.W<=0 || a.H<=0 || String.IsNullOrEmpty(a.Monitor) || String.IsNullOrEmpty(a.Source) || String.IsNullOrEmpty(a.Target)))return false;
            if(all.Count(a=>a.Name==r.Name || a.Monitor==r.Monitor || a.Source==r.Source || a.Target==r.Target)!=1)return false;
            return !all.Any(a=>a!=r && (long)a.X<r.X+(long)r.W && (long)r.X<a.X+(long)a.W && (long)a.Y<r.Y+(long)r.H && (long)r.Y<a.Y+(long)a.H);
        }
        internal static void RequireUnchanged(Route[] before,Route[] now) {
            if(before.Length!=now.Length || before.Any(a=>now.Count(b=>a.Same(b))!=1)) throw new InvalidOperationException("显示布局已变化，已停止；请重新选择虚拟屏。");
        }
    }
    internal static class Inventory {
        [StructLayout(LayoutKind.Sequential)] struct Luid {public uint Low,High; public string Key(uint id){return High+":"+Low+":"+id;}}
        [StructLayout(LayoutKind.Sequential)] struct Src {public Luid Adapter; public uint Id,Mode,Status;}
        [StructLayout(LayoutKind.Sequential)] struct Dst {public Luid Adapter; public uint Id,Mode,Technology,Rotation,Scaling,Num,Den,Scan,Available,Status;}
        [StructLayout(LayoutKind.Sequential)] struct CCDPath {public Src S;public Dst T;public uint Flags;}
        [StructLayout(LayoutKind.Explicit,Size=64)] struct Mode {
            [FieldOffset(0)]public uint Type; [FieldOffset(4)]public uint Id; [FieldOffset(8)]public Luid Adapter;
            [FieldOffset(16)]public int W; [FieldOffset(20)]public int H; [FieldOffset(28)]public int X; [FieldOffset(32)]public int Y;
        }
        [StructLayout(LayoutKind.Sequential)] struct Header {public uint Type,Size; public Luid Adapter;public uint Id;}
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct SourceName {public Header Header;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string Name;}
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct TargetName {public Header Header;public uint Flags,Technology;public ushort Manufacturer,Product;public uint Connector;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string Friendly;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Path;}
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Device {public int Size;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string Name;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Desc;public uint Flags;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Id,Key;}
        [DllImport("user32")]static extern int GetDisplayConfigBufferSizes(uint flags,out uint n,out uint m);
        [DllImport("user32")]static extern int QueryDisplayConfig(uint flags,ref uint n,[Out] CCDPath[] paths,ref uint m,[Out] Mode[] modes,IntPtr topology);
        [DllImport("user32",EntryPoint="DisplayConfigGetDeviceInfo")]static extern int GetName(ref SourceName info);
        [DllImport("user32",EntryPoint="DisplayConfigGetDeviceInfo")]static extern int GetName(ref TargetName info);
        [DllImport("user32",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string name,uint index,ref Device d,uint flags);
        [DllImport("user32")]internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        // WPF owns its process-wide DPI mode. Scope CCD/GDI work to the calling
        // background thread and always restore its previous context for the pool.
        [DllImport("user32")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        internal sealed class PhysicalPixels:IDisposable {
            readonly IntPtr previous;
            internal PhysicalPixels(){previous=SetThreadDpiAwarenessContext(new IntPtr(-4));if(previous==IntPtr.Zero)throw new InvalidOperationException("Cannot establish physical display coordinates");}
            public void Dispose(){SetThreadDpiAwarenessContext(previous);}
        }
        static Header Head(Type t,uint what,Luid adapter,uint id){return new Header{Type=what,Size=(uint)Marshal.SizeOf(t),Adapter=adapter,Id=id};}
        internal static Route[] Read(){
            const uint active=2;uint n,m;int rc=GetDisplayConfigBufferSizes(active,out n,out m);if(rc!=0)throw new Win32Exception(rc);
            if(n==0 || n>128 || m>512)throw new InvalidOperationException("无法确认活动显示路径。");
            var paths=new CCDPath[n];var modes=new Mode[m];rc=QueryDisplayConfig(active,ref n,paths,ref m,modes,IntPtr.Zero);if(rc!=0)throw new Win32Exception(rc);
            var names=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
            for(uint i=0;i<128;i++){var d=new Device{Size=Marshal.SizeOf(typeof(Device))};if(!EnumDisplayDevices(null,i,ref d,0))break;if((d.Flags&1)!=0 && (d.Flags&8)==0)names.Add(d.Name,(d.Flags&4)!=0);}
            var rows=new List<Route>();foreach(var p in paths.Take((int)n)){
                var s=new SourceName{Header=Head(typeof(SourceName),1,p.S.Adapter,p.S.Id)};var t=new TargetName{Header=Head(typeof(TargetName),2,p.T.Adapter,p.T.Id)};bool primary;
                if((p.Flags&1)==0 || p.T.Available==0 || p.S.Mode>=m || GetName(ref s)!=0 || GetName(ref t)!=0 || String.IsNullOrEmpty(t.Path) || !names.TryGetValue(s.Name,out primary))throw new InvalidOperationException("无法绑定显示路径；不采集。");
                var mode=modes[p.S.Mode];if(mode.Type!=1 || mode.Id!=p.S.Id || !mode.Adapter.Equals(p.S.Adapter))throw new InvalidOperationException("源模式身份不匹配。");
                rows.Add(new Route{Name=s.Name,Monitor=t.Path,Source=p.S.Adapter.Key(p.S.Id),Target=p.T.Adapter.Key(p.T.Id),X=mode.X,Y=mode.Y,W=mode.W,H=mode.H,Rotation=(int)p.T.Rotation,RateNum=p.T.Num,RateDen=p.T.Den,Scaling=p.T.Scaling,Technology=p.T.Technology,Primary=primary});
            }return rows.ToArray();
        }
    }
}
