using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Local shortcut. No model output or user text is passed to the command line.
static class Note {
    [StructLayout(LayoutKind.Sequential)]
    struct GuiInfo {
        public int size,flags;
        public IntPtr active,focus,capture,menu,move,caret;
        public int left,top,right,bottom;
    }
    delegate bool Visitor(IntPtr hwnd,IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor visit,IntPtr arg);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref GuiInfo info);
    [DllImport("user32.dll")] static extern bool IsChild(IntPtr parent,IntPtr child);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(
        IntPtr hwnd,uint msg,IntPtr arg,string value,uint flags,uint timeout,out IntPtr result);

    static string ClassName(IntPtr hwnd) {
        var name=new StringBuilder(128);
        GetClassName(hwnd,name,name.Capacity);
        return name.ToString();
    }
    static IntPtr Editor(IntPtr window) {
        if(window==IntPtr.Zero || window!=Desktop.GetForegroundWindow() || ClassName(window)!="Notepad") return IntPtr.Zero;
        int pid;
        uint thread=GetWindowThreadProcessId(window,out pid);
        if(thread==0) return IntPtr.Zero;
        var info=new GuiInfo { size=Marshal.SizeOf(typeof(GuiInfo)) };
        if(!GetGUIThreadInfo(thread,ref info) || info.active!=window || !IsChild(window,info.focus)) return IntPtr.Zero;
        string cls=ClassName(info.focus);
        if(cls!="Edit" && cls!="RichEditD2DPT" && cls!="RichEditD2D") return IntPtr.Zero;
        using(var proc=Process.GetProcessById(pid))
            return String.Equals(proc.ProcessName,"notepad",StringComparison.OrdinalIgnoreCase)?info.focus:IntPtr.Zero;
    }
    static long Length(IntPtr editor) {
        IntPtr n;
        if(SendMessageTimeout(editor,14,IntPtr.Zero,null,2,1500,out n)==IntPtr.Zero)
            throw new InvalidDataException("O editor não respondeu. Confira o Bloco de Notas.");
        return n.ToInt64();
    }
    public static async Task Write(string text,CancellationToken token) {
        if(String.IsNullOrWhiteSpace(text) || text.Contains("\0"))
            throw new InvalidDataException("Digite ou dite o texto da nota antes de abrir o Bloco de Notas.");
        var previous=new HashSet<IntPtr>();
        if(!EnumWindows((h,a)=>{previous.Add(h); return true;},IntPtr.Zero))
            throw new InvalidDataException("Não consegui verificar as janelas abertas.");
        token.ThrowIfCancellationRequested();
        using(Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"notepad.exe")) {UseShellExecute=false})) {}
        for(int i=0;i<100;i++) {
            await Task.Delay(100,token);
            var window=Desktop.GetForegroundWindow();
            if(previous.Contains(window)) continue;
            var editor=Editor(window);
            if(editor==IntPtr.Zero) continue;
            await Task.Delay(500,token);
            if(editor!=Editor(window) || Length(editor)!=0)
                throw new InvalidDataException("O foco mudou ou a nota já tem conteúdo. Nada foi inserido.");
            token.ThrowIfCancellationRequested();
            // EM_REPLACESEL targets the verified editor directly and supports Undo.
            IntPtr result;
            if(SendMessageTimeout(editor,0xC2,new IntPtr(1),text,2,2000,out result)==IntPtr.Zero || Length(editor)==0)
                throw new InvalidDataException("Não consegui confirmar a inserção. Confira a nota antes de repetir.");
            return;
        }
        throw new InvalidDataException("Não encontrei uma nova janela vazia do Bloco de Notas. Se ele abriu outra aba, configure-o para abrir em nova janela.");
    }
}
