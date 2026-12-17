using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Mono PCM, 16 kHz, 16 bits.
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
        var fmt=new Format {tag=1,channels=1,rate=16000,bytes=32000,align=2,bits=16};
        Check(waveInOpen(out device,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
        try {
            for(int i=0;i<headers.Length;i++) {
                var ptr=headers[i]=Marshal.AllocHGlobal(length+3200);
                Marshal.StructureToPtr(new Header { data=IntPtr.Add(ptr,length),size=3200 },ptr,false);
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

static class Voice {
    const string RuntimeUrl="https://github.com/ggml-org/whisper.cpp/releases/download/v1.8.3/whisper-bin-x64.zip";
    const string RuntimeHash="d824b1e37599f882b396e73f1ee0bfd5d0529f700314c48311dcbd00b803321d";
    const string ModelUrl="https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin";
    const string ModelHash="422f1ae452ade6f30a004d7e5c6a43195e4433bc370bf23fac9cc591f01a8898";
    static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Brisa","whisper-183-base");
    static string Cli { get { return Path.Combine(root,"Release","whisper-cli.exe"); } }
    public static bool Installed { get { return File.Exists(Cli) && File.Exists(Path.Combine(root,"model.bin")); } }
    static async Task Fetch(string url,string hash,string path,CancellationToken token) {
        using(var client=new WebClient())
        using(token.Register(client.CancelAsync)) {
            token.ThrowIfCancellationRequested();
            client.Headers.Add("User-Agent","Brisa/0.3.0");
            await client.DownloadFileTaskAsync(new Uri(url),path);
        }
        token.ThrowIfCancellationRequested();
        using(var sha=SHA256.Create())
        using(var file=File.OpenRead(path))
            if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=hash)
                throw new InvalidDataException("O pacote de voz não passou na verificação SHA-256.");
    }
    public static async Task Install(CancellationToken token) {
        if(Installed) return;
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var dir=Directory.CreateDirectory(root+"-"+Guid.NewGuid().ToString("N")).FullName;
        try {
            string zip=Path.Combine(dir,"runtime.zip");
            Console.WriteLine("Downloading whisper.cpp");
            await Fetch(RuntimeUrl,RuntimeHash,zip,token);
            ZipFile.ExtractToDirectory(zip,dir);
            File.Delete(zip);
            Console.WriteLine("Downloading model");
            await Fetch(ModelUrl,ModelHash,Path.Combine(dir,"model.bin"),token);
            token.ThrowIfCancellationRequested();
            Directory.Move(dir,root);
        } finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
    }
    internal static byte[] Wav(byte[] pcm) {
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream)) {
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36+pcm.Length);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(16000); w.Write(32000); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length); w.Write(pcm);
            return stream.ToArray();
        }
    }
    public static async Task<string> Decode(byte[] pcm,CancellationToken token) {
        string name=Guid.NewGuid().ToString("N")+".wav";
        string path=Path.Combine(root,name);
        try {
            token.ThrowIfCancellationRequested();
            File.WriteAllBytes(path,Wav(pcm));
            return await Transcribe(name,token);
        } finally { File.Delete(path); }
    }
    static async Task<string> Transcribe(string name,CancellationToken token) {
        var info=new ProcessStartInfo(Cli,"-m model.bin -l pt -nt -np -t 4 --prompt \"Em português brasileiro. Cancelar, parar, abrir, calcular, calculadora.\" -f "+name) {
            WorkingDirectory=root,UseShellExecute=false,
            RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.UTF8
        };
        token.ThrowIfCancellationRequested();
        using(var p=Process.Start(info))
        using(token.Register(delegate {
            try { if(!p.HasExited) p.Kill(); } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
        })) {
            var output=p.StandardOutput.ReadToEndAsync();
            var errors=p.StandardError.ReadToEndAsync();
            string words=(await output).Trim();
            string diagnostic=await errors;
            p.WaitForExit();
            token.ThrowIfCancellationRequested();
            if(diagnostic.Contains("failed to read audio") || diagnostic.Contains("failed to open audio"))
                throw new InvalidDataException("O Whisper não conseguiu ler o áudio local.");
            if(p.ExitCode!=0) throw new InvalidDataException("O Whisper não iniciou. Verifique o Microsoft Visual C++ Redistributable x64. Código "+p.ExitCode);
            if(words.StartsWith("[") || words.StartsWith("(") || words.Length>2000) return "";
            return NormalizeCommand(words);
        }
    }
    // Only normalize standalone launch requests, never words inside dictated content.
    internal static string NormalizeCommand(string words) {
        var match=System.Text.RegularExpressions.Regex.Match(words,
            @"^(?:abra|abre|abrir|inicie|iniciar),? +(?>[oa] +)?(calculador|calculadora|bloco de nota|bloco de notas|explorador de arquivo|explorador de arquivos)[.!?]?$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if(!match.Success) return words;
        var name=match.Groups[1].Value.ToLowerInvariant();
        if(name.StartsWith("calculador")) return "Abra a Calculadora.";
        if(name.StartsWith("bloco")) return "Abra o Bloco de Notas.";
        return "Abra o Explorador de Arquivos.";
    }
    internal static int Peak(byte[] data) {
        int peak=0;
        for(int i=0;i+1<data.Length;i+=2) peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(data,i)));
        return Math.Min(100,peak/100);
    }
    // Frames of 100 ms. Retain the start of each utterance and end after a pause.
    internal sealed class Segment {
        readonly System.Collections.Generic.Queue<byte[]> pre=new System.Collections.Generic.Queue<byte[]>();
        readonly MemoryStream audio=new MemoryStream();
        int loud,quiet;
        public bool Active { get { return audio.Length>0; } }
        public byte[] Feed(byte[] data) {
            double energy=0;
            for(int i=0;i+1<data.Length;i+=2) {
                double sample=BitConverter.ToInt16(data,i);
                energy+=sample*sample;
            }
            bool speech=energy>data.Length*0.5*240*240;
            if(!Active) {
                pre.Enqueue(data);
                if(pre.Count>5) pre.Dequeue();
                loud=speech?loud+1:0;
                if(loud<2) return null;
                // Give Whisper the same 300 ms pre-roll even if speech starts immediately.
                for(int pad=pre.Count;pad<5;pad++) audio.Write(new byte[3200],0,3200);
                while(pre.Count>0) { var block=pre.Dequeue(); audio.Write(block,0,block.Length); }
                return null;
            }
            audio.Write(data,0,data.Length);
            quiet=speech?0:quiet+1;
            if(quiet<7 && audio.Length<32000*25) return null;
            byte[] bytes=audio.ToArray();
            audio.SetLength(0);
            quiet=loud=0;
            return bytes;
        }
    }
    public static void Listen(Action<int,string,bool> report,Func<bool> muted,CancellationToken token) {
        using(var mic=new Microphone())
        using(var active=CancellationTokenSource.CreateLinkedTokenSource(token)) {
            report(0,"",false);
            var timer=Stopwatch.StartNew();
            var segment=new Segment();
            Task<string> words=null;
            bool superseded=false;
            try {
                while(!token.IsCancellationRequested) {
                    if(words!=null && words.IsCompleted) {
                        var text=words.GetAwaiter().GetResult();
                        if(!superseded) report(0,text,true);
                        words=null;
                    }
                    var data=mic.Poll();
                    if(data==null) {
                        if(timer.ElapsedMilliseconds>5000) throw new InvalidDataException("Sem áudio. Verifique a entrada padrão e as permissões do microfone.");
                        Thread.Sleep(10); continue;
                    }
                    timer.Restart();
                    if(muted()) {segment=new Segment(); continue;}
                    bool before=segment.Active;
                    var pcm=segment.Feed(data);
                    if(!before && segment.Active) {
                        superseded=true;
                        report(Peak(data),"Detectei fala…",false);
                    } else report(Peak(data),"",false);
                    if(pcm!=null) {
                        if(words!=null) words.GetAwaiter().GetResult();
                        superseded=false;
                        report(0,"Transcrevendo…",false);
                        words=Decode(pcm,active.Token);
                    }
                }
            } finally { active.Cancel(); }
        }
    }
    public static bool StopWord(string words) {
        switch(words.Trim().TrimEnd('!', '.', '?', ',').ToLowerInvariant()) {
            case "pare": case "parar": case "cancela": case "cancelar": case "para": case "pare agora": case "pode parar": return true;
            default: return false;
        }
    }
    public static void Speak(string message,CancellationToken token) {
        var type=Type.GetTypeFromProgID("SAPI.SpVoice",true);
        var speaker=Activator.CreateInstance(type);
        var invoke=System.Reflection.BindingFlags.InvokeMethod;
        try {
            token.ThrowIfCancellationRequested();
            type.InvokeMember("Speak",invoke,null,speaker,new object[]{message,17});
            while(!(bool)type.InvokeMember("WaitUntilDone",invoke,null,speaker,new object[]{100})) {
                if(token.IsCancellationRequested) { type.InvokeMember("Speak",invoke,null,speaker,new object[]{"",3}); break; }
            }
        } finally { Marshal.FinalReleaseComObject(speaker); }
    }
}
