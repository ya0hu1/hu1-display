// Test-only, localhost temporary Edge profile. Exercise exactly our iframe controls under a
// browser-automation user gesture and read the actual Fullscreen API state, not button text.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
namespace Hu1.VideoLab.Tests {
    internal static class FullscreenCheck {
        static readonly JavaScriptSerializer json=new JavaScriptSerializer();static int id;
        static Dictionary<string,object> Obj(object value){return (Dictionary<string,object>)value;}
        static Dictionary<string,object> Call(ClientWebSocket ws,string method,object parameters,CancellationToken token){
            int seq=++id;var data=Encoding.UTF8.GetBytes(json.Serialize(new{id=seq,method=method,@params=parameters}));
            ws.SendAsync(new ArraySegment<byte>(data),WebSocketMessageType.Text,true,token).GetAwaiter().GetResult();
            while(true){using(var mem=new MemoryStream()){
                var buf=new byte[4096];WebSocketReceiveResult result;
                do{result=ws.ReceiveAsync(new ArraySegment<byte>(buf),token).GetAwaiter().GetResult();
                    if(result.MessageType!=WebSocketMessageType.Text || mem.Length+result.Count>262144)throw new IOException("Unexpected debugger reply");
                    mem.Write(buf,0,result.Count);}while(!result.EndOfMessage);
                var msg=json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(mem.ToArray()));
                if(!msg.ContainsKey("id") || Convert.ToInt32(msg["id"])!=seq)continue;
                if(!msg.ContainsKey("result"))throw new Exception("Debugger command failed: "+method);return Obj(msg["result"]);
            }}
        }
        static int Main(string[] args){try{
            var u=new Uri(args[0]);var frameUrl=new Uri(args[1]);if(u.Scheme!="ws" || u.Host!="127.0.0.1" || !u.AbsolutePath.StartsWith("/devtools/page/") || frameUrl.Scheme!="http" || frameUrl.Host!="127.0.0.1")return 2;
            using(var ws=new ClientWebSocket())using(var deadline=new CancellationTokenSource(18000)){
                var t=deadline.Token;ws.ConnectAsync(u,t).GetAwaiter().GetResult();
                var tree=Obj(Call(ws,"Page.getFrameTree",new{},t)["frameTree"]);string fid=null;
                foreach(var sub in (System.Collections.IEnumerable)tree["childFrames"]){var f=Obj(Obj(sub)["frame"]);if((string)f["url"]==args[1])fid=(string)f["id"];}
                if(fid==null)throw new Exception("Did not find the ephemeral player iframe");
                int cid=Convert.ToInt32(Call(ws,"Page.createIsolatedWorld",new{frameId=fid,worldName="hu1-fullscreen-check"},t)["executionContextId"]);
                Func<string,bool> eval=expr=>{var response=Call(ws,"Runtime.evaluate",new{contextId=cid,expression=expr,userGesture=true,returnByValue=true},t);return !response.ContainsKey("exceptionDetails") && Object.Equals(Obj(response["result"])["value"],true);};
                if(!eval("document.querySelector('video').readyState>=2 && document.fullscreenEnabled"))throw new Exception("Fullscreen permission or playing video missing");
                if(args.Length==3){
                    int width=int.Parse(args[2]);int height=width*9/16;
                    if(!eval("(()=>{const v=document.querySelector('video'),w="+width+",h="+height+";if(v.videoWidth!==w||v.videoHeight!==h)return false;const c=document.createElement('canvas');c.width=w;c.height=h;const ctx=c.getContext('2d');ctx.drawImage(v,0,0);const colors=[[0,0,0],[255,255,255],[255,0,0],[0,255,0],[0,0,255]];return colors.every((rgb,i)=>rgb.every((value,channel)=>Math.abs(value-ctx.getImageData(w*(0.55+i*0.1),h/2,1,1).data[channel])<=12));})()"))throw new Exception("Incorrect video size or decoded test colors");
                    Console.WriteLine("PASS: actual {0}x{1} decode; black/white/RGB patches within 12/255 per channel",width,height);
                }
                eval("document.querySelector('#full').click();true");
                bool entered=false;for(int i=0;i<40;i++){if(eval("document.fullscreenElement===document.querySelector('#stage')")){entered=true;break;}Thread.Sleep(50);}
                if(!entered)throw new Exception("Iframe did not enter system fullscreen");
                if(!eval("document.querySelector('#fit').click();getComputedStyle(document.querySelector('video')).objectFit==='cover'"))throw new Exception("Cover did not apply");
                Thread.Sleep(1300);
                if(!eval("document.querySelector('#fit').click();getComputedStyle(document.querySelector('video')).objectFit==='contain'"))throw new Exception("Fit did not restore");
                eval("document.querySelector('#full').click();true");bool left=false;for(int i=0;i<40;i++){if(eval("!document.fullscreenElement")){left=true;break;}Thread.Sleep(50);}if(!left)throw new Exception("Did not exit fullscreen");
                Console.WriteLine("PASS: delegated cross-origin iframe entered actual fullscreen, switched cover/contain and exited");
            }return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
    }
}
