using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

class Hint : Form {
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var cp=base.CreateParams; cp.ExStyle|=0x08000000|0x20|0x80000|0x80; return cp; }
    }
    Rectangle card;
    Point? marker;
    string title,body,footer;
    int s;
    public Hint() {
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        TopMost=true;
        BackColor=TransparencyKey=Color.Magenta;
        DoubleBuffered=true;
        StartPosition=FormStartPosition.Manual;
    }
    public void Present(Rectangle screen,string heading,string text,string help,Point? point=null) {
        Bounds=screen;
        marker=point;
        title=heading; body=text; footer=help;
        s=Math.Max(14,Math.Min(23,Width/85));
        int w=Math.Min(Width-20,44*s);
        using(var font=new Font("Segoe UI",s,FontStyle.Regular,GraphicsUnit.Pixel)) {
            int h=TextRenderer.MeasureText(body,font,new Size(w-2*s,0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl).Height;
            if(h+8*s>Height) throw new InvalidDataException("Texto longo demais para exibir com segurança. Tente um pedido menor.");
            card=new Rectangle((Width-w)/2,s,w,h+6*s);
        }
        if(point.HasValue && point.Value.Y<Height/2) card.Y=Height-card.Height-s;
        if(!Visible) Show();
        Opacity=1; Refresh();
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        g.FillRectangle(Brushes.MidnightBlue,card);
        g.FillRectangle(Brushes.Aquamarine,card.Left,card.Top,4,card.Height);
        using(var regular=new Font("Segoe UI",s,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var bold=new Font(regular,FontStyle.Bold)) {
            var area=Rectangle.Inflate(card,-s,-s);
            var flags=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl;
            TextRenderer.DrawText(g,title,bold,new Rectangle(area.X,area.Y,area.Width,2*s),Color.Aquamarine,flags);
            TextRenderer.DrawText(g,body,regular,new Rectangle(area.X,area.Y+2*s,area.Width,area.Height-4*s),Color.White,flags);
            TextRenderer.DrawText(g,footer,bold,new Rectangle(area.X,area.Bottom-3*s/2,area.Width,2*s),Color.LightSkyBlue,flags);
        }
        if(marker.HasValue) {
            Point p=marker.Value;
            using(var edge=new Pen(Color.MidnightBlue,8))
            using(var ring=new Pen(Color.Aquamarine,4)) {
                g.DrawEllipse(edge,p.X-s,p.Y-s,2*s,2*s);
                g.DrawEllipse(ring,p.X-s,p.Y-s,2*s,2*s);
                g.FillEllipse(Brushes.Red,p.X-3,p.Y-3,6,6);
            }
        }
    }
}

partial class Brisa : Form {
    TextBox result=new TextBox(), replies=new TextBox();
    string lastReply="";
    CheckBox speak=new CheckBox();
    string conversation="";
    CancellationTokenSource session;
    TaskCompletionSource<bool> spoken;
    WebAudio media;
    bool muted,changingMic;
    internal bool WindowOnly {get;private set;}
    readonly ContextMenuStrip settings=new();
    readonly ToolStripMenuItem monitorItem=new("Monitor inteiro"),windowItem=new("Somente a janela ativa");
    LinkLabel advanced;
    void SetScope(bool single) {
        WindowOnly=single;
        windowItem.Checked=single;
        monitorItem.Checked=!single;
        prepared=null;
    }
    async void ToggleMic() {
        var audio=media;
        if(audio==null || !ready || inputEnded || changingMic) return;
        changingMic=true;
        bar.MicState(true,muted,true);
        var next=!muted;
        if(!await audio.SetMuted(next) || media!=audio || IsDisposed || inputEnded) return;
        muted=next;
        changingMic=false;
        bar.MicState(true,muted);
        level.Value=0;
        status.Text=muted?"Microfone mudo • F9 desliga":"Ouvindo • F9 desliga";
    }
    bool inputEnded;
    bool busy;
    Color ink=Color.FromArgb(26,35,70);
    Color blue=Color.FromArgb(59,66,188);
    // An auto-reset event retains a launch request even while the UI is starting.
    [STAThread] static void Main() {
        bool started=false;
        try { SingleInstance.Run(signal=>{ started=true; RunDesktop(signal); }); }
        catch(UnauthorizedAccessException) when(!started) {
            MessageBox.Show("Verifique se o Brisa já está aberto com outras permissões e abra como usuário comum.","Brisa");
        }
    }
    static void RunDesktop(EventWaitHandle signal) {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using(var app=new Brisa()) {
            // Create the hotkey/WebView2 host without showing the full editor.
            var handle=app.Handle;
            app.compact=true;
            var launches=ThreadPool.RegisterWaitForSingleObject(signal,(_,_)=>{
                try { app.BeginInvoke(new Action(app.Reveal)); }
                catch(InvalidOperationException) { /* The app closed during dispatch. */ }
            },null,Timeout.Infinite,false);
            try { Application.Run(app.bar); }
            finally { launches.Unregister(null); }
        }
    }
    void Reveal() {
        if(IsDisposed || Disposing || bar.IsDisposed) return;
        if(compact) {
            bar.Reveal();
        } else {
            if(WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
            Show(); BringToFront(); Activate();
        }
    }
    T Put<T>(T control,int x,int y,int width,int height,string text) where T:Control {
        control.SetBounds(x,y,width,height);
        control.Text=text; control.ForeColor=ink;
        Controls.Add(control); return control;
    }
    Button ActionButton(string text,int x,int width,EventHandler click,bool primary=false) {
        var b=Put(new Button(),x,282,width,46,text);
        b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0;
        b.BackColor=primary?blue:Color.FromArgb(228,233,249);
        b.ForeColor=primary?Color.White:ink;
        b.Cursor=Cursors.Hand; b.Click+=click; return b;
    }
    LinkLabel HeaderLink(string title,int x,int width,EventHandler click) {
        var link=Put(new LinkLabel(),x,19,width,32,title);
        link.TextAlign=ContentAlignment.MiddleRight;
        link.LinkColor=blue;
        link.LinkBehavior=LinkBehavior.HoverUnderline;
        link.Click+=click;
        return link;
    }
    internal void ShowReply(string message,bool transcript=false) {
        if(IsDisposed || String.IsNullOrWhiteSpace(message)) return;
        message=message.Trim();
        if(transcript && message==lastReply) return;
        lastReply=message;
        Notice(message);
        if(replies.TextLength>48000) {
            int cut=replies.Text.IndexOf("\r\n\r\n",12000,StringComparison.Ordinal);
            if(cut>=0) replies.Text=replies.Text.Substring(cut+4);
        }
        replies.AppendText((replies.TextLength==0?"":"\r\n\r\n")+message);
        replies.SelectionStart=replies.TextLength;
        replies.ScrollToCaret();
    }
    public Brisa() {
        Text=SingleInstance.EditorTitle;
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
        AutoScaleMode=AutoScaleMode.None;
        Font=new Font("Segoe UI",15,GraphicsUnit.Pixel);
        BackColor=Color.FromArgb(247,249,255);
        ClientSize=new Size(566,586);
        Put(new Label(),72,12,160,44,"Brisa").Font=new Font("Segoe UI",30,FontStyle.Bold,GraphicsUnit.Pixel);
        Icon=Brand.Icon;
        var logo=new PictureBox {Image=Brand.Image,SizeMode=PictureBoxSizeMode.Zoom,AccessibleName="Brisa"};
        logo.SetBounds(25,13,40,40);
        Controls.Add(logo);
        HeaderLink("Nova conversa",262,142,delegate {
            if(busy) return;
            ClearConversation();
        });
        reconnect=HeaderLink("Reconectar",412,127,delegate { Account(); });
        Put(continuous,27,238,157,32,"Voz contínua").Checked=true;
        Put(speak,193,238,166,32,"Falar respostas").Checked=true;
        advanced=HeaderLink("Avançadas",374,165,delegate {
            settings.Show(advanced,new Point(0,advanced.Height));
        });
        advanced.Top=238;
        advanced.AccessibleName="Configurações avançadas";
        settings.Items.Add(new ToolStripLabel("Área compartilhada com o Brisa"));
        settings.Items.Add(new ToolStripSeparator());
        settings.Items.AddRange(new ToolStripItem[]{monitorItem,windowItem});
        monitorItem.Click+=delegate { SetScope(false); };
        windowItem.Click+=delegate { SetScope(true); };
        SetScope(false);
        Disposed+=delegate { ClearReminder(); settings.Dispose(); };
        speak.CheckedChanged+=delegate { UpdateAudio(); };
        toggle=ActionButton("Iniciar",27,512,delegate { StartClicked(); },true);
        Put(status,26,341,320,24,"Microfone desligado");
        status.AutoEllipsis=true;
        Put(level,361,347,178,10,"");
        Put(new Label(),25,379,512,24,"Respostas").Font=new Font(Font,FontStyle.Bold);
        replies.Multiline=true; replies.ReadOnly=true; replies.BackColor=Color.White;
        replies.ScrollBars=ScrollBars.Vertical; replies.AccessibleName="Respostas";
        Put(replies,27,407,512,105,"");
        result.Multiline=true; result.ReadOnly=true; result.ScrollBars=ScrollBars.Vertical;
        result.BorderStyle=BorderStyle.None; result.BackColor=BackColor;
        result.AccessibleName="Avisos";
        Put(result,27,525,512,58,"O Brisa pode agir por você. O Codex pode receber áudio, dados da tarefa e imagens da tela. Pressione F9 para parar.");
        result.ForeColor=Color.FromArgb(70,82,111);
        float scale;
        using(var g=CreateGraphics()) scale=g.DpiX/96f;
        scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-55)/586f,(Screen.PrimaryScreen.WorkingArea.Width-24)/566f));
        Scale(new SizeF(scale,scale));
        Font=new Font("Segoe UI",15*scale,GraphicsUnit.Pixel);
        Controls[0].Font=new Font("Segoe UI",30*scale,FontStyle.Bold,GraphicsUnit.Pixel);
        card=new ConnectionCard(scale);
        card.SetBounds((int)(27*scale),(int)(65*scale),(int)(512*scale),(int)(157*scale));
        Controls.Add(card);
        card.RefreshRequested+=CheckSetup;
        bar=new FloatingBar(StartClicked,ExpandEditor,ToggleMic);
        PaintConnection(Setup.Checking);
        bar.Shown+=delegate {if(phase==Setup.Checking) CheckSetup();};
        Shown+=delegate {if(phase==Setup.Checking) CheckSetup();};
        Disposed+=delegate { checking?.Cancel(); };
        bar.FormClosing+=delegate { compact=false; StopAll(); };
        Disposed+=delegate { bar.Dispose(); };
        FormClosing+=delegate { compact=false; StopAll(); };
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x112 && (m.WParam.ToInt32()&0xfff0)==0xf020 && (!busy || listening!=null)) {
            CollapseToBar(); return;
        }
        if(m.Msg==0x312) {
            if(m.WParam.ToInt32()==2) StopAll();
        }
        base.WndProc(ref m);
    }
    CancellationTokenSource listening;
    Func<string,Task> say;
    bool ready;
    Codex voiceCli;
    Planner voicePlanner;
    Task<ControlsMap> prepared;
    IntPtr preparedWindow;
    long preparedAt,scrollAt;
    IntPtr scrolledWindow;
    string scrollDirection;
    void PrepareControls() {
        if(listening==null || !compact || busy || Environment.TickCount64-preparedAt<750) return;
        var w=Desktop.GetForegroundWindow();
        if(w==IntPtr.Zero) return;
        try {
            Automatic.Guard(w);
            preparedWindow=w;
            preparedAt=Environment.TickCount64;
            prepared=ControlsMap.Scan(w,Screen.FromHandle(w).Bounds,listening.Token);
        } catch(Exception) { prepared=null; }
    }
    string queued,previousRequest="";
    int turn;
    readonly CheckBox continuous=new CheckBox();
    readonly Label status=new Label();
    readonly ProgressBar level=new ProgressBar();
    Button toggle;
    internal readonly FloatingBar bar;
    bool compact;
    internal void CollapseToBar() {
        if(IsDisposed || (busy && listening==null)) return;
        compact=true;
        Hide();
        bar.UpdateState(listening!=null,ready,"Automático",inputEnded);
        if(listening==null) bar.Connection(phase);
        else if(ready && !inputEnded) bar.MicState(true,muted,changingMic);
        bar.Display(lastReply);
        bar.Opacity=1;
        bar.Show();
    }
    void ExpandEditor() {
        compact=false;
        bar.Hide();
        // Never allow a pending action to land on the editor.
        if(session!=null) session.Cancel();
        queued=null; turn++;
        WindowState=FormWindowState.Normal;
        Show(); Activate();
    }
    void Notice(string text) {
        if(compact && !IsDisposed) bar.Display(text);
    }
    void RestoreBar() {
        if(compact && !IsDisposed) bar.Opacity=1;
    }
    string chartId;
    Downloads proposed;
    long expires;
    void StopAll() {
        proposed=null; chartId=null;
        turn++; queued=null;
        if(listening!=null) listening.Cancel();
        if(session!=null) session.Cancel();
    }
    void ClearConversation() {
        proposed=null; chartId=null;
        turn++; queued=null; previousRequest=conversation=lastReply="";
        replies.Clear(); result.Text="Pronto para outro pedido.";
        Notice(result.Text);
    }
    void StartClicked() {
        if(listening!=null) { StopAll(); return; }
        if(phase!=Setup.Ready) { SetupAction(); return; }
        if(!busy && queued==null) Listen();
    }
    void UpdateAudio() {
        if(media!=null) media.Send(speak.Checked?"sound":"silent");
        if(!speak.Checked && spoken!=null) spoken.TrySetResult(false);
    }
    void EndInput() {
        if(media!=null) media.Send("finishInput");
        inputEnded=true;
        level.Value=0;
        status.Text="Microfone desligado";
        bar.UpdateState(true,false,"Automático",true);
    }
    bool Configure(Voice.Command command) {
        string message;
        switch(command) {
            case Voice.Command.Silent: speak.Checked=false; message="Respostas apenas por escrito."; break;
            case Voice.Command.Speak: speak.Checked=true; message="Respostas faladas ativadas."; break;
            case Voice.Command.Continuous: continuous.Checked=true; message="Voz contínua ativada."; break;
            case Voice.Command.Once: continuous.Checked=false; message="Voz contínua desativada. Clique em Iniciar para o próximo pedido."; break;
            case Voice.Command.Clear: ClearConversation(); return true;
            case Voice.Command.Stop: StopAll(); return true;
            default: return false;
        }
        result.Clear();
        ShowReply(message);
        if(!continuous.Checked && listening!=null) StopAll();
        return true;
    }
    async void Listen() {
        var handle=Handle;
        if(!Desktop.RegisterHotKey(handle,2,0x4000,120)) {
            result.Text="F9 indisponível. Libere o atalho e tente novamente.";
            Notice(result.Text); return;
        }
        var life=listening=new CancellationTokenSource();
        var token=life.Token;
        PaintConnection(Setup.Ready);
        inputEnded=false;
        if(!compact) CollapseToBar();
        bar.UpdateState(true,false,"Automático");
        Notice("Conectando…");
        string failure=null;
        try {
            status.Text="Verificando sua conta…";
            var cli=await Task.Run(()=>new Codex());
            await cli.Verify(token);
            token.ThrowIfCancellationRequested();
            status.Text="Preparando a voz…";
            voiceCli=cli;
            voicePlanner=new Planner(cli);
            voicePlanner.Warm();
            await CodexAudio.Run(cli,handle,peak=>{
                if(life!=listening || token.IsCancellationRequested || IsDisposed) return;
                if(inputEnded || muted || changingMic) return;
                level.Value=peak;
                bar.Meter(peak);
                if(ready) return;
                ready=true;
                bar.UpdateState(true,true,"Automático");
                Notice("");
                status.Text="Ouvindo • F9 desliga";
                result.Text="Estou ouvindo. Diga “cancelar” para parar a tarefa ou pressione F9 para desligar.";
            },(text,final)=>{
                if(ready && !token.IsCancellationRequested) Heard(text,final);
            },send=>{ media=send; UpdateAudio(); },output=>say=output,token,text=>{
                if(spoken!=null) spoken.TrySetResult(true);
                if(ready && life==listening && !token.IsCancellationRequested) ShowReply(text,true);
            });
        } catch(Exception ex) {
            if(!token.IsCancellationRequested) failure=ex is InvalidDataException?ex.Message:
                "Falha ao preparar voz ("+ex.GetType().Name+"). Confira a rede e o microfone.";
        } finally {
            StopAll();
            Desktop.UnregisterHotKey(handle,2);
            voicePlanner?.Dispose(); voicePlanner=null; prepared=null;
            voiceCli=null; media=null; muted=changingMic=false; inputEnded=false; say=null; ready=false; listening=null; life.Dispose();
            if(!IsDisposed) {
                level.Value=0;
                status.Text="Microfone desligado";
                bar.UpdateState(false,false,"Automático");
                bool expired=failure!=null && (failure.Contains("401") || failure.Contains("Entre com o ChatGPT") || failure.Contains("recusou a sessão"));
                bool mic=failure?.StartsWith("Microfone indisponível")==true;
                if(expired) loggedIn=false;
                PaintConnection(expired?Setup.Expired:mic?Setup.Microphone:Setup.Ready);
                if(failure!=null && !expired && !mic) CheckSetup();
                Notice(failure??lastReply);
                RestoreBar();
                result.Text=failure??"Escuta encerrada. Clique em Iniciar para ouvir novamente.";
            }
        }
    }
    internal async void Heard(string text,bool final) {
        if(inputEnded || muted || changingMic || IsDisposed) return;
        if(text=="") {
            if(final) result.Text="Não entendi. Tente novamente.";
            if(final) status.Text="Ouvindo • F9 desliga";
            return;
        }
        status.Text="Ouvindo: "+text;
        Notice(text);
        if(!final && text==queued) return;
        int current=++turn;
        queued=null;
        if(session!=null) session.Cancel();
        if(!final) { PrepareControls(); return; }
        if(!Decision.Confirm(text)) proposed=null;
        if(Voice.StopWord(text)) {
            status.Text="Ouvindo • F9 desliga";
            previousRequest=conversation="";
            result.Text="Tarefa cancelada. Ouvindo o próximo pedido.";
            Notice(result.Text);
            return;
        }
        status.Text="Ouvindo • F9 desliga";
        string scope=text.Trim().TrimEnd('.','!').ToLowerInvariant();
        if(scope is "capture só a janela" or "use a janela ativa" or "use o monitor inteiro") {
            SetScope(scope!="use o monitor inteiro");
            ShowReply(WindowOnly?"Captura limitada à janela ativa.":"Captura do monitor da janela ativa.");
            return;
        }
        if(Configure(Voice.Setting(text))) return;
        if(!continuous.Checked) EndInput();
        queued=text;
        result.Text="Reconhecido: "+text+" • F9 cancela";
        await Task.Delay(120);
        while(current==turn && busy && !IsDisposed) await Task.Delay(30);
        if(current!=turn || IsDisposed || queued==null) return;
        queued=null;
        Run(text);
    }
    async Task Answer(string message,CancellationToken token) {
        ShowReply(message);
        result.Clear();
        if(!compact) { Show(); Activate(); }
        if(!speak.Checked || !ready || say==null) return;
        if(inputEnded) spoken=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        try {
            await say(message);
            if(spoken!=null) {
                await Task.WhenAny(spoken.Task,Task.Delay(25000,token));
                await Task.Delay(900,token);
            }
        } catch(OperationCanceledException) { throw; }
        catch(Exception) { if(!token.IsCancellationRequested) result.Text="Não consegui falar a resposta. Você pode lê-la na barra."; }
        finally { spoken=null; }
    }
    async void Account() {
        if(listening!=null) { result.Text="Desligue a voz com F9 antes de conectar."; return; }
        if(busy || checking!=null) return;
        busy=true;
        PaintConnection(Setup.Browser);
        session=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try {
            result.Text="Localizando o Codex…";
            var cli=await Task.Run(()=>new Codex());
            result.Text="Conclua o login no navegador. Se ele não abrir, use codex login no PowerShell.";
            await cli.Login(session.Token);
            result.Text="Login concluído. Verificando sua conta…";
        } catch(InvalidDataException ex) { result.Text=ex.Message; }
        catch(OperationCanceledException) { result.Text="Tempo esgotado. Tente conectar novamente."; }
        catch(Exception) { result.Text="Não consegui abrir o Codex. Confira se ele está instalado."; }
        finally { session.Dispose(); session=null; busy=false; CheckSetup(); }
    }
    async void Run(string request) {
        if(busy || String.IsNullOrWhiteSpace(request)) return;
        if(ready && !compact) CollapseToBar();
        int requestTurn=turn;
        bool independent=conversation=="";
        string task=request;
        if(conversation!="") task=conversation+"\nResposta do usuário: "+request;
        else if(ready && previousRequest!="" && previousRequest!=request)
            task="Contexto anterior, não repita ações: "+Brain.Json(previousRequest)+"\nPedido atual, substitui o anterior: "+request;
        if(ready) previousRequest=request;
        conversation="";
        busy=true;
        session=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var token=session.Token;
        var handle=Handle;
        string history="",last="";
        int repeats=0,requests=0,actions=0,replans=0,images=0,uia=0;
        var elapsed=Stopwatch.StartNew();
        long first=-1,planning=0,lastAction=-1;
        bool compat=false,sentImage=false;
        advanced.Enabled=false;
        using var capture=new ScreenCapture{Single=WindowOnly};
        try {
            var cli=voiceCli;
            if(cli==null) {
                cli=await Task.Run(()=>new Codex());
                await cli.Verify(token);
            }
            token.ThrowIfCancellationRequested();
            if(listening==null && !Desktop.RegisterHotKey(handle,2,0x4000,120))
                throw new InvalidDataException("F9 indisponível. Libere o atalho antes de iniciar.");
            Hide();
            using(var hint=new Hint()) {
                using var temporary=voicePlanner==null?new Planner(cli):null;
                var planner=voicePlanner??temporary;
                var pending=new Queue<Step>();
                ControlsMap controls=null;
                if(!compact) await Task.Delay(180,token);
                var window=Desktop.GetForegroundWindow();
                var original=window;
                Rectangle Area()=>capture.Single?ScreenCapture.WindowRect(window):Screen.FromHandle(window).Bounds;
                var bounds=Area();
                Desktop.Check(window,bounds,token);
                Automatic.Guard(window);
                if(Decision.Confirm(request)) {
                    var snapshot=proposed;
                    proposed=null;
                    if(snapshot==null || Environment.TickCount64>expires)
                        await Answer("Nenhuma organização pendente. Peça para organizar Downloads primeiro.",token);
                    else {
                        Notice("Organizando Downloads…");
                        undo=snapshot;
                        var report=await Task.Run(()=>snapshot.Move(token),token);
                        token.ThrowIfCancellationRequested();
                        actions++;
                        await Answer(report,token);
                    }
                    return;
                }
                var localResult=await LocalTools(request,window,bounds,token);
                token.ThrowIfCancellationRequested();
                if(localResult!=null) {
                    first=elapsed.ElapsedMilliseconds;
                    actions++;
                    string command=Workspace.Words(request).ToLowerInvariant();
                    if(command.StartsWith("leia ") || command.StartsWith("liste ") || command=="consulte a integração local") {
                        ShowReply(localResult);
                        result.Clear();
                    } else await Answer(localResult,token);
                    return;
                }
                Decision decision=null;
                if(chartId!=null && Decision.Restyle(request)) {
                    decision=new Decision();
                } else if(Decision.FilesRequest(request)) {
                    Notice("Conferindo Downloads…");
                    var files=await Task.Run(()=>new Downloads(token),token);
                    decision=new Decision(files,Decision.Match(request,@"\b(organiz\w*|separ\w*|agrup\w*|classifi\w*)\b"));
                } else if(Decision.SalesRequest(request)) {
                    Notice("Conferindo colunas do Excel…");
                    decision=new Decision(await Sales.Capture(window,token),Decision.Match(request,@"\bgr[áa]fico\b"));
                }
                if(decision!=null) {
                    requests++;
                    long started=elapsed.ElapsedMilliseconds;
                    var choice=(await planner.Plan(request,"",null,null,token,decision)).Single();
                    planning+=elapsed.ElapsedMilliseconds-started;
                    Desktop.Check(window,bounds,token);
                    string message=choice.message;
                    if(choice.action=="ask") message+=" Repita o pedido completo com esse detalhe.";
                    if(choice.action is "inventory" or "organize") {
                        var files=decision.Files;
                        message=files.Summary;
                        if(choice.action=="organize" && files.CanMove) {
                            if(!continuous.Checked) message+=" Ative a voz contínua e repita para confirmar por voz.";
                            else {
                                proposed=files; expires=Environment.TickCount64+60000;
                                message+=" Para mover esses arquivos para subpastas de Downloads, diga confirmar organização em até um minuto.";
                            }
                        } else if(choice.action=="organize" && !files.CanMove) message+=" Limite de 500 arquivos por vez.";
                    } else if(choice.action is "rank" or "columns" or "pie") {
                        string id="Brisa_"+Guid.NewGuid().ToString("N");
                        message=await decision.Sheet.Report(choice,id,token);
                        if(choice.action!="rank") chartId=id;
                    } else if(choice.action is "to_pie" or "to_columns") {
                        message=await Sales.Restyle(window,chartId,choice.action,token);
                    }
                    token.ThrowIfCancellationRequested();
                    first=elapsed.ElapsedMilliseconds;
                    actions++;
                    await Answer(message,token);
                    return;
                }
                Step local=null;
                if(independent) {
                    if(Desktop.Local(request,window,bounds,token)) {
                        first=elapsed.ElapsedMilliseconds;
                        actions++;
                        await Answer("Comando enviado.",token);
                        return;
                    }
                    string words=request.Trim().TrimEnd('.','!').ToLowerInvariant();
                    if((words is "mais um pouco" or "role mais") && window==scrolledWindow && Environment.TickCount64-scrollAt<15000)
                        local=new Step {action="scroll",value=scrollDirection,message="Rolagem enviada."};
                    else local=Hybrid.Shortcut(request) ?? await Hybrid.Locate(request,window,bounds,token);
                    Desktop.Check(window,bounds,token);
                    if(local!=null && local.action!="point") {
                        if(local.action=="scroll") {
                            var rect=Rectangle.Intersect(bounds,ScreenCapture.WindowRect(window));
                            if(rect.IsEmpty) throw new InvalidDataException("Janela fora da tela.");
                            local.x=(int)((rect.Left+rect.Width/2-bounds.Left)*1000L/bounds.Width);
                            local.y=(int)((rect.Top+rect.Height/2-bounds.Top)*1000L/bounds.Height);
                        }
                        if(local.Pointer && capture.Single) Desktop.ValidateOwner(window,Desktop.Target(bounds,local));
                        await Automatic.Execute(local,bounds,window,token);
                        if(local.action=="scroll") {
                            scrollAt=Environment.TickCount64;
                            scrolledWindow=window;
                            scrollDirection=local.value;
                        }
                        first=elapsed.ElapsedMilliseconds;
                        actions++;
                        await Answer(local.message,token);
                        return;
                    }
                }
                bool reading=Decision.Reading(request);
                bool tryControls=Decision.PreferControls(request) || reading || ControlsMap.Browser(window) || Intent.ControlsFirst(request);
                using var events=new WindowEvents(window);
                byte[] image=null;
                for(int i=1;i<=25;i++) {
                    var step=pending.Count==0?local:pending.Dequeue();
                    if(step==null) {
                        if(compact && !tryControls) bar.Opacity=0;
                        if(tryControls) await events.Wait(token);
                        else await Task.Delay(50,token);
                        window=Desktop.GetForegroundWindow();
                        if(capture.Single && window!=original)
                            throw new InvalidDataException("A janela ativa mudou. Peça de novo na janela desejada.");
                        bounds=Area();
                        Desktop.Check(window,bounds,token);
                        Automatic.Guard(window);
                        var scan=prepared!=null && preparedWindow==window && Environment.TickCount64-preparedAt<1500?
                            prepared:ControlsMap.Scan(window,bounds,token);
                        prepared=null;
                        Step[] plan=null;
                        if(tryControls && !planner.Compat) {
                            RestoreBar();
                            controls=await scan.WaitAsync(token);
                            if(controls.Has(1)) {
                                Notice("Consultando controles…");
                                var scope=new Decision(controls.Table,history,reading?controls:null);
                                long started=elapsed.ElapsedMilliseconds;
                                requests++;
                                plan=await Hybrid.Observe(window,bounds,t=>planner.Plan(task,"",null,null,t,scope),token);
                                planning+=elapsed.ElapsedMilliseconds-started;
                                Desktop.Check(window,bounds,token);
                                if(plan[0].action=="visual" || plan.Any(s=>ControlsMap.Actions.Contains(s.action) && !controls.Has(s.x)))
                                    plan=null;
                            }
                        }
                        if(plan==null) {
                            tryControls=false;
                            if(compact && bar.Opacity!=0) { bar.Opacity=0; await Task.Delay(50,token); }
                            sentImage=true;
                            image=await Hybrid.Settle(()=>capture.Read(window,bounds,token),image,token);
                            RestoreBar();
                            Desktop.Check(window,bounds,token);
                            if(image==null) {
                                await Answer("A tela não mudou. Parei para evitar repetir a ação.",token);
                                return;
                            }
                            Notice("Analisando a tela…");
                            controls=await scan.WaitAsync(token);
                            requests++;
                            long start=elapsed.ElapsedMilliseconds;
                            images++;
                            plan=await Hybrid.Observe(window,bounds,t=>planner.Plan(task,history,image,controls.Table,t),token);
                            planning+=elapsed.ElapsedMilliseconds-start;
                        }
                        compat=planner.Compat;
                        foreach(var item in plan) pending.Enqueue(item);
                        step=pending.Dequeue();
                        Desktop.Check(window,bounds,token);
                    }
                    token.ThrowIfCancellationRequested();
                    result.Text=step.message;
                    if(step.action=="done" || step.action=="ask" || step.action=="point") {
                        if(step.action=="point") {
                            hint.Present(bounds,"BRISA",step.message,"F9   Fechar",Desktop.Target(bounds,step));
                            await Task.Delay(3500,token);
                            hint.Hide();
                        }
                        conversation=step.action=="ask"?task+"\nPergunta do Brisa: "+step.message:"";
                        await Answer(step.message,token);
                        return;
                    }
                    string signature=step.action+"|"+step.x+"|"+step.y+"|"+step.value;
                    repeats=signature==last?repeats+1:0;
                    if(repeats>=2 || (repeats>0 && (step.action=="open" || step.action=="note" || step.action=="type" || ControlsMap.Actions.Contains(step.action))))
                        throw new InvalidDataException("Ação repetida. Confira a tela antes de continuar.");
                    last=signature;
                    Notice(step.message);
                    if(step.Pointer) {
                        if(compact) { bar.Opacity=0; await Task.Delay(50,token); }
                        if(!await Task.Run(()=>Hybrid.SameTarget(image,capture.Read(window,bounds,token),step),token))
                            throw new InvalidDataException("O alvo mudou durante a análise. Ação cancelada.");
                    }
                    if(step.Pointer && capture.Single) Desktop.ValidateOwner(window,Desktop.Target(bounds,step));
                    if(ControlsMap.Actions.Contains(step.action)) {
                        events.Arm();
                        if(!await controls.Execute(step,token)) {
                            if(++replans>2) throw new InvalidDataException("O controle mudou. Confira a janela e tente novamente.");
                            tryControls=false;
                            pending.Clear();
                            history+="\nControle indisponível. Reavalie a tela sem repetir o passo.";
                            image=null;
                            continue;
                        }
                        uia++;
                    } else await Automatic.Execute(step,bounds,window,token);
                    actions++;
                    lastAction=elapsed.ElapsedMilliseconds;
                    if(first<0) first=lastAction;
                    RestoreBar();
                    history+="\n"+System.Text.Json.JsonSerializer.Serialize(new {
                        step=System.Text.Json.Nodes.JsonNode.Parse(Brain.Json(step)),
                        control=ControlsMap.Actions.Contains(step.action)?controls.Label(step.x):null,
                        outcome=ControlsMap.Actions.Contains(step.action) && step.action!="invoke"?"verified":"sent_check_result"
                    });
                    if(step.action=="open") await Task.Delay(350,token);
                }
                result.Text="Limite de ações atingido. Confira o resultado antes de continuar.";
            }
        } catch(OperationCanceledException) {
            if(requestTurn==turn) result.Text="Sessão interrompida ou tempo esgotado. Você pode repetir o pedido.";
        } catch(InvalidDataException ex) { result.Text=ex.Message; }
        catch(Exception ex) {
#if TESTS
            Console.WriteLine(ex);
#endif
            result.Text="Sessão interrompida ("+ex.GetType().Name+"). Confira o Codex CLI e a janela ativa."; }
        finally {
            if(!IsDisposed) advanced.Enabled=true;
            bar.Metrics(actions,requests,first,planning,elapsed.ElapsedMilliseconds,compat,requests==0?"local":sentImage?capture.Mode:"sem imagem",images,uia,actions>1?(lastAction-first)/(actions-1):-1);
            session.Cancel();
            if(listening==null) Desktop.UnregisterHotKey(handle,2);
            session.Dispose(); session=null; busy=false;
            if(!IsDisposed) {
                if(inputEnded && listening!=null) {
                    if(result.TextLength>0 && turn==requestTurn) ShowReply(result.Text);
                    StopAll();
                }
                if(compact) {
                    if(turn==requestTurn && result.TextLength>0) Notice(result.Text);
                    RestoreBar();
                } else { Show(); Activate(); }
            }
        }
    }
}
