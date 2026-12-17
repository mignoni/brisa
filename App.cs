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
        Show(); Refresh();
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
    TextBox prompt=new TextBox(), result=new TextBox();
    CheckBox guide=new CheckBox();
    CancellationTokenSource session;
    TaskCompletionSource<bool> pending;
    bool busy;
    Color ink=Color.FromArgb(26,35,70);
    Color blue=Color.FromArgb(59,66,188);
    [STAThread] static void Main() {
        Desktop.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Application.Run(new Brisa());
    }
    T Put<T>(T control,int x,int y,int width,int height,string text) where T:Control {
        control.SetBounds(x,y,width,height);
        control.Text=text; control.ForeColor=ink;
        Controls.Add(control); return control;
    }
    Button ActionButton(string text,int x,int width,EventHandler click,bool primary=false) {
        var b=Put(new Button(),x,342,width,44,text);
        b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0;
        b.BackColor=primary?blue:Color.FromArgb(228,233,249);
        b.ForeColor=primary?Color.White:ink;
        b.Cursor=Cursors.Hand; b.Click+=click; return b;
    }
    public Brisa() {
        Text="Brisa   •   Assistente para Windows";
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
        AutoScaleMode=AutoScaleMode.None;
        Font=new Font("Segoe UI",15,GraphicsUnit.Pixel);
        BackColor=Color.FromArgb(247,249,255);
        ClientSize=new Size(566,565);
        Put(new Label(),24,14,220,48,"Brisa").Font=new Font("Segoe UI",32,FontStyle.Bold,GraphicsUnit.Pixel);
        Put(new Label(),318,30,225,27,"F8  Aprovar     /     F9  Parar").TextAlign=ContentAlignment.MiddleRight;
        Put(new Label(),26,69,510,25,"O que você quer fazer?");
        prompt.Multiline=true; prompt.ScrollBars=ScrollBars.Vertical;
        Put(prompt,27,96,512,83,""); prompt.MaxLength=2000;
        Put(guide,27,185,517,31,"Só orientar  •  Mostrar onde clicar, sem controlar o computador");
        guide.Checked=true;
        Put(new Label(),26,226,260,24,"Conta do ChatGPT via Codex CLI");
        var login=ActionButton("Conectar",290,119,delegate { Account(true); });
        login.Top=223;
        var check=ActionButton("Verificar",420,119,delegate { Account(false); });
        check.Top=223;
        Put(new Label(),26,251,260,25,"Use o login do navegador.");
        Put(new Label(),26,286,518,50,"Verificar envia uma imagem de teste ao Codex. Iniciar envia seu pedido e a tela principal a cada etapa. Ambos consomem uso do plano.");
        ActionButton("Ditar  ·  Win + H",27,149,delegate {
            prompt.Focus();
            try { Desktop.Dictate(); } catch { result.Text="Use Win + H no campo do pedido."; }
        });
        ActionButton("Testar guia",187,135,delegate { Run(true); });
        ActionButton("Iniciar",333,206,delegate { Run(false); },true);
        var note=ActionButton("Abrir Bloco de Notas e inserir o texto acima  •  sem F8",27,512,delegate { WriteNote(); });
        note.Top=396;
        result.Multiline=true; result.ReadOnly=true; result.ScrollBars=ScrollBars.Vertical;
        result.BorderStyle=BorderStyle.None; result.BackColor=BackColor;
        Put(result,27,451,512,102,"Abra o aplicativo desejado antes de iniciar.\r\n\r\nExperimente “Onde clico para mudar a fonte?” ou desmarque Só orientar e peça “Digite Bom dia no campo ativo”.");
        float scale;
        using(var g=CreateGraphics()) scale=g.DpiX/96f;
        scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-55)/565f,(Screen.PrimaryScreen.WorkingArea.Width-24)/566f));
        Scale(new SizeF(scale,scale));
        Font=new Font("Segoe UI",15*scale,GraphicsUnit.Pixel);
        Controls[0].Font=new Font("Segoe UI",32*scale,FontStyle.Bold,GraphicsUnit.Pixel);
        FormClosing+=delegate { if(session!=null) session.Cancel(); };
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x312 && session!=null) {
            if(m.WParam.ToInt32()==2) session.Cancel();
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
    async void WriteNote() {
        if(busy) return;
        var handle=Handle;
        busy=true;
        session=new CancellationTokenSource();
        try {
            if(!Desktop.RegisterHotKey(handle,2,0x4000,120))
                throw new InvalidDataException("F9 indisponível. Feche o programa que usa esse atalho.");
            result.Text="Abrindo o Bloco de Notas… F9 cancela antes da inserção.";
            await Note.Write(prompt.Text,session.Token);
            result.Text="Texto inserido no Bloco de Notas. A nota não foi salva pelo Brisa.";
        } catch(OperationCanceledException) { result.Text="Nota cancelada."; }
        catch(InvalidDataException ex) { result.Text=ex.Message; }
        catch(Exception) { result.Text="Confira se o Bloco de Notas está instalado e se abriu em uma janela vazia."; }
        finally {
            Desktop.UnregisterHotKey(handle,2);
            session.Dispose(); session=null; busy=false;
        }
    }
    async void Account(bool login) {
        if(busy) return;
        busy=true;
        session=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try {
            result.Text="Localizando o Codex…";
            var cli=await Task.Run(()=>new Codex());
            if(login) {
                result.Text="Conclua o login no navegador. Se ele não abrir, use codex login no PowerShell e depois clique em Verificar.";
                await cli.Login(session.Token);
                result.Text="Login registrado no Codex. Clique em Verificar para testar o acesso ao modelo.";
            } else {
                result.Text="Testando o Codex com uma imagem de exemplo, sem capturar sua tela…";
                await cli.TestVision(session.Token);
                result.Text="Teste aprovado. O Codex respondeu e localizou o alvo na imagem de exemplo. Mouse e teclado não foram testados.";
            }

        } catch(InvalidDataException ex) { result.Text=ex.Message; }
        catch(OperationCanceledException) { result.Text="Tempo esgotado. Tente conectar novamente."; }
        catch(Exception) { result.Text="Não foi possível abrir o Codex CLI. Confira a instalação no LEIA-ME."; }
        finally { session.Dispose(); session=null; busy=false; }
    }
    async void Run(bool demo) {
        if(busy) return;
        string task=prompt.Text.Trim();
        bool readOnly=guide.Checked;
        if(!demo && task=="") { result.Text="Digite ou dite seu pedido."; return; }
        busy=true;
        session=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var token=session.Token;
        var handle=Handle;
        string history="";
        try {
            Codex cli=null;
            if(!demo) {
                result.Text="Verificando o login do ChatGPT…";
                cli=await Task.Run(()=>new Codex());
                await cli.Verify(token);
                token.ThrowIfCancellationRequested();
            }
            if(!Desktop.RegisterHotKey(handle,1,0x4000,119) || !Desktop.RegisterHotKey(handle,2,0x4000,120))
                throw new InvalidDataException("F8 ou F9 indisponível. Feche outros programas que usam esses atalhos.");
            Hide();
            using(var hint=new Hint()) {
                Rectangle bounds=Screen.PrimaryScreen.Bounds;
                hint.Present(bounds,"BRISA   /   Preparando","Ative a janela desejada no monitor principal. Início em 3 segundos.","F9   Cancelar");
                await Task.Delay(3000,token);
                for(int i=1;i<=12;i++) {
                    hint.Hide();
                    await Task.Delay(280,token);
                    var window=Desktop.GetForegroundWindow();
                    Step step;
                    if(demo) step=new Step {action="point",message="Este círculo mostra o alvo. O teste não captura sua tela nem envia dados.",x=500,y=500,value=""};
                    else {
                        Desktop.Check(window,bounds,token);
                        byte[] image=Desktop.Capture(bounds);
                        hint.Present(bounds,"BRISA   /   Etapa "+i,"Analisando a tela…","F9   Parar e editar o pedido");
                        step=await cli.Ask(task,history,image,readOnly,token);
                        Desktop.Check(window,bounds,token);
                    }
                    token.ThrowIfCancellationRequested();
                    result.Text=step.message;
                    if(step.action=="done") return;
                    bool point=step.action=="point";
                    string description=step.Describe();
                    hint.Present(bounds,"BRISA   /   "+(step.action=="type"?"Digitar":description),
                        step.action=="type"?"«"+step.value+"»":step.message,
                        point?"F8   Fechar      F9   Parar":"F8   Executar esta ação      F9   Parar e editar",
                        step.Pointer?(Point?)Desktop.Target(bounds,step):null);
                    await Approve(token);
                    if(point) return;
                    hint.Hide();
                    await Task.Delay(220,token);
                    await Desktop.Act(step,bounds,window,token);
                    history+="\n"+Brain.Json(step);
                    await Task.Delay(720,token);
                }
                result.Text="Limite de 12 ações atingido. Confira o resultado antes de continuar.";
            }
        } catch(OperationCanceledException) {
            result.Text="Sessão interrompida ou tempo esgotado. Você pode editar o pedido e reiniciar.";
        } catch(InvalidDataException ex) { result.Text=ex.Message; }
        catch(Exception ex) { result.Text="Sessão interrompida ("+ex.GetType().Name+"). Confira o Codex CLI e a janela ativa."; }
        finally {
            Desktop.UnregisterHotKey(handle,1); Desktop.UnregisterHotKey(handle,2);
            session.Dispose(); session=null; busy=false;
            if(!IsDisposed) { Show(); Activate(); prompt.Focus(); }
        }
    }
}
