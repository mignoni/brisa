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

sealed class Voice : IDisposable {
    const string RuntimeUrl="https://files.pythonhosted.org/packages/c0/4c/deb0861f7da9696f8a255f1731bb73e9412cca29c4b3888a3fcb2a930a59/vosk-0.3.45-py3-none-win_amd64.whl";
    const string RuntimeHash="6994ddc68556c7e5730c3b6f6bad13320e3519b13ce3ed2aa25a86724e7c10ac";
    const string ModelUrl="https://alphacephei.com/vosk/models/vosk-model-small-pt-0.3.zip";
    const string ModelHash="6e1ce909032e1afa7a88e68a3d628ecafff302bdf195befab308826c395e93b7";
    static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Brisa","voz-045-pt03");
    static string Library { get { return Path.Combine(root,"vosk","libvosk.dll"); } }
    public static bool Installed { get { return File.Exists(Library) && File.Exists(Path.Combine(root,"vosk-model-small-pt-0.3","final.mdl")); } }
    static async Task Fetch(string url,string hash,string dir,CancellationToken token) {
        string zip=Path.Combine(dir,"download.zip");
        using(var client=new WebClient())
        using(token.Register(client.CancelAsync)) {
            token.ThrowIfCancellationRequested();
            await client.DownloadFileTaskAsync(new Uri(url),zip);
        }
        token.ThrowIfCancellationRequested();
        using(var sha=SHA256.Create())
        using(var file=File.OpenRead(zip))
            if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=hash)
                throw new InvalidDataException("O pacote de voz não passou na verificação SHA-256.");
        ZipFile.ExtractToDirectory(zip,dir);
        File.Delete(zip);
    }
    public static async Task Install(CancellationToken token) {
        if(Installed) return;
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var dir=Directory.CreateDirectory(root+"-"+Guid.NewGuid().ToString("N")).FullName;
        try {
            await Fetch(RuntimeUrl,RuntimeHash,dir,token);
            await Fetch(ModelUrl,ModelHash,dir,token);
            token.ThrowIfCancellationRequested();
            Directory.Move(dir,root);
        } finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
    }
    const CallingConvention C=CallingConvention.Cdecl;
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibraryEx(string path,IntPtr file,int flags);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern IntPtr vosk_model_new(byte[] path);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern void vosk_model_free(IntPtr model);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern IntPtr vosk_recognizer_new(IntPtr model,float sampleRate);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern void vosk_recognizer_free(IntPtr rec);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern int vosk_recognizer_accept_waveform(IntPtr rec,byte[] data,int count);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern IntPtr vosk_recognizer_result(IntPtr rec);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern IntPtr vosk_recognizer_partial_result(IntPtr rec);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern void vosk_recognizer_reset(IntPtr rec);
    [DllImport("libvosk.dll",CallingConvention=C)] static extern void vosk_set_log_level(int level);
    static IntPtr module;
    IntPtr model,recognizer;
    public Voice() {
        if(module==IntPtr.Zero) module=LoadLibraryEx(Library,IntPtr.Zero,0x1100);
        if(module==IntPtr.Zero) throw new InvalidDataException("Não foi possível carregar o Vosk x64. Erro "+Marshal.GetLastWin32Error()+".");
        vosk_set_log_level(-1);
        model=vosk_model_new(Encoding.UTF8.GetBytes(Path.Combine(root,"vosk-model-small-pt-0.3")+"\0"));
        if(model!=IntPtr.Zero) recognizer=vosk_recognizer_new(model,16000);
        if(recognizer==IntPtr.Zero) { Dispose(); throw new InvalidDataException("Falha ao abrir o modelo de voz em português."); }
    }
    public void Dispose() {
        if(recognizer!=IntPtr.Zero) vosk_recognizer_free(recognizer);
        if(model!=IntPtr.Zero) vosk_model_free(model);
        recognizer=model=IntPtr.Zero;
    }
    [DataContract] class Result {
        [DataMember] public string text {get;set;}
        [DataMember] public string partial {get;set;}
    }
    static string Read(IntPtr ptr) {
        if(ptr==IntPtr.Zero) return "";
        int n=0;
        while(n<65536 && Marshal.ReadByte(ptr,n)!=0) n++;
        byte[] bytes=new byte[n];
        Marshal.Copy(ptr,bytes,0,n);
        var result=Brain.Read<Result>(Encoding.UTF8.GetString(bytes));
        return (result.text??result.partial??"").Trim();
    }
    public string Decode(byte[] bytes,out bool final) {
        int status=vosk_recognizer_accept_waveform(recognizer,bytes,bytes.Length);
        if(status<0) throw new InvalidDataException("Erro ao reconhecer o áudio.");
        final=status==1;
        return Read(final?vosk_recognizer_result(recognizer):vosk_recognizer_partial_result(recognizer));
    }
    internal static int Peak(byte[] data) {
        int peak=0;
        for(int i=0;i+1<data.Length;i+=2) peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(data,i)));
        return Math.Min(100,peak/100);
    }
    public static void Listen(Action<int,string,bool> report,Func<bool> muted,CancellationToken token) {
        using(var voice=new Voice())
        using(var mic=new Microphone()) {
            report(0,"",false);
            bool reset=false;
            var timer=Stopwatch.StartNew();
            while(!token.IsCancellationRequested) {
                var data=mic.Poll();
                if(data==null) {
                    if(timer.ElapsedMilliseconds>5000) throw new InvalidDataException("O microfone não está fornecendo áudio. Verifique a entrada padrão e as permissões.");
                    Thread.Sleep(15); continue;
                }
                timer.Restart();
                if(muted()) { reset=true; continue; }
                if(reset) { vosk_recognizer_reset(voice.recognizer); reset=false; }
                bool final;
                var words=voice.Decode(data,out final);
                report(Peak(data),words,final);
            }
        }
    }
    public static bool StopWord(string words) {
        switch(words.Trim().ToLowerInvariant()) {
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
