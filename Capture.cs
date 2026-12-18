using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Media;
using WinRT;

// The window mode never falls back to a monitor capture.
sealed class ScreenCapture : IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int Left,Top,Right,Bottom; }
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out Rect rect,int size);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter,int driver,IntPtr software,uint flags,
        IntPtr levels,uint count,uint sdk,out IntPtr device,out int level,out IntPtr context);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi,out IntPtr device);
    [DllImport("combase.dll",CharSet=CharSet.Unicode)] static extern int WindowsCreateString(string text,int length,out IntPtr h);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr cls,ref Guid iid,out IntPtr factory);
    public static Rectangle WindowRect(IntPtr hwnd) {
        if(DwmGetWindowAttribute(hwnd,9,out var r,16)!=0 || r.Right<=r.Left || r.Bottom<=r.Top)
            throw new InvalidDataException("Não consegui medir a janela ativa.");
        return Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
    }
    static unsafe GraphicsCaptureItem Item(IntPtr hwnd,bool single) {
        const string name="Windows.Graphics.Capture.GraphicsCaptureItem";
        Guid interop=new("3628e81b-3cac-4c60-b7f4-23ce0e0c3356"), iid=new("79c3f95b-31f7-4ec2-a464-632ef5d30760");
        Marshal.ThrowExceptionForHR(WindowsCreateString(name,name.Length,out var cls));
        IntPtr factory=0,ptr=0;
        try {
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(cls,ref interop,out factory));
            var create=(delegate* unmanaged[Stdcall]<IntPtr,IntPtr,Guid*,IntPtr*,int>)(*(IntPtr**)factory)[single?3:4];
            Marshal.ThrowExceptionForHR(create(factory,single?hwnd:MonitorFromWindow(hwnd,2),&iid,&ptr));
            return MarshalInterface<GraphicsCaptureItem>.FromAbi(ptr);
        } finally {
            if(ptr!=0) Marshal.Release(ptr);
            if(factory!=0) Marshal.Release(factory);
            WindowsDeleteString(cls);
        }
    }
    static IDirect3DDevice Device() {
        Marshal.ThrowExceptionForHR(D3D11CreateDevice(0,1,0,32,0,0,7,out var d,out _,out var ctx));
        IntPtr dxgi=0,win=0;
        try {
            var iid=new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d,ref iid,out dxgi));
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi,out win));
            return MarshalInterface<IDirect3DDevice>.FromAbi(win);
        } finally {
            if(win!=0) Marshal.Release(win);
            if(dxgi!=0) Marshal.Release(dxgi);
            Marshal.Release(ctx); Marshal.Release(d);
        }
    }
    const DirectXPixelFormat Format=DirectXPixelFormat.B8G8R8A8UIntNormalized;
    IDirect3DDevice device;
    Direct3D11CaptureFramePool pool;
    GraphicsCaptureSession session;
    GraphicsCaptureItem item;
    IntPtr owner;
    Rectangle area;
    bool failed;
    public string Mode=>pool!=null?"GPU":"GDI";
    public bool Single {get;init;}
    public void Dispose() {
        session?.Dispose(); session=null;
        pool?.Dispose(); pool=null;
        device?.Dispose(); device=null;
        item=null;
    }
    void Start(IntPtr window,Rectangle bounds) {
        if(pool!=null && owner==window && area==bounds) return;
        Dispose();
        if(!GraphicsCaptureSession.IsSupported()) throw new NotSupportedException();
        owner=window; area=bounds;
        device=Device(); item=Item(window,Single);
        pool=Direct3D11CaptureFramePool.CreateFreeThreaded(device,Format,2,item.Size);
        session=pool.CreateCaptureSession(item);
        session.IsCursorCaptureEnabled=false;
        session.StartCapture();
    }
    public byte[] Read(IntPtr window,Rectangle bounds,CancellationToken token) {
        token.ThrowIfCancellationRequested();
        if(window!=Desktop.GetForegroundWindow()) throw new InvalidDataException("A janela ativa mudou.");
        if(!failed) {
            try {
                Start(window,bounds);
                return Encode(token).GetAwaiter().GetResult();
            } catch(OperationCanceledException) {throw;}
            catch(Exception) { Dispose(); failed=true; }
        }
        if(Single) throw new InvalidDataException("Não foi possível capturar somente esta janela. Verifique a GPU e o acesso à captura no Windows.");
        return Desktop.Capture(bounds);
    }
    async Task<byte[]> Encode(CancellationToken token) {
        // Drop queued frames captured before this observation.
        for(int i=0;i<2;i++) {
            using var stale=pool.TryGetNextFrame();
            if(stale==null) break;
        }
        Direct3D11CaptureFrame frame=null;
        for(int n=0;n<40 && frame==null;n++) {
            frame=pool.TryGetNextFrame();
            if(frame==null) await Task.Delay(10,token).ConfigureAwait(false);
        }
        using(frame) {
            if(frame==null || Math.Abs(frame.ContentSize.Width-area.Width)>2 || Math.Abs(frame.ContentSize.Height-area.Height)>2)
                throw new InvalidDataException();
            double ratio=Math.Min(1,1600.0/Math.Max(area.Width,area.Height));
            int w=Math.Max(2,(int)(area.Width*ratio)), h=Math.Max(2,(int)(area.Height*ratio));
            using var input=VideoFrame.CreateWithDirect3D11Surface(frame.Surface);
            using var scaled=VideoFrame.CreateAsDirect3D11SurfaceBacked(Format,w,h,device);
            await input.CopyToAsync(scaled).AsTask(token).ConfigureAwait(false);
            using var pixels=await SoftwareBitmap.CreateCopyFromSurfaceAsync(scaled.Direct3DSurface).AsTask(token).ConfigureAwait(false);
            byte[] raw=new byte[w*h*4];
            pixels.CopyToBuffer(raw.AsBuffer());
            using var bitmap=new System.Drawing.Bitmap(w,h,PixelFormat.Format32bppRgb);
            var data=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,bitmap.PixelFormat);
            try { Marshal.Copy(raw,0,data.Scan0,raw.Length); } finally { bitmap.UnlockBits(data); }
            using var output=new MemoryStream();
            bitmap.Save(output,System.Drawing.Imaging.ImageFormat.Jpeg);
            return output.ToArray();
        }
    }
}
