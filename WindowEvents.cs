using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

// Install on the message-loop thread. Notifications are hints, never proof of a successful action.
sealed class WindowEvents : IDisposable {
    delegate void Changed(IntPtr hook,uint type,IntPtr window,int obj,int child,uint thread,uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,Changed fn,uint process,uint thread,uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    readonly Changed callback;
    readonly IntPtr hook;
    TaskCompletionSource<bool> source;
    public WindowEvents(IntPtr window) {
        GetWindowThreadProcessId(window,out uint pid);
        if(pid==0) return;
        callback=(_,type,h,_,_,_,_)=>{
            if(h!=IntPtr.Zero && type is 0x8002 or 0x8003 or 0x8004 or 0x8005 or 0x8006 or 0x800A or 0x800C or 0x800E)
                source?.TrySetResult(true);
        };
        hook=SetWinEventHook(0x8002,0x800E,IntPtr.Zero,callback,pid,0,2);
    }
    public void Arm()=>source=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public async Task Wait(CancellationToken token) {
        var current=source;
        source=null;
        if(current==null) return;
        var timeout=Task.Delay(180,token);
        if(await Task.WhenAny(current.Task,timeout)==current.Task) await Task.Delay(25,token);
        token.ThrowIfCancellationRequested();
    }
    public void Dispose() { if(hook!=IntPtr.Zero) UnhookWinEvent(hook); GC.KeepAlive(callback); }
}
