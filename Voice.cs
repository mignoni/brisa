using System;
using System.Runtime.InteropServices;
using System.Threading;

static class Voice {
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
