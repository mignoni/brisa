using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;

[DataContract]
class Automatic {
    [DataMember(IsRequired=true)] public Step step;
    [DataMember(IsRequired=true)] public bool safe;
    public const string Apps="notepad,calc,paint,explorer,settings,browser";
    public static string Schema() {
        return "{\"type\":\"object\",\"additionalProperties\":false,\"required\":[\"safe\",\"step\"],\"properties\":{\"safe\":{\"type\":\"boolean\"},\"step\":"+
            Brain.Schema(false).Replace("\"done\"","\"done\",\"ask\",\"open\",\"note\",\"find\",\"clickType\"")+"}}";
    }
    public static string Instructions() {
        return " Modo automático sem revisão. safe deve ser true somente para ações reversíveis de baixo risco. "+
            "Para enviar, publicar, excluir, confirmar compras, alterar contas, lidar com credenciais, executar código, ou se houver risco, marque safe=false e explique o que o usuário deve fazer manualmente. "+
            "Se precisar de um detalhe, use ask com a pergunta. Não use terminais, Executar, scripts ou atalhos de sistema para contornar limites. "+
            "Prefira ações combinadas: open abre um app pelo value exato dentre "+Apps+"; note abre nova nota e insere value em uma ação; find faz Ctrl+F e digita value; clickType clica em campo vazio em x,y e insere value. "+
            "Para outros aplicativos use start, pesquise pelo nome no menu e clique no resultado visualmente confirmado. Não digite comandos ou URLs executáveis. "+
            "Use done quando o resultado for visível. Mensagens curtas em português, adequadas para serem lidas em voz alta.";
    }
    public static Step Parse(string json,Decision decision=null) {
        var plan=Brain.Read<Automatic>(json);
        if(plan==null || plan.step==null) throw new InvalidDataException("Resposta automática incompleta.");
        Step s=plan.step;
        if(!plan.safe) return new Step {action="done",value="",message="Pausa de segurança. "+s.message};
        if(decision!=null && Array.IndexOf(decision.Actions,s.action)>=0 && s.action is ("visual" or "inventory" or "organize" or "rank" or "columns" or "pie" or "to_pie" or "to_columns")) {
            if(string.IsNullOrWhiteSpace(s.message) || s.message.Length>500 || s.value==null || s.value.Length>2)
                throw new InvalidDataException("Argumentos da ferramenta inválidos.");
            return s;
        }
        s.Check(true);
        if(s.action=="open" && Array.IndexOf(Apps.Split(','),s.value)<0)
            throw new InvalidDataException("Aplicativo sem atalho direto.");
        return s;
    }
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
    public static void Guard(IntPtr window) {
        int id;
        GetWindowThreadProcessId(window,out id);
        using(var p=Process.GetProcessById(id)) {
            string name=p.ProcessName.ToLowerInvariant();
            if(Array.IndexOf(new[]{"cmd","powershell","pwsh","windowsterminal","openconsole","conhost","regedit","consent","credentialuibroker","brisa"},name)>=0 ||
                p.MainWindowTitle=="Executar" || p.MainWindowTitle=="Run")
                throw new InvalidDataException("Modo automático pausado nesta janela. Ative um aplicativo comum.");
        }
    }
    static void Open(string name) {
        string file;
        switch(name) {
            case "notepad": file="notepad.exe"; break;
            case "calc": file="calc.exe"; break;
            case "paint": file="mspaint.exe"; break;
            case "explorer": file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"); break;
            case "settings": file="ms-settings:"; break;
            case "browser": file="https://www.google.com/"; break;
            default: throw new InvalidDataException("Atalho inválido.");
        }
        bool uri=name=="settings" || name=="browser";
        using(Process.Start(new ProcessStartInfo(uri?file:Path.Combine(Environment.SystemDirectory,file)){UseShellExecute=uri})) {}
    }
    public static async Task Execute(Step s,Rectangle screen,IntPtr window,CancellationToken token) {
        s.Check(true);
        Desktop.Check(window,screen,token);
        Guard(window);
        if(s.action=="open") { Open(s.value); return; }
        if(s.action=="note") { await Note.Write(s.value,token); return; }
        if(s.action=="find" || s.action=="clickType") {
            bool find=s.action=="find";
            var first=new Step { action=find?"key":"click",value=find?"ctrl+f":"",message=s.message,x=s.x,y=s.y };
            await Desktop.Act(first,screen,window,token);
            await Task.Delay(190,token);
            Guard(window);
            s=new Step {action="type",value=s.value,message=s.message};
        }
        if(s.action=="type") await Hybrid.CheckInput(token);
        await Desktop.Act(s,screen,window,token);
    }
}
