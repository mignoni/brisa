using System;
using System.IO;
using System.Runtime.InteropServices;
class Tests {
    static void Assert(bool ok) { if(!ok) throw new Exception("Falha no teste"); }
    static void Reject(Action check) {
        try { check(); } catch(InvalidDataException) { return; }
        throw new Exception("Aceitou ação inválida");
    }
    static void Main() {
        Assert(Marshal.SizeOf(typeof(Desktop).GetNestedType("Input",System.Reflection.BindingFlags.NonPublic))==40);
        var step=new Step{action="type",message="Olá",value="ação",x=1000,y=1000};
        Assert(Codex.AuthenticationFailed("unexpected status 401 Unauthorized"));
        Assert(Codex.AuthenticationFailed("Your access token could not be refreshed"));
        Assert(!Codex.AuthenticationFailed("usage limit"));
        Assert(Codex.OnTarget(new Step{action="point",x=750,y=250}));
        Assert(!Codex.OnTarget(new Step{action="point",x=500,y=500}));
        Assert(!Codex.OnTarget(new Step{action="click",x=750,y=250}));
        string reply=Brain.Json(step);
        Assert(Codex.ChatGPT("warning\nLogged in using ChatGPT\r\n"));
        Assert(!Codex.ChatGPT("Logged in using an API key"));
        Assert(!Codex.ChatGPT("Not logged in"));
        Assert(!Codex.ChatGPT(""));
        Assert(Brain.Parse(reply,false).value=="ação");
        Reject(()=>Brain.Parse(reply,true));
        Assert(Desktop.Target(new System.Drawing.Rectangle(0,0,1920,1080),step)==new System.Drawing.Point(1919,1079));
        step.value="abc\n"; Reject(step.Check);
        step.action="key"; step.value="win+r"; Reject(step.Check);
        step.action="shell"; Reject(step.Check);
        step.action="click"; step.x=-1; Reject(step.Check);
        step.x=1001; Reject(step.Check);
        step.x=0; step.Check();
        Console.WriteLine(Brain.Schema(true));
        Console.WriteLine(Brain.Schema(false));
    }
}
