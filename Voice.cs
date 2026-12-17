using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// WinMM only transports PCM. Recognition and synthesis use Codex realtime.
sealed class Microphone : IDisposable {
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format { public ushort tag,channels; public uint rate,bytes; public ushort align,bits,extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public IntPtr data;
        public uint size,recorded;
        public IntPtr user;
        public uint flags,loops;
        public IntPtr next,reserved;
    }
    [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr h,uint id,ref Format format,IntPtr callback,IntPtr state,uint flags);
    [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr h,IntPtr header,int count);
    [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr h,IntPtr header,int count);
    [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr h,IntPtr header,int count);
    [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr h);
    [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr h);
    [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr h);
    readonly int length=Marshal.SizeOf(typeof(Header));
    readonly IntPtr[] headers=new IntPtr[12];
    IntPtr device;
    int index;
    static void Check(uint error) {
        if(error!=0) throw new InvalidDataException("Microfone indisponível. Confira o dispositivo padrão e a permissão de áudio do Windows.");
    }
    public Microphone() {
        var fmt=new Format {tag=1,channels=1,rate=24000,bytes=48000,align=2,bits=16};
        Check(waveInOpen(out device,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
        try {
            for(int i=0;i<headers.Length;i++) {
                var ptr=headers[i]=Marshal.AllocHGlobal(length+4800);
                Marshal.StructureToPtr(new Header { data=IntPtr.Add(ptr,length),size=4800 },ptr,false);
                Check(waveInPrepareHeader(device,ptr,length));
                Check(waveInAddBuffer(device,ptr,length));
            }
            Check(waveInStart(device));
        } catch { Dispose(); throw; }
    }
    public byte[] Poll() {
        IntPtr ptr=headers[index];
        var hdr=(Header)Marshal.PtrToStructure(ptr,typeof(Header));
        if((hdr.flags&1)==0) return null;
        var bytes=new byte[hdr.recorded];
        Marshal.Copy(hdr.data,bytes,0,bytes.Length);
        Check(waveInAddBuffer(device,ptr,length));
        index=(index+1)%headers.Length;
        return bytes;
    }
    public void Dispose() {
        if(device==IntPtr.Zero) return;
        waveInReset(device);
        foreach(var p in headers) if(p!=IntPtr.Zero && waveInUnprepareHeader(device,p,length)==0) Marshal.FreeHGlobal(p);
        waveInClose(device);
        device=IntPtr.Zero;
    }
}

sealed class Voice : IDisposable {
    [DataContract] internal class Packet {
        [DataMember] public object id;
        [DataMember] public string method;
        [DataMember] public Packet result,thread,error;
        [DataMember(Name="params")] public Packet payload;
        [DataMember] public string role,text,threadId;
        [DataMember] public Packet audio;
        [DataMember] public string data;
        [DataMember] public int sampleRate,numChannels;
    }
    readonly Process server;
    readonly StreamWriter writer;
    readonly CancellationTokenRegistration stop;
    readonly CancellationToken token;
    string thread;
    int seq;
    const string Unavailable="Voz do Codex indisponível nesta sessão. Confira o login, a versão do CLI e o acesso ao Realtime. Use o campo de texto.";
    public Voice(Codex cli,CancellationToken ct) {
        token=ct;
        token.ThrowIfCancellationRequested();
        server=Process.Start(cli.StartInfo("app-server --disable shell_tool --disable apps --disable hooks -c web_search=disabled -c forced_login_method=chatgpt -c sandbox_mode=read-only -c approval_policy=never",Path.GetTempPath()));
        server.BeginErrorReadLine();
        writer=new StreamWriter(server.StandardInput.BaseStream,new UTF8Encoding(false)) { AutoFlush=true };
        stop=ct.Register(Kill);
    }
    void Kill() {
        try { if(!server.HasExited) server.Kill(); } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
    }
    public void Dispose() {
        stop.Dispose();
        Kill();
        server.Dispose();
    }
    async Task Send(string method,string args) {
        token.ThrowIfCancellationRequested();
        await writer.WriteLineAsync("{\"id\":"+(++seq)+",\"method\":"+Brain.Json(method)+",\"params\":{"+args+"}}");
    }
    async Task<Packet> Next() {
        string line=await server.StandardOutput.ReadLineAsync();
        token.ThrowIfCancellationRequested();
        if(line==null) throw new InvalidDataException(Unavailable);
        var p=Brain.Read<Packet>(line);
        if(p.error!=null || p.method=="thread/realtime/error" || p.method=="thread/realtime/closed" ||
           (p.id!=null && p.method!=null)) throw new InvalidDataException(Unavailable);
        return p;
    }
    async Task<Packet> Call(string method,string args) {
        await Send(method,args);
        while(true) {
            var p=await Next();
            if(Convert.ToString(p.id)==seq.ToString()) return p.result;
        }
    }
    string Scope { get { return "\"threadId\":"+Brain.Json(thread); } }
    async Task Connect(bool speak) {
        await Call("initialize","\"clientInfo\":{\"name\":\"brisa\",\"version\":\"0.2.0\"},\"capabilities\":{\"experimentalApi\":true}");
        await writer.WriteLineAsync("{\"method\":\"initialized\",\"params\":{}}");
        var response=await Call("thread/start","\"ephemeral\":true,\"sandbox\":\"read-only\",\"approvalPolicy\":\"never\",\"developerInstructions\":\"Somente voz em português. Não use ferramentas nem execute tarefas.\"");
        thread=(string)response.thread.id;
        string prompt=speak?"Leia somente o texto recebido em português, sem executar ações.":"Transcreva o usuário em português. Não delegue nem execute tarefas.";
        await Call("thread/realtime/start",Scope+",\"outputModality\":" + Brain.Json(speak?"audio":"text")+
            ",\"transport\":{\"type\":\"websocket\"},\"includeStartupContext\":false,\"clientManagedHandoffs\":true,\"prompt\":"+Brain.Json(prompt));
    }
    internal static string Transcript(Packet p,string id) {
        if(p.method!="thread/realtime/transcript/done" || p.payload==null || p.payload.threadId!=id || p.payload.role!="user") return null;
        string text=(p.payload.text??"").Trim();
        return text.Length>0 && text.Length<=2000?text:null;
    }
    public async Task<string> Listen(Action ready) {
        await Connect(false);
        using(var mic=new Microphone()) {
            ready();
            var read=Next();
            while(true) {
                token.ThrowIfCancellationRequested();
                if(read.IsCompleted) {
                    var text=Transcript(await read,thread);
                    if(text!=null) return text;
                    read=Next();
                }
                var bytes=mic.Poll();
                if(bytes!=null) await Send("thread/realtime/appendAudio",Scope+",\"audio\":{\"sampleRate\":24000,\"numChannels\":1,\"data\":\""+Convert.ToBase64String(bytes)+"\"}");
                else if(!read.IsCompleted) await Task.WhenAny(read,Task.Delay(25,token));
            }
        }
    }
    internal static byte[] Wav(byte[] pcm,int rate) {
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream)) {
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36+pcm.Length);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(rate); w.Write(rate*2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length); w.Write(pcm);
            return stream.ToArray();
        }
    }
    public async Task Speak(string text) {
        await Connect(true);
        await Send("thread/realtime/appendSpeech",Scope+",\"text\":"+Brain.Json(text));
        using(var pcm=new MemoryStream()) {
            int rate=0;
            while(pcm.Length<2400000) {
                var read=Next();
                if(rate>0 && await Task.WhenAny(read,Task.Delay(1100,token))!=read) break;
                var p=await read;
                if(p.method!="thread/realtime/outputAudio/delta" || p.payload.threadId!=thread) continue;
                var a=p.payload.audio;
                if(a.numChannels!=1 || a.sampleRate<8000 || a.sampleRate>48000) throw new InvalidDataException(Unavailable);
                rate=a.sampleRate;
                byte[] data=Convert.FromBase64String(a.data);
                pcm.Write(data,0,data.Length);
            }
            token.ThrowIfCancellationRequested();
            using(var player=new SoundPlayer(new MemoryStream(Wav(pcm.ToArray(),rate))))
            using(token.Register(player.Stop)) await Task.Run(()=>player.PlaySync(),token);
        }
    }
}
