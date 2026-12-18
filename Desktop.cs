using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Desktop {
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flag);
    internal static void ValidateOwner(IntPtr hwnd,Point point) {
        if(GetAncestor(WindowFromPoint(point),2)!=hwnd)
            throw new InvalidDataException("Outra janela cobre o alvo. A ação foi interrompida.");
    }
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
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int command);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    internal static bool Local(string request,IntPtr window,Rectangle area,CancellationToken token) {
        string words=request.Trim().TrimEnd('!','.').ToLowerInvariant();
        Check(window,area,token);
        switch(words) {
            case "maximize a janela": case "maximize essa janela": return ShowWindowAsync(window,3);
            case "minimize a janela": case "minimize essa janela": return ShowWindowAsync(window,6);
            case "aumente o volume": Send(Key(175,false),Key(175,true)); return true;
            case "diminua o volume": Send(Key(174,false),Key(174,true)); return true;
            case "abra uma nova aba": case "volte à página anterior": case "avance uma página":
                GetWindowThreadProcessId(window,out int pid);
                using(var process=System.Diagnostics.Process.GetProcessById(pid)) {
                    if(process.ProcessName.ToLowerInvariant() is not ("chrome" or "firefox" or "msedge" or "brave" or "opera"))
                        return false;
                    Check(window,area,token);
                    if(words=="abra uma nova aba") Combo(17,84);
                    else Combo(18,words.StartsWith("volte")?37:39);
                    return true;
                }
        }
        return false;
    }
    static void Combo(int mod,int code) {
        Send(Key(mod,false),Key(code,false),Key(code,true),Key(mod,true));
    }
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr dest,int dx,int dy,int dw,int dh,
        IntPtr source,int sx,int sy,int sw,int sh,uint op);

    // Downsample directly from the desktop DC. Never encode or persist these previews.
    internal static byte[] Preview(Rectangle bounds) {
        const int w=80,h=45;
        using(var map=new Bitmap(w,h)) {
            using(var g=Graphics.FromImage(map)) {
                IntPtr dest=g.GetHdc();
                try {
                    IntPtr source=GetDC(IntPtr.Zero);
                    if(source==IntPtr.Zero) return null;
                    try {
                        if(!StretchBlt(dest,0,0,w,h,source,bounds.X,bounds.Y,bounds.Width,bounds.Height,0x00CC0020))
                            return null;
                    } finally { ReleaseDC(IntPtr.Zero,source); }
                } finally { g.ReleaseHdc(dest); }
            }
            var gray=new byte[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                var c=map.GetPixel(x,y);
                gray[y*w+x]=(byte)((c.R+2*c.G+c.B)/4);
            }
            return gray;
        }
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
        if(window==IntPtr.Zero || GetForegroundWindow()!=window ||
            (Screen.FromHandle(window).Bounds!=bounds && ScreenCapture.WindowRect(window)!=bounds))
        {
#if TESTS
            Console.WriteLine("Focus expected={0} actual={1} from={2}",window,GetForegroundWindow(),Environment.StackTrace);
#endif
            throw new InvalidDataException("O foco mudou ou está fora da área escolhida. Revise e tente de novo.");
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
