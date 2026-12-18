using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class SingleInstance {
    internal const string EditorTitle="Brisa   •   Assistente para Windows";
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindow(string type,string title);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr window);

    // Older releases keep a hidden editor even when only the bar is visible.
    static bool LegacyRunning() {
        var editor=FindWindow(null,EditorTitle);
        if(editor==IntPtr.Zero) return false;
        GetWindowThreadProcessId(editor,out uint owner);
        if(owner==0 || owner==Environment.ProcessId) return false;
        if(IsWindowVisible(editor)) SetForegroundWindow(editor);
        else {
            var bar=FindWindow(null,"Brisa");
            GetWindowThreadProcessId(bar,out uint other);
            if(other==owner && IsWindowVisible(bar)) SetForegroundWindow(bar);
        }
        MessageBox.Show("Outra versão do Brisa já está aberta. Feche-a pelo × antes de abrir esta versão.",
            "Brisa já está aberto",MessageBoxButtons.OK,MessageBoxIcon.Information);
        return true;
    }

    internal static void Run(Action<EventWaitHandle> start) {
        // Serialize startup across the desktop, including launches under another account.
        using var gate=new Mutex(false,@"Local\Brisa.Mignoni.Instance");
        using var identity=System.Security.Principal.WindowsIdentity.GetCurrent();
        string name=@"Local\Brisa.Mignoni.Launch."+identity.User.Value;
        bool acquired;
        try { acquired=gate.WaitOne(0); }
        catch(AbandonedMutexException) { acquired=true; }
        if(!acquired) {
            // The winner might still be creating the notification event.
            for(int i=0;i<40;i++) {
                if(EventWaitHandle.TryOpenExisting(name,out var existing)) {
                    using(existing) existing.Set();
                    return;
                }
                Thread.Sleep(25);
            }
            return;
        }
        try {
            using var signal=new EventWaitHandle(false,EventResetMode.AutoReset,name,out bool first);
            if(!first) { signal.Set(); return; } // Compatible with 1.0.4.
            if(!LegacyRunning()) start(signal);
        } finally { gate.ReleaseMutex(); }
    }
}
