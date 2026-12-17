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

class Brisa : Form {
    TextBox prompt=new TextBox(), result=new TextBox(), replies=new TextBox();
    string lastReply="";
    ComboBox mode=new ComboBox();
    CheckBox speak=new CheckBox();
    string conversation="";
    CancellationTokenSource session;
    TaskCompletionSource<bool> pending;
    bool busy;
    Color ink=Color.FromArgb(26,35,70);
    Color blue=Color.FromArgb(59,66,188);
    [STAThread] static void Main() {
        Embedded.Install();
        Desktop.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using(var app=new Brisa()) {
            // Create the hotkey/WebView2 host without showing the full editor.
            var handle=app.Handle;
            app.compact=true;
            Application.Run(app.bar);
        }
    }
    T Put<T>(T control,int x,int y,int width,int height,string text) where T:Control {
        control.SetBounds(x,y,width,height);
        control.Text=text; control.ForeColor=ink;
        Controls.Add(control); return control;
    }
    Button ActionButton(string text,int x,int width,EventHandler click,bool primary=false) {
        var b=Put(new Button(),x,226,width,44,text);
        b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0;
        b.BackColor=primary?blue:Color.FromArgb(228,233,249);
        b.ForeColor=primary?Color.White:ink;
        b.Cursor=Cursors.Hand; b.Click+=click; return b;
    }
    void HeaderLink(string title,int x,int width,EventHandler click) {
        var link=Put(new LinkLabel(),x,19,width,32,title);
        link.TextAlign=ContentAlignment.MiddleRight;
        link.LinkColor=blue;
        link.LinkBehavior=LinkBehavior.HoverUnderline;
        link.Click+=click;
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
        Text="Brisa   •   Assistente para Windows";
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
        AutoScaleMode=AutoScaleMode.None;
        Font=new Font("Segoe UI",15,GraphicsUnit.Pixel);
        BackColor=Color.FromArgb(247,249,255);
        ClientSize=new Size(566,528);
        Put(new Label(),23,12,180,44,"Brisa").Font=new Font("Segoe UI",30,FontStyle.Bold,GraphicsUnit.Pixel);
        HeaderLink("Nova conversa",281,142,delegate {
            if(busy) return;
            turn++; queued=null; previousRequest=conversation=lastReply="";
            prompt.Clear(); replies.Clear(); result.Text="Pronto para outro pedido."; prompt.Focus();
        });
        HeaderLink("Conectar",432,107,delegate { Account(); });
        Put(new Label(),25,65,510,24,"O que você quer fazer?");
        prompt.Multiline=true; prompt.ScrollBars=ScrollBars.Vertical;
        Put(prompt,27,93,512,76,""); prompt.MaxLength=2000;
        prompt.AccessibleName="Pedido"; ActiveControl=prompt;
        Put(mode,27,185,202,31,"");
        mode.AccessibleName="Modo de execução";
        mode.DropDownStyle=ComboBoxStyle.DropDownList;
        mode.Items.AddRange(new object[]{"Só orientar","Confirmar com F8","Automático • sem F8"});
        mode.SelectedIndex=2;
        Put(continuous,245,181,138,32,"Voz contínua").Checked=true;
        Put(speak,387,181,155,32,"Falar respostas");
        ActionButton("Iniciar",27,330,delegate { StartClicked(); },true);
        stop=ActionButton("Parar • F9",369,170,delegate { StopAll(); });
        stop.Enabled=false;
        Put(status,26,280,320,24,"Microfone desligado");
        status.AutoEllipsis=true;
        Put(level,361,286,178,10,"");
        Put(new Label(),25,318,512,24,"Respostas").Font=new Font(Font,FontStyle.Bold);
        replies.Multiline=true; replies.ReadOnly=true; replies.BackColor=Color.White;
        replies.ScrollBars=ScrollBars.Vertical; replies.AccessibleName="Respostas";
        Put(replies,27,346,512,105,"");
        result.Multiline=true; result.ReadOnly=true; result.ScrollBars=ScrollBars.Vertical;
        result.BorderStyle=BorderStyle.None; result.BackColor=BackColor;
        result.AccessibleName="Avisos";
        Put(result,27,464,512,58,"O Codex recebe a tela a cada etapa e áudio enquanto a voz estiver ativa.");
        result.ForeColor=Color.FromArgb(70,82,111);
        float scale;
        using(var g=CreateGraphics()) scale=g.DpiX/96f;
        scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-55)/528f,(Screen.PrimaryScreen.WorkingArea.Width-24)/566f));
        Scale(new SizeF(scale,scale));
        Font=new Font("Segoe UI",15*scale,GraphicsUnit.Pixel);
        Controls[0].Font=new Font("Segoe UI",30*scale,FontStyle.Bold,GraphicsUnit.Pixel);
        bar=new FloatingBar(ToggleVoice,ExpandEditor);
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
            if(m.WParam.ToInt32()==1 && pending!=null) pending.TrySetResult(true);
        }
        base.WndProc(ref m);
    }
    async Task Approve(CancellationToken token) {
        pending=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        try {
            using(token.Register(()=>pending.TrySetCanceled())) await pending.Task;
        } finally { pending=null; }
    }
    CancellationTokenSource listening;
    volatile bool playing;
    Func<string,Task> say;
    bool ready;
    string queued,previousRequest="";
    int turn;
    readonly CheckBox continuous=new CheckBox();
    readonly Label status=new Label();
    readonly ProgressBar level=new ProgressBar();
    Button stop;
    internal readonly FloatingBar bar;
    bool compact;
    string ModeName { get { return mode.SelectedIndex==2?"Automático":mode.SelectedIndex==1?"Confirmar":"Orientar"; } }
    internal void CollapseToBar() {
        if(IsDisposed || (busy && listening==null)) return;
        compact=true;
        Hide();
        bar.UpdateState(listening!=null,ready,ModeName);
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
        Show(); Activate(); prompt.Focus();
    }
    void ToggleVoice() {
        if(listening!=null) { StopAll(); return; }
        if(busy) return;
        continuous.Checked=true;
        Listen(false);
    }
    void Notice(string text) {
        if(compact && !IsDisposed) bar.Display(text);
    }
    void RestoreBar() {
        if(compact && !IsDisposed) bar.Opacity=1;
    }
    void StopAll() {
        turn++; queued=null;
        if(listening!=null) listening.Cancel();
        if(session!=null) session.Cancel();
    }
    void StartClicked() {
        if(busy || queued!=null) return;
        if(!continuous.Checked || ready) {
            if(!String.IsNullOrWhiteSpace(prompt.Text)) Run();
            else if(ready) CollapseToBar();
            else result.Text="Digite um pedido ou marque Voz contínua.";
            return;
        }
        if(listening==null) Listen(true);
    }
    async void Listen(bool submitText) {
        var handle=Handle;
        if(!Desktop.RegisterHotKey(handle,2,0x4000,120)) {
            result.Text="F9 indisponível. Libere o atalho e tente novamente.";
            Notice(result.Text); return;
        }
        var life=listening=new CancellationTokenSource();
        var token=life.Token;
        continuous.Enabled=false; stop.Enabled=true;
        if(!compact) CollapseToBar();
        bar.UpdateState(true,false,ModeName);
        Notice("Conectando ao Codex…");
        string failure=null;
        try {
            status.Text="Conferindo login do Codex…";
            var cli=await Task.Run(()=>new Codex());
            await cli.Verify(token);
            token.ThrowIfCancellationRequested();
            status.Text="Conectando ao Realtime…";
            await CodexAudio.Run(cli,handle,peak=>{
                if(life!=listening || token.IsCancellationRequested || IsDisposed) return;
                level.Value=peak;
                bar.Meter(peak);
                if(ready) return;
                ready=true;
                bar.UpdateState(true,true,ModeName);
                Notice("");
                status.Text="Ouvindo • F9 desliga";
                result.Text="Ouvindo pelo Realtime. Diga “cancelar” para parar a tarefa ou pressione F9 para desligar.";
                if(submitText && compact && !String.IsNullOrWhiteSpace(prompt.Text)) Run();
            },(text,final)=>{
                if(ready && !token.IsCancellationRequested) Heard(text,final);
            },()=>speak.Checked,output=>say=output,token,text=>{
                if(ready && life==listening && !token.IsCancellationRequested) ShowReply(text,true);
            });
        } catch(Exception ex) {
            if(!token.IsCancellationRequested) failure=ex is InvalidDataException?ex.Message:
                "Falha ao preparar voz ("+ex.GetType().Name+"). Confira a rede e o microfone. Desmarque Voz contínua para usar texto.";
        } finally {
            StopAll();
            Desktop.UnregisterHotKey(handle,2);
            say=null; ready=false; listening=null; life.Dispose();
            if(!IsDisposed) {
                level.Value=0; continuous.Enabled=true; stop.Enabled=false;
                status.Text="Microfone desligado";
                bar.UpdateState(false,false,ModeName);
                Notice(failure??lastReply);
                RestoreBar();
                result.Text=failure??"Escuta encerrada. Clique em Iniciar para ouvir novamente.";
            }
        }
    }
    internal async void Heard(string text,bool final) {
        if(playing || IsDisposed) return;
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
        if(!final) return;
        if(Voice.StopWord(text)) {
            status.Text="Ouvindo • F9 desliga";
            previousRequest=conversation="";
            prompt.Clear();
            result.Text="Tarefa cancelada. Ouvindo o próximo pedido.";
            Notice(result.Text);
            return;
        }
        string command=text.ToLowerInvariant().TrimEnd('!', '.', '?');
        if(command=="encerrar conversa" || command=="desligar microfone") { StopAll(); return; }
        status.Text="Ouvindo • F9 desliga";
        queued=text;
        prompt.Text=text;
        result.Text="Reconhecido: "+text+" • F9 cancela";
        await Task.Delay(120);
        while(current==turn && busy && !IsDisposed) await Task.Delay(30);
        if(current!=turn || IsDisposed || queued==null) return;
        queued=null;
        Run();
    }
    async Task Answer(string message,CancellationToken token) {
        ShowReply(message);
        result.Clear();
        if(!compact) { Show(); Activate(); }
        if(!speak.Checked) return;
        if(ready && say!=null) {
            try { await say(message); }
            catch(Exception) { if(!token.IsCancellationRequested) result.Text="Falha ao enviar a resposta ao Realtime."; }
            return;
        }
        using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(token)) {
            timeout.CancelAfter(TimeSpan.FromSeconds(35));
            playing=true;
            status.Text="Falando • F9 para";
            try { await Task.Run(()=>Voice.Speak(message,timeout.Token),timeout.Token); }
            catch(Exception) { if(!token.IsCancellationRequested) result.Text="Voz de saída indisponível."; }
            finally { playing=false; status.Text=ready?"Ouvindo • F9 desliga":"Microfone desligado"; }
        }
    }
    async void Account() {
        if(listening!=null) { result.Text="Desligue a voz com F9 antes de conectar."; return; }
        if(busy) return;
        busy=true;
        session=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try {
            result.Text="Localizando o Codex…";
            var cli=await Task.Run(()=>new Codex());
            result.Text="Conclua o login no navegador. Se ele não abrir, use codex login no PowerShell.";
            await cli.Login(session.Token);
            await cli.Verify(session.Token);
            result.Text="ChatGPT conectado. Clique em Iniciar.";
        } catch(InvalidDataException ex) { result.Text=ex.Message; }
        catch(OperationCanceledException) { result.Text="Tempo esgotado. Tente conectar novamente."; }
        catch(Exception) { result.Text="Não foi possível abrir o Codex CLI. Confira a instalação no LEIA-ME."; }
        finally { session.Dispose(); session=null; busy=false; }
    }
    async void Run() {
        if(busy) return;
        if(ready && !compact) CollapseToBar();
        int requestTurn=turn;
        string task=prompt.Text.Trim();
        bool readOnly=mode.SelectedIndex==0;
        bool auto=mode.SelectedIndex==2;
        if(auto && conversation!="") task=conversation+"\nResposta do usuário: "+task;
        else if(ready && previousRequest!="" && previousRequest!=task)
            task="Contexto anterior, não repita ações: "+Brain.Json(previousRequest)+"\nPedido atual, substitui o anterior: "+task;
        if(ready) previousRequest=prompt.Text.Trim();
        conversation="";
        if(String.IsNullOrWhiteSpace(prompt.Text)) { result.Text="Digite ou dite seu pedido."; return; }
        busy=true; stop.Enabled=true;
        session=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var token=session.Token;
        var handle=Handle;
        string history="",last="";
        int repeats=0;
        try {
            result.Text="Verificando o login do ChatGPT…";
            var cli=await Task.Run(()=>new Codex());
            await cli.Verify(token);
            token.ThrowIfCancellationRequested();
            if((!auto && !Desktop.RegisterHotKey(handle,1,0x4000,119)) || (listening==null && !Desktop.RegisterHotKey(handle,2,0x4000,120)))
                throw new InvalidDataException("F8 ou F9 indisponível. Feche outros programas que usam esses atalhos.");
            Hide();
            using(var hint=new Hint()) {
                Rectangle bounds=Screen.PrimaryScreen.Bounds;
                if(compact && auto) Notice("Preparando a tarefa…");
                else hint.Present(bounds,"BRISA   /   Preparando",auto?"Automático ligado. F9 para interromper.":"Ative a janela desejada no monitor principal. Início em 3 segundos.","F9   Cancelar");
                await Task.Delay(auto?950:3000,token);
                for(int i=1;i<=(auto?25:12);i++) {
                    hint.Opacity=0;
                    if(compact) bar.Opacity=0;
                    await Task.Delay(auto?80:280,token);
                    var window=Desktop.GetForegroundWindow();
                    Desktop.Check(window,bounds,token);
                    if(auto) Automatic.Guard(window);
                    byte[] image=Desktop.Capture(bounds);
                    RestoreBar();
                    if(compact && auto) Notice("Analisando a tela…");
                    else hint.Present(bounds,"BRISA   /   Etapa "+i,"Analisando a tela…",ready?"Ouvindo • fale para mudar ou F9 para desligar":"F9   Parar e editar o pedido");
                    var step=await cli.Ask(task,history,image,readOnly,token,auto);
                    Desktop.Check(window,bounds,token);
                    token.ThrowIfCancellationRequested();
                    result.Text=step.message;
                    if(step.action=="done" || step.action=="ask") {
                        hint.Hide();
                        conversation=step.action=="ask"?task+"\nPergunta do Brisa: "+step.message:"";
                        if(step.action=="ask") prompt.Clear();
                        await Answer(step.message,token);
                        return;
                    }
                    if(auto) {
                        if(step.action=="point") {
                            hint.Present(bounds,"BRISA",step.message,"F9   Fechar",Desktop.Target(bounds,step));
                            await Task.Delay(3500,token);
                            hint.Hide();
                            await Answer(step.message,token);
                            return;
                        }
                        string signature=step.action+"|"+step.x+"|"+step.y+"|"+step.value;
                        repeats=signature==last?repeats+1:0;
                        if(repeats>=2 || (repeats>0 && (step.action=="open" || step.action=="note" || step.action=="type")))
                            throw new InvalidDataException("Ação repetida. Confira a tela antes de continuar.");
                        last=signature;
                        if(compact) Notice(step.message);
                        else hint.Present(bounds,"BRISA   /   Automático",step.message,ready?"Ouvindo • F9 desliga":"F9   Parar",step.Pointer?(Point?)Desktop.Target(bounds,step):null);
                        await Task.Delay(240,token);
                        hint.Opacity=0;
                        if(compact && step.Pointer) bar.Opacity=0;
                        await Task.Delay(45,token);
                        await Automatic.Execute(step,bounds,window,token);
                        RestoreBar();
                        history+="\n"+Brain.Json(step);
                        await Task.Delay(250,token);
                        continue;
                    }
                    bool point=step.action=="point";
                    string description=step.Describe();
                    hint.Present(bounds,"BRISA   /   "+(step.action=="type"?"Digitar":description),
                        step.action=="type"?"«"+step.value+"»":step.message,
                        point?"F8   Fechar      F9   Parar":"F8   Executar esta ação      F9   Parar e editar",
                        step.Pointer?(Point?)Desktop.Target(bounds,step):null);
                    await Approve(token);
                    if(point) { ShowReply(step.message); result.Clear(); return; }
                    hint.Opacity=0;
                    if(compact && step.Pointer) bar.Opacity=0;
                    await Task.Delay(220,token);
                    await Desktop.Act(step,bounds,window,token);
                    RestoreBar();
                    history+="\n"+Brain.Json(step);
                    await Task.Delay(720,token);
                }
                result.Text="Limite de ações atingido. Confira o resultado antes de continuar.";
            }
        } catch(OperationCanceledException) {
            if(requestTurn==turn) result.Text="Sessão interrompida ou tempo esgotado. Você pode editar o pedido e reiniciar.";
        } catch(InvalidDataException ex) { result.Text=ex.Message; }
        catch(Exception ex) { result.Text="Sessão interrompida ("+ex.GetType().Name+"). Confira o Codex CLI e a janela ativa."; }
        finally {
            Desktop.UnregisterHotKey(handle,1); if(listening==null) Desktop.UnregisterHotKey(handle,2);
            session.Dispose(); session=null; busy=false;
            if(!IsDisposed) {
                stop.Enabled=listening!=null;
                if(ready && turn==requestTurn && queued==null) prompt.Clear();
                if(compact) {
                    if(turn==requestTurn && result.TextLength>0) Notice(result.Text);
                    RestoreBar();
                } else { Show(); Activate(); prompt.Focus(); }
            }
        }
    }
}
