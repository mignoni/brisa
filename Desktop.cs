using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Desktop {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern uint SendInput(uint n,Input[] data,int size);
    [StructLayout(LayoutKind.Sequential)]
    struct Input { public uint type; public Data data; }
    [StructLayout(LayoutKind.Explicit)]
    struct Data {
        [FieldOffset(0)] public MouseSize size;
        [FieldOffset(0)] public ushort key;
        [FieldOffset(2)] public ushort scan;
        [FieldOffset(4)] public uint keyFlags;
        [FieldOffset(8)] public int wheel;
        [FieldOffset(12)] public uint mouseFlags;
    }
    // Native MOUSEINPUT occupies 32 bytes on x64. Build for x64 only.
    [StructLayout(LayoutKind.Sequential)]
    struct MouseSize { public int x,y,delta,flags,time; public IntPtr extra; }
    static void Send(params Input[] inputs) {
        if(SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(Input)))!=inputs.Length)
            throw new InvalidDataException("O Windows bloqueou a entrada. Confira o aplicativo ativo.");
    }
    static Input Key(int code,bool up,bool unicode=false) {
        return new Input { type=1,data=new Data { key=(ushort)(unicode?0:code), scan=(ushort)(unicode?code:0),
            keyFlags=(uint)((up?2:0)|(unicode?4:code>=35 && code<=40?1:0)) } };
    }
    static Input Mouse(uint flags,int delta=0) {
        return new Input { data=new Data {mouseFlags=flags,wheel=delta} };
    }
    static void Combo(int mod,int code) {
        Send(Key(mod,false),Key(code,false),Key(code,true),Key(mod,true));
    }
    public static byte[] Capture(Rectangle bounds) {
        using(var screen=new Bitmap(bounds.Width,bounds.Height))
        using(var g=Graphics.FromImage(screen))
        using(var stream=new MemoryStream()) {
            g.CopyFromScreen(bounds.Location,Point.Empty,bounds.Size);
            double scale=Math.Min(1,1600.0/Math.Max(bounds.Width,bounds.Height));
            using(var small=new Bitmap(screen,(int)(bounds.Width*scale),(int)(bounds.Height*scale)))
                small.Save(stream,ImageFormat.Jpeg);
            return stream.ToArray();
        }
    }
    public static Point Target(Rectangle bounds,Step step) {
        return new Point(bounds.X+(bounds.Width-1)*step.x/1000,bounds.Y+(bounds.Height-1)*step.y/1000);
    }
    public static void Check(IntPtr window,Rectangle bounds,CancellationToken token) {
        token.ThrowIfCancellationRequested();
        if(window==IntPtr.Zero || GetForegroundWindow()!=window || Screen.PrimaryScreen.Bounds!=bounds ||
            Screen.FromHandle(window).Bounds!=bounds)
        {
#if TESTS
            Console.WriteLine("Focus expected={0} actual={1} from={2}",window,GetForegroundWindow(),Environment.StackTrace);
#endif
            throw new InvalidDataException("O foco mudou ou está fora do monitor principal. Revise e tente de novo.");
        }
        foreach(int key in new[]{16,17,18,91,92,119,120})
            if(GetAsyncKeyState(key)<0) throw new InvalidDataException("Solte as teclas antes de continuar.");
    }
    public static async Task Act(Step step,Rectangle bounds,IntPtr window,CancellationToken token) {
        step.Check();
        Check(window,bounds,token);
        if(step.action=="type") {
            for(int start=0;start<step.value.Length;) {
                int end=Math.Min(start+24,step.value.Length);
                if(end<step.value.Length && Char.IsHighSurrogate(step.value[end-1])) end++;
                var batch=new Input[(end-start)*2];
                int index=0;
                while(start<end) {
                    char c=step.value[start++];
                    batch[index++]=Key(c,false,true);
                    batch[index++]=Key(c,true,true);
                }
                Check(window,bounds,token);
                Send(batch);
                await Task.Delay(8,token);
            }
        } else if(step.action=="key") {
            int i=Array.IndexOf(Step.Keys,step.value);
            int code=new[]{13,9,27,8,37,38,39,40,36,35,32,65,70,76,90,9,91}[i];
            if(i>=11 && i<=15) Combo(i==15?18:17,code);
            else Send(Key(code,false),Key(code,true));
        } else if(step.Pointer && step.action!="point") {
            Point p=Target(bounds,step);
            if(!SetCursorPos(p.X,p.Y) || Cursor.Position!=p) throw new InvalidDataException("Cursor indisponível.");
            Check(window,bounds,token);
            switch(step.action) {
                case "click": Send(Mouse(2),Mouse(4)); break;
                case "double": Send(Mouse(2),Mouse(4),Mouse(2),Mouse(4)); break;
                case "right": Send(Mouse(8),Mouse(16)); break;
                case "scroll": Send(Mouse(2048,step.value=="up"?360:-360)); break;
            }
        } else throw new InvalidDataException("Ação não permitida.");
    }
}
