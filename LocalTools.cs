using System;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Brisa {
    readonly Routines routines=new();
    Downloads undo;
    System.Windows.Forms.Timer reminder;
    void ClearReminder() {
        reminder?.Stop();
        reminder?.Dispose();
        reminder=null;
    }
    async Task<string> LocalTools(string input,IntPtr w,Rectangle area,CancellationToken token) {
        string text=Workspace.Words(input),words=text.ToLowerInvariant();
        if(words=="desfaça a organização de downloads" || words=="desfazer organização de downloads")
            return undo?.HasUndo==true?await Task.Run(()=>undo.Undo(token),token):"Nenhuma organização para desfazer nesta sessão.";
        if(words=="consulte a integração local") return await LocalMcp.Query(token);
        if(words=="cancelar lembrete") {
            ClearReminder();
            return "Lembrete cancelado.";
        }
        var m=Regex.Match(text,@"^lembre-me (em|a cada) (\d{1,3}) minutos? de (.{1,120})$",RegexOptions.IgnoreCase);
        if(m.Success && int.Parse(m.Groups[2].Value)>0) {
            ClearReminder();
            reminder=new System.Windows.Forms.Timer{Interval=60000*int.Parse(m.Groups[2].Value)};
            reminder.Tick+=delegate {
                if(busy) return;
                if(m.Groups[1].Value.Equals("em",StringComparison.OrdinalIgnoreCase)) ClearReminder();
                ShowReply("Lembrete • "+m.Groups[3].Value);
            };
            reminder.Start();
            return "Lembrete visual programado enquanto o Brisa estiver aberto.";
        }
        var locate=Regex.Match(words,@"^localize a palavra ([\p{L}\d]{1,40})$");
        if(locate.Success || words=="leia a tela localmente" || words=="leia a janela localmente") {
            if(compact) bar.Opacity=0;
            try {
                await Task.Delay(60,token);
                using var capture=new ScreenCapture{Single=WindowOnly || words.Contains("janela")};
                var rect=capture.Single?ScreenCapture.WindowRect(w):area;
                Desktop.Check(w,rect,token);
                var bytes=capture.Read(w,rect,token);
                if(locate.Success) {
                    var point=await Vision.Locate(bytes,locate.Groups[1].Value,rect,token);
                    Desktop.Check(w,rect,token);
                    if(point==null) return "Não achei uma ocorrência única.";
                    using var hint=new Hint();
                    hint.Present(rect,"BRISA","Texto localizado","F9   Fechar",point);
                    await Task.Delay(3000,token);
                    return "Indicação concluída.";
                }
                return Documents.Limit(await Vision.Read(bytes,token));
            } finally { RestoreBar(); }
        }
        if(words=="leia a área de transferência" || words=="leia o arquivo copiado" || words=="leia a imagem copiada")
            return await Documents.ClipboardRequest(words,token);
        m=Regex.Match(text,@"^procure (?:nos arquivos|no windows) (.+)$",RegexOptions.IgnoreCase);
        if(m.Success) return Workspace.Search(m.Groups[1].Value);
        m=Regex.Match(text,@"^crie (?:um|uma) (documento|apresentação|planilha|e-mail|email|compromisso) com o texto (.{1,1500})$",RegexOptions.IgnoreCase);
        if(m.Success) return Documents.Draft(m.Groups[1].Value.ToLowerInvariant(),m.Groups[2].Value);
        var reply=routines.Command(words,out var sequence);
        if(reply!=null) {
            if(sequence==null) return reply;
            foreach(string command in sequence) {
                Desktop.Check(w,area,token);
                Automatic.Guard(w);
                var shortcut=Hybrid.Shortcut(command);
                if(shortcut!=null) {
                    await Automatic.Execute(shortcut,area,w,token);
                    if(shortcut.action=="open") {
                        for(int i=0;i<30 && Desktop.GetForegroundWindow()==w;i++) await Task.Delay(80,token);
                        var next=Desktop.GetForegroundWindow();
                        if(w==next || WindowOnly) return "Abertura solicitada. Confira a janela antes de continuar.";
                        w=next;
                        area=Screen.FromHandle(w).Bounds;
                    }
                } else if(!Desktop.Local(command,w,area,token) && await Workspace.Window(command,w,WindowOnly,token)==null)
                    return "Rotina interrompida. Confira o aplicativo ativo.";
                await Task.Delay(120,token);
            }
            return reply;
        }
        return await Workspace.Window(text,w,WindowOnly,token);
    }
}
