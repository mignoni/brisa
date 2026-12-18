using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

enum Setup { Checking, Missing, BadPath, Login, Key, Broken, Browser, WebView, Ready, Microphone, Expired }

sealed class ConnectionCard : Panel {
    readonly Label title=new(),detail=new(),mark=new();
    readonly Label[] tests=[new(),new(),new()];
    readonly LinkLabel refresh=new(),more=new();
    bool expanded;
    readonly Font headline,small,icon;
    readonly Color ink=Color.FromArgb(24,36,69);
    internal event Action RefreshRequested;
    internal ConnectionCard(float dpi) {
        DoubleBuffered=true;
        BackColor=Color.White;
        headline=new Font("Segoe UI",18*dpi,FontStyle.Bold,GraphicsUnit.Pixel);
        small=new Font("Segoe UI",13*dpi,GraphicsUnit.Pixel);
        icon=new Font("Segoe MDL2 Assets",20*dpi,GraphicsUnit.Pixel);
        title.Font=headline; title.ForeColor=ink;
        mark.Font=icon; mark.TextAlign=ContentAlignment.MiddleCenter;
        detail.ForeColor=Color.FromArgb(76,89,114);
        detail.UseMnemonic=false;
        refresh.Text="Verificar de novo"; refresh.Font=small;
        refresh.LinkColor=Color.FromArgb(59,66,188);
        refresh.LinkBehavior=LinkBehavior.HoverUnderline;
        refresh.TextAlign=ContentAlignment.MiddleRight;
        refresh.LinkClicked+=delegate { RefreshRequested?.Invoke(); };
        more.Font=small;
        more.LinkColor=Color.FromArgb(72,87,119);
        more.LinkBehavior=LinkBehavior.HoverUnderline;
        more.TextAlign=ContentAlignment.MiddleLeft;
        more.LinkClicked+=delegate { ShowDetails(!expanded); };
        Controls.AddRange([mark,title,detail,refresh,more]);
        foreach(var label in tests) {
            label.Font=small;
            label.TextAlign=ContentAlignment.MiddleCenter;
            Controls.Add(label);
        }
    }
    internal void ShowDetails(bool show) {
        expanded=show;
        more.Text=show?"Voltar":"Ver detalhes";
        detail.Visible=!show;
        foreach(var label in tests) label.Visible=show;
    }
    protected override void OnSizeChanged(EventArgs e) {
        base.OnSizeChanged(e);
        if(Width<1 || Height<1 || title==null) return;
        float u=Width/512f;
        void Place(Control c,int x,int y,int w,int h)=>c.SetBounds((int)(x*u),(int)(y*u),(int)(w*u),(int)(h*u));
        Place(mark,16,13,34,34); Place(title,60,14,430,30);
        Place(refresh,340,104,154,34);
        Place(more,18,104,170,34);
        Place(detail,18,53,478,48);
        for(int i=0;i<3;i++) Place(tests[i],16+i*162,58,156,36);
        var r=new Rectangle(0,0,Width,Height);
        using var path=new GraphicsPath();
        path.AddRoundedRectangle(r,new SizeF(14*u,14*u));
        var old=Region; Region=new Region(path); old?.Dispose();
    }
    public void Render(Setup phase,bool? cli,bool? login,bool? web,bool active) {
        bool wait=phase is Setup.Checking or Setup.Browser, ok=phase==Setup.Ready;
        var accent=ok?Color.FromArgb(7,111,82):wait?Color.FromArgb(59,66,188):Color.FromArgb(154,78,8);
        mark.ForeColor=accent;
        mark.BackColor=ok?Color.FromArgb(223,248,238):wait?Color.Lavender:Color.FromArgb(255,240,212);
        mark.Text=ok?"\uE73E":wait?"\uE895":"\uE7BA";
        (title.Text,detail.Text)=phase switch {
            Setup.Missing=>("Instale o Codex","O Brisa usa o Codex para se conectar ao ChatGPT. Se já instalou, abra o Codex e clique em Verificar de novo."),
            Setup.BadPath=>("Não encontrei o Codex","O endereço salvo para abrir o Codex não funciona. Veja como corrigir nas instruções abaixo."),
            Setup.Broken=>("Não consegui verificar sua conta","Abra o Codex e tente novamente. Se o problema continuar, atualize o aplicativo."),
            Setup.Login or Setup.Key=>("Entre com o ChatGPT","Clique em Entrar com o ChatGPT e siga as instruções no navegador. Depois, volte ao Brisa."),
            Setup.Expired=>("Entre novamente","Não consegui confirmar sua conta do ChatGPT. Entre de novo pelo navegador para continuar."),
            Setup.WebView=>("Falta preparar a voz","Para usar a voz, instale o componente da Microsoft indicado em Ver detalhes."),
            Setup.Microphone=>("Verifique o microfone","Confira se o microfone está conectado e permita que os aplicativos do Windows usem o microfone."),
            Setup.Browser=>("Aguardando você entrar","Termine de entrar no ChatGPT pelo navegador. O Brisa vai verificar a conexão automaticamente."),
            Setup.Ready=>("ChatGPT conectado",active?"Pressione F9 para parar a conversa e desligar o microfone.":"Clique em Iniciar para ligar o microfone e fazer seu pedido."),
            _=>("Só um instante…","Estamos verificando se está tudo pronto para conversar.")
        };
        ShowDetails(false);
        refresh.Enabled=!wait && !active;
        void Badge(int i,string caption,bool? state) {
            var label=tests[i];
            label.Text=(state==true?"✓  ":state==false?"!  ":"·  ")+caption;
            label.AccessibleName=caption+(state==true?" disponível":state==false?" pendente":" não verificado");
            label.ForeColor=state==true?Color.FromArgb(8,103,79):state==false?Color.FromArgb(151,76,0):Color.SlateGray;
            label.BackColor=state==true?Color.FromArgb(232,248,242):state==false?Color.FromArgb(255,242,221):Color.FromArgb(241,244,250);
        }
        Badge(0,"Codex CLI",cli); Badge(1,"Login ChatGPT",login); Badge(2,"WebView2",web);
    }
    protected override void Dispose(bool disposing) {
        if(disposing) { headline?.Dispose(); small?.Dispose(); icon?.Dispose(); }
        base.Dispose(disposing);
    }
}

partial class Brisa {
    internal Setup phase=Setup.Checking;
    ConnectionCard card;
    LinkLabel reconnect;
    bool? cliFound,loggedIn,webFound;
    CancellationTokenSource checking;
    internal static Setup Diagnose(bool installed,bool badPath,Setup auth,bool web) =>
        badPath?Setup.BadPath:!installed?Setup.Missing:auth!=Setup.Ready?auth:!web?Setup.WebView:Setup.Ready;
#if TESTS
    // Fixture data only. Capture the rendered form, never the user's desktop.
    internal void PreviewSetup(Setup state) {
        cliFound=state!=Setup.Missing;
        loggedIn=state==Setup.Missing?null:state==Setup.Ready;
        webFound=true;
        PaintConnection(state);
    }
#endif
    void PaintConnection(Setup value) {
        if(IsDisposed || Disposing) return;
        phase=value;
        bool active=listening!=null;
        card.Render(phase,cliFound,loggedIn,webFound,active);
        reconnect.Visible=phase==Setup.Ready && !active;
        toggle.Enabled=active || phase!=Setup.Checking;
        toggle.Text=active?"Parar • F9":phase switch {
            Setup.Ready=>"Iniciar", Setup.Missing=>"Baixar Codex",
            Setup.Login or Setup.Key or Setup.Expired=>"Entrar com o ChatGPT",
            Setup.WebView=>"Abrir página da Microsoft", Setup.Microphone=>"Abrir permissões do microfone",
            Setup.Browser=>"Cancelar", Setup.Checking=>"Verificando…",
            Setup.BadPath=>"Ver instruções", _=>"Tentar novamente"
        };
        if(!active) bar.Connection(value);
    }
    void OpenSetupLink(string link) {
        try { using var process=Process.Start(new ProcessStartInfo(link){UseShellExecute=true}); }
        catch(Exception) { result.Text="Abra manualmente no Windows ou navegador: "+link; }
    }
    void SetupAction() {
        if(compact) { ExpandEditor(); return; }
        switch(phase) {
            case Setup.Login: case Setup.Key: case Setup.Expired: Account(); break;
            case Setup.Missing: OpenSetupLink("https://openai.com/codex/"); break;
            case Setup.BadPath: OpenSetupLink("https://github.com/mignoni/brisa#requisitos-e-login"); break;
            case Setup.WebView: OpenSetupLink("https://developer.microsoft.com/microsoft-edge/webview2/"); break;
            case Setup.Microphone: OpenSetupLink("ms-settings:privacy-microphone"); break;
            case Setup.Browser: session?.Cancel(); break;
            default: CheckSetup(); break;
        }
    }
    static bool WebAvailable() {
        try {return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());}
        catch(Exception) {return false;}
    }
    internal async void CheckSetup() {
        if(checking!=null || busy || listening!=null || IsDisposed) return;
        using var probe=checking=new CancellationTokenSource(TimeSpan.FromSeconds(12));
        cliFound=loggedIn=webFound=null;
        PaintConnection(Setup.Checking);
        Setup auth=Setup.Broken;
        bool bad=false;
        try {
            webFound=await Task.Run(WebAvailable);
            var cli=await Task.Run(()=>new Codex(),probe.Token);
            cliFound=true;
            auth=await cli.CheckLogin(probe.Token);
            loggedIn=auth==Setup.Ready?true:auth==Setup.Broken?null:false;
        } catch(InvalidDataException) {
            cliFound=false;
            bad=!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BRISA_CODEX_EXE"));
        } catch(Exception) { auth=Setup.Broken; }
        finally { checking=null; }
        PaintConnection(Diagnose(cliFound!=false,bad,auth,webFound==true));
        if(!IsDisposed && phase==Setup.Ready && result.Text.StartsWith("Login concluído"))
            result.Text="Login confirmado. Clique em Iniciar para falar com o Brisa.";
    }
}
