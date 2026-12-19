using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Brand {
    // Keep the streams alive for the lifetime of the shared GDI+ images.
    static readonly System.IO.MemoryStream png=new(Embedded.Read("brisa.png"));
    static readonly System.IO.MemoryStream ico=new(Embedded.Read("brisa.ico"));
    internal static readonly Image Image=System.Drawing.Image.FromStream(png);
    internal static readonly Icon Icon=new Icon(ico,32,32);
}

// Independent top-level window so hiding the editor doesn't hide the microphone.
sealed class FloatingBar : Form {
    readonly Button toggle;
    internal readonly Button microphone;
    bool muted;
    void PaintMic(object sender,PaintEventArgs e) {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var color=!microphone.Enabled?Color.FromArgb(142,153,178):muted?Color.White:mint;
        using var pen=new Pen(color,2*scale) {StartCap=LineCap.Round,EndCap=LineCap.Round};
        g.TranslateTransform(microphone.Width/2f,microphone.Height/2f);
        using var capsule=new GraphicsPath();
        capsule.AddRoundedRectangle(new RectangleF(-4*scale,-11*scale,8*scale,14*scale),new SizeF(4*scale,4*scale));
        g.DrawPath(pen,capsule);
        g.DrawArc(pen,-8*scale,-9*scale,16*scale,16*scale,0,180);
        g.DrawLine(pen,0,7*scale,0,11*scale);
        g.DrawLine(pen,-4*scale,11*scale,4*scale,11*scale);
        if(muted) {
            using var gap=new Pen(microphone.BackColor,5*scale);
            g.DrawLine(gap,-10*scale,-10*scale,10*scale,10*scale);
            g.DrawLine(pen,-10*scale,-10*scale,10*scale,10*scale);
        }
    }
    internal void MicState(bool live,bool silent,bool changing=false) {
        muted=silent;
        microphone.Enabled=live && !changing;
        microphone.BackColor=muted?Color.FromArgb(166,48,72):Color.FromArgb(47,54,78);
        microphone.AccessibleName=!live?"Microfone desligado":changing?"Ajustando microfone":muted?"Reativar microfone":"Silenciar microfone";
        info.SetToolTip(microphone,microphone.AccessibleName);
        microphone.Invalidate();
        if(live) {
            state.Text=changing?"Ajustando…":muted?"Microfone mudo":"Brisa  ·  Ouvindo";
            state.ForeColor=muted?Color.FromArgb(255,175,185):mint;
        }
        if(!live || muted || changing) Meter(0);
    }

    readonly Label state=new Label(),body=new Label();
    readonly float scale;
    readonly ToolTip info=new ToolTip {AutoPopDelay=10000};
    internal void Metrics(int actions,int requests,long first,long planning,long total,bool compat,string capture,int images,int uia,long gap) {
        if(IsDisposed) return;
        info.SetToolTip(state,$"{actions} ações ({uia} por acessibilidade) · {requests} planos · {images} imagens · {capture} · {(compat?"compatibilidade":"sessão")}\nPrimeira ação {(first<0?"—":first+" ms")} · intervalo médio {(gap<0?"—":gap+" ms")} · IA {planning} ms · total {total} ms");
    }
    protected override void Dispose(bool disposing) {
        if(disposing) info.Dispose();
        base.Dispose(disposing);
    }
    int peak;
    Point drag;
    readonly Color mint=Color.FromArgb(110,239,202);
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void WndProc(ref Message m) {
        // MA_NOACTIVATE still delivers button clicks to the bar.
        if(m.Msg==0x21) { m.Result=new IntPtr(3); return; }
        base.WndProc(ref m);
    }
    protected override CreateParams CreateParams {
        get { var p=base.CreateParams; p.ExStyle|=0x08000000|0x80; return p; }
    }
    int Px(int value) { return (int)Math.Round(scale*value); }
    enum Symbol { Mic, Play, Stop, Setup, Wait, Open, Exit }
    void LabelButton(Button b,Symbol symbol,string action) {
        b.Tag=symbol;
        b.AccessibleName=action;
        info.SetToolTip(b,action);
        b.Invalidate();
    }
    Button AddButton(Symbol symbol,string action,int x,Action click) {
        var b=new Button {FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
            BackColor=Color.FromArgb(47,54,78),ForeColor=Color.White,TabStop=false};
        b.SetBounds(Px(x),Px(9),Px(36),Px(36));
        using var outline=new GraphicsPath();
        outline.AddRoundedRectangle(b.ClientRectangle,new Size(Px(11),Px(11)));
        b.Region=new Region(outline);
        b.FlatAppearance.BorderSize=0;
        if(symbol==Symbol.Exit) b.FlatAppearance.MouseOverBackColor=Color.FromArgb(154,52,75);
        LabelButton(b,symbol,action);
        b.Paint+=PaintSymbol;
        b.Click+=delegate { click(); };
        Controls.Add(b);
        return b;
    }
    void PaintSymbol(object sender,PaintEventArgs e) {
        var b=(Button)sender;
        var symbol=(Symbol)b.Tag;
        if(symbol==Symbol.Mic) { PaintMic(sender,e); return; }
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform(b.Width/2f,b.Height/2f);
        g.ScaleTransform(scale,scale);
        using var brush=new SolidBrush(b.Enabled?b.ForeColor:Color.FromArgb(80,76,93));
        using var pen=new Pen(brush,1.9f) {StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        switch(symbol) {
            case Symbol.Play:
                g.FillPolygon(brush,new PointF[]{new(-5,-9),new(9,0),new(-5,9)});
                break;
            case Symbol.Stop:
                g.FillRoundedRectangle(brush,new Rectangle(-7,-7,14,14),new Size(3,3));
                break;
            case Symbol.Setup:
                g.DrawEllipse(pen,-3,-3,6,6);
                g.DrawEllipse(pen,-7,-7,14,14);
                for(int i=0;i<8;i++) { g.DrawLine(pen,0,-7,0,-9); g.RotateTransform(45); }
                break;
            case Symbol.Wait:
                for(int i=-6;i<=6;i+=6) g.FillEllipse(brush,i-2,-2,4,4);
                break;
            case Symbol.Open:
                g.DrawRoundedRectangle(pen,new Rectangle(-9,-8,18,16),new Size(3,3));
                g.DrawLine(pen,-9,-3,9,-3);
                g.DrawLine(pen,-3,-3,-3,8);
                break;
            case Symbol.Exit:
                g.DrawLine(pen,-6,-6,6,6); g.DrawLine(pen,6,-6,-6,6);
                break;
        }
    }
    internal void Reveal() {
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        Place(new Point(area.Left+(area.Width-Width)/2,area.Bottom-Height-Px(22)),area);
        if(!Visible) Show();
        BringToFront();
    }
    internal FloatingBar(Action startStop,Action open,Action mute) {
        Text="Brisa"; Icon=Brand.Icon;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false; TopMost=true; DoubleBuffered=true;
        AutoScaleMode=AutoScaleMode.None;
        BackColor=Color.FromArgb(22,27,46);
        ForeColor=Color.White;
        var area=Screen.PrimaryScreen.WorkingArea;
        using(var g=CreateGraphics()) scale=Math.Min(g.DpiX/96f,(area.Width-16)/412f);
        Font=new Font("Segoe UI",Px(14),GraphicsUnit.Pixel);
        state.SetBounds(Px(55),0,Px(147),Px(54));
        state.TextAlign=ContentAlignment.MiddleLeft;
        state.Font=new Font(Font,FontStyle.Bold);
        state.AutoEllipsis=true; state.UseMnemonic=false;
        body.Visible=false; body.UseMnemonic=false; body.AutoEllipsis=true;
        body.ForeColor=Color.FromArgb(235,239,255);
        Controls.Add(state); Controls.Add(body);
        microphone=AddButton(Symbol.Mic,"Microfone desligado",235,mute);
        toggle=AddButton(Symbol.Play,"Iniciar",279,startStop);
        AddButton(Symbol.Open,"Abrir",323,open);
        var exit=AddButton(Symbol.Exit,"Encerrar o Brisa",367,Close);
        exit.BackColor=BackColor;
        foreach(Control c in new Control[]{this,state,body}) {
            c.Cursor=Cursors.SizeAll;
            c.MouseDown+=(sender,e)=>{
                if(e.Button==MouseButtons.Left) drag=PointToClient(Cursor.Position);
            };
            c.MouseMove+=(sender,e)=>{
                if(e.Button!=MouseButtons.Left || !((Control)sender).Capture) return;
                var p=Cursor.Position;
                Place(new Point(p.X-drag.X,p.Y-drag.Y),Screen.FromPoint(p).WorkingArea);
            };
        }
        ClientSize=new Size(Px(412),Px(54));
        Location=new Point(area.Left+(area.Width-Width)/2,area.Bottom-Height-Px(22));
        RoundEdges();
        UpdateState(false,false,"Automático");
    }
    void Place(Point p,Rectangle area) {
        Location=new Point(Math.Max(area.Left,Math.Min(p.X,area.Right-Width)),
            Math.Max(area.Top,Math.Min(p.Y,area.Bottom-Height)));
    }
    void RoundEdges() {
        int d=Px(32);
        using(var path=new GraphicsPath()) {
            path.AddArc(0,0,d,d,180,90); path.AddArc(Width-d,0,d,d,270,90);
            path.AddArc(Width-d,Height-d,d,d,0,90); path.AddArc(0,Height-d,d,d,90,90);
            path.CloseFigure();
            Region=new Region(path);
        }
    }
    internal void Connection(Setup phase) {
        bool ok=phase==Setup.Ready, wait=phase==Setup.Checking;
        state.Text=phase switch {
            Setup.Ready=>"Tudo pronto", Setup.Checking=>"Verificando…",
            Setup.Missing=>"Instalar Codex", Setup.WebView=>"Preparar voz",
            Setup.Microphone=>"Microfone", Setup.Broken=>"Verificar conta",
            Setup.BadPath=>"Ajustar Codex", _=>"Entrar na conta"
        };
        state.ForeColor=ok?mint:wait?Color.White:Color.FromArgb(255,208,143);
        toggle.Enabled=!wait;
        LabelButton(toggle,ok?Symbol.Play:wait?Symbol.Wait:Symbol.Setup,ok?"Iniciar":wait?"Aguarde":"Configurar");
        toggle.BackColor=ok?mint:Color.FromArgb(255,215,159);
        toggle.ForeColor=BackColor;
    }
    internal void UpdateState(bool active,bool listening,string mode,bool ended=false) {
        state.Text="Brisa  ·  "+(ended?"Executando":listening?"Ouvindo":active?"Conectando…":mode);
        state.ForeColor=listening && !ended?mint:Color.White;
        toggle.Enabled=true;
        LabelButton(toggle,active?Symbol.Stop:Symbol.Play,active?"Parar (F9)":"Iniciar");
        toggle.BackColor=active?Color.FromArgb(109,47,65):mint;
        toggle.ForeColor=active?Color.White:BackColor;
        MicState(listening && !ended,listening && !ended && muted);
    }
    internal void Meter(int value) {
        if(peak==value) return;
        peak=value; Invalidate(new Rectangle(Px(199),0,Px(35),Px(54)));
    }
    internal string Message { get { return body.Text; } }
    internal void Display(string text) {
        if(IsDisposed || text==body.Text) return;
        var area=Screen.FromRectangle(Bounds).WorkingArea;
        int bottom=Bottom, w=Width-Px(40);
        int h=String.IsNullOrWhiteSpace(text)?0:Math.Min(Px(112),
            TextRenderer.MeasureText(text,Font,new Size(w,0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+Px(4));
        body.SetBounds(Px(20),Px(54),w,h);
        body.Text=text; body.Visible=h>0;
        int height=Px(54)+(h==0?0:h+Px(12));
        if(Height!=height) {
            bool above=Top+Height/2<area.Top+area.Height/2;
            Height=height;
            Place(new Point(Left,above?Top:bottom-height),area);
            RoundEdges();
        }
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(Brand.Image,new Rectangle(Px(10),Px(9),Px(36),Px(36)));
        using(var pen=new Pen(muted?Color.FromArgb(255,175,185):mint,Px(3))) {
            pen.StartCap=pen.EndCap=LineCap.Round;
            for(int i=0;i<5;i++) {
                int h=Px(2+(2-Math.Abs(2-i))*(2+peak/25));
                int x=Px(204+i*5);
                e.Graphics.DrawLine(pen,x,Px(27)-h,x,Px(27)+h);
            }
        }
    }
}
