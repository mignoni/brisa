using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

static class Embedded {
    public static byte[] Read(string name) {
        using(var s=typeof(Embedded).Assembly.GetManifestResourceStream(name))
        using(var b=new MemoryStream()) { s.CopyTo(b); return b.ToArray(); }
    }
}

// All WebView2 calls and callbacks run on the WinForms UI thread.
sealed class WebAudio : IDisposable {
    const string Page="https://brisa.invalid/";

#if TESTS
    internal Task<string> SenderState() =>
        web.ExecuteScriptAsync("[pc.connectionState,pc.getSenders().find(s=>s.track?.kind==='audio').track.enabled,remote.muted]");
    internal Task<string> AudioState() {
        return web.ExecuteScriptAsync("[remote.muted,stream.getAudioTracks()[0].readyState]");
    }
    internal Task Loopback(TaskCompletionSource<bool> received) {
        web.WebMessageReceived+=(s,e)=>{ if(e.TryGetWebMessageAsString()=="received") received.TrySetResult(true); };
        return web.ExecuteScriptAsync(@"(async()=>{
            send('peer-start:'+context.state);
            const peer=window.peer=new RTCPeerConnection();
            peer.onconnectionstatechange=()=>send('peer:'+peer.connectionState);
            peer.ontrack=e=>{
                send('peer-track');
                const timer=setInterval(async()=>{
                    const stats=await peer.getStats();
                    for(const report of stats.values()) {
                        if(report.type==='inbound-rtp' && report.kind==='audio' && report.packetsReceived>=20) {
                            // Hosted runners can receive Opus without an audio output device.
                            // Compare payload to the 3-byte silent frames and check the input meter separately.
                            send('rtp:'+report.packetsReceived+':'+report.bytesReceived+':'+report.totalAudioEnergy);
                            if(report.bytesReceived>report.packetsReceived*10 || report.totalAudioEnergy>0) {
                                clearInterval(timer);send('received');
                            }
                        }
                    }
                },200);
            };
            while(pc.iceGatheringState!=='complete') await new Promise(r=>setTimeout(r,50));
            await peer.setRemoteDescription(pc.localDescription);
            await peer.setLocalDescription(await peer.createAnswer());
            while(peer.iceGatheringState!=='complete') await new Promise(r=>setTimeout(r,50));
            await pc.setRemoteDescription(peer.localDescription);
        })().catch(e=>send(String(e)))");
    }
#endif
    CoreWebView2Controller controller;
    CoreWebView2 web;
    readonly TaskCompletionSource<string> offer=new TaskCompletionSource<string>();
    public readonly TaskCompletionSource<bool> Failure=new TaskCompletionSource<bool>();
    public bool Connected {get;private set;}
    public void Send(string message) { if(web!=null) web.PostWebMessageAsString(message); }
    internal async Task<bool> SetMuted(bool mute) {
        try {
            var answer=await web.ExecuteScriptAsync(mute?"setMicEnabled(false)":"setMicEnabled(true)")
                .WaitAsync(TimeSpan.FromSeconds(2));
            if(answer=="true") return true;
        } catch(Exception) { /* Fail closed if the audio engine cannot confirm the change. */ }
        Fail("Não foi possível confirmar o estado do microfone. A chamada foi encerrada por segurança.");
        return false;
    }
    void Fail(string message) {
        Failure.TrySetException(new InvalidDataException(message));
    }
    public async Task<string> Open(IntPtr handle,bool test,Action<int> level,CancellationToken token) {
        var profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Brisa","WebView2");
        string flags="--autoplay-policy=no-user-gesture-required --disable-background-timer-throttling";
#if TESTS
        flags+=" --use-fake-device-for-media-stream";
#endif
        var options=new CoreWebView2EnvironmentOptions(flags);
        var env=await CoreWebView2Environment.CreateAsync(null,profile,options);
        token.ThrowIfCancellationRequested();
        controller=await env.CreateCoreWebView2ControllerAsync(handle);
        token.ThrowIfCancellationRequested();
        controller.IsVisible=false;
        web=controller.CoreWebView2;
        web.Settings.AreDevToolsEnabled=false;
        web.Settings.AreHostObjectsAllowed=false;
        web.NavigationStarting+=(s,e)=>e.Cancel=e.Uri!=Page;
        web.NewWindowRequested+=(s,e)=>e.Handled=true;
        web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
        web.WebResourceRequested+=(s,e)=>{
            bool ok=e.Request.Uri==Page;
            e.Response=env.CreateWebResourceResponse(ok?new MemoryStream(Embedded.Read("Realtime.html")):null,
                ok?200:403,ok?"OK":"Forbidden","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
        };
        web.PermissionRequested+=(s,e)=>{
            e.SavesInProfile=false;
            e.State=!test && e.Uri==Page && e.PermissionKind==CoreWebView2PermissionKind.Microphone?
                CoreWebView2PermissionState.Allow:CoreWebView2PermissionState.Deny;
        };
        web.ProcessFailed+=(s,e)=>Fail("O WebView2 parou durante a chamada. Reinicie o Brisa.");
        web.WebMessageReceived+=(s,e)=>{
            if(e.Source!=Page || token.IsCancellationRequested) return;
            var m=e.TryGetWebMessageAsString();
            int peak;
            if(m=="loaded") Send("start:"+(test?Convert.ToBase64String(Embedded.Read("abrir.pcm")):""));
            else if(m.StartsWith("offer:")) offer.TrySetResult(m.Substring(6));
            else if(m=="ready") { Connected=true; level(0); }
            else if(m.StartsWith("level:") && Int32.TryParse(m.Substring(6),out peak) && peak>=0 && peak<=100) level(peak);
            else if(m=="mic") Fail("Microfone indisponível. Confira a entrada e a permissão para aplicativos da área de trabalho no Windows.");
            else if(m=="failed") Fail("Falha no WebRTC. Verifique a rede, o firewall e o WebView2.");
        };
#if TESTS
        web.NavigationCompleted+=(s,e)=>Console.WriteLine("Navigation: "+e.WebErrorStatus);
        web.WebMessageReceived+=(s,e)=>Console.WriteLine("RTC: "+e.TryGetWebMessageAsString().Split('\r')[0]);
#endif
        web.Navigate(Page);
        using(token.Register(()=>offer.TrySetCanceled())) {
            await Task.WhenAny(offer.Task,Failure.Task);
            if(Failure.Task.IsCompleted) await Failure.Task;
            return await offer.Task;
        }
    }
    public void Dispose() { web=null; if(controller!=null) controller.Close(); }
}
