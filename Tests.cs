using System.Text.Json.Nodes;
using System.Text.Json;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.IO;
using System.Runtime.InteropServices;
partial class Brisa {
    internal async Task TestMute(WebAudio audio) {
        media=audio;
        ready=true;
        bar.UpdateState(true,true,"Automático");
        using var running=session=new System.Threading.CancellationTokenSource();
        try {
            foreach(bool silent in new[]{true,false}) {
                bar.microphone.PerformClick();
                for(int i=0;i<100 && changingMic;i++) await Task.Delay(30);
                AssertMic(!changingMic && muted==silent);
                var sender=await audio.SenderState();
                Console.WriteLine("Mic test "+sender);
                AssertMic(sender==(silent?"""["connected",false,false]""":"""["connected",true,false]"""));
                AssertMic(bar.microphone.AccessibleName==(silent?"Reativar microfone":"Silenciar microfone"));
                if(silent) {
                    Heard("cancelar",false);
                    Heard("cancelar",true);
                    AssertMic(!running.IsCancellationRequested);
                }
            }
        } finally {session=null; media=null; ready=false;}
        static void AssertMic(bool success) {
            if(!success) throw new Exception("Falha na verificação do microfone");
        }
    }
}
class Tests {
    static void Assert(bool ok) { if(!ok) throw new Exception("Falha no teste"); }
    static void Reject(Action check) {
        try { check(); } catch(InvalidDataException) { return; }
        throw new Exception("Aceitou ação inválida");
    }
    static void TestDiscovery() {
        var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")));
        try {
            Assert(Codex.FindCli(root.FullName)==null);
            foreach(var sub in new[]{"bin","codex"}) {
                var exe=Path.Combine(root.FullName,@"node_modules\@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc".Replace('\\',Path.DirectorySeparatorChar),sub,"codex.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(exe));
                File.WriteAllText(exe,"");
                Assert(Codex.FindCli(root.FullName)==exe);
                File.Delete(exe);
            }
            var app=Path.Combine(root.FullName,@"app\resources\codex.exe".Replace('\\',Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(app));
            File.WriteAllText(app,"");
            Assert(Codex.DesktopCli(root.FullName)==app);
        } finally { root.Delete(true); }
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h,int msg,int count,System.Text.StringBuilder text);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);

    static void TestNotepad() {
        var app=new System.Windows.Forms.Form();
        Exception error=null;
        app.Shown+=async delegate {
            try {
                const string sample="Olá, eu sou o Brisa!\r\nAção & teste.";
                await Note.Write(sample,System.Threading.CancellationToken.None);
                var edit=FindWindowEx(Desktop.GetForegroundWindow(),IntPtr.Zero,"Edit",null);
                var actual=new System.Text.StringBuilder(256);
                SendMessage(edit,13,256,actual);
                Assert(actual.ToString()==sample);
                Console.WriteLine("Notepad text verified");
            } catch(Exception e) { error=e; }
            finally { app.Close(); }
        };
        System.Windows.Forms.Application.Run(app);
        if(error!=null) throw error;
    }
    static void TestProtocol() {
        Assert(Voice.StopWord("Cancelar"));
        Assert(!Voice.StopWord("abra a calculadora"));
        string json="{\"safe\":true,\"step\":{\"action\":\"open\",\"value\":\"calc\",\"message\":\"Abrir\",\"x\":0,\"y\":0}}";
        Assert(Automatic.Parse(json).action=="open");
        Assert(Automatic.Parse(json.Replace("true","false")).action=="done");
        Reject(()=>Automatic.Parse(json.Replace("calc","cmd")));
        Reject(()=>Automatic.Parse(json.Replace("open","shell")));
        Console.WriteLine(Automatic.Schema());
    }
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,int msg,int w,int l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out System.Drawing.Rectangle rect);
    static void TestConcurrentLaunch() {
        var folder=Directory.CreateTempSubdirectory("Brisa-");
        var copy=Path.Combine(folder.FullName,"Brisa (2).exe");
        try {
            File.Copy(Path.GetFullPath("Brisa.exe"),copy);
            using var a=System.Diagnostics.Process.Start(Path.GetFullPath("Brisa.exe"));
            using var b=System.Diagnostics.Process.Start(copy);
            try {
                for(int i=0;i<300;i++) {
                    var bar=FindWindow(null,"Brisa");
                    GetWindowThreadProcessId(bar,out uint pid);
                    if(a.HasExited!=b.HasExited && IsWindowVisible(bar)) {
                        var original=a.HasExited?b:a;
                        Assert(pid==original.Id && (a.HasExited? a:b).ExitCode==0);
                        Assert(PostMessage(bar,0x10,0,0));
                        Assert(original.WaitForExit(8000) && original.ExitCode==0);
                        Console.WriteLine("Singleton verified across concurrent launches from different paths");
                        return;
                    }
                    System.Threading.Thread.Sleep(50);
                }
                throw new Exception("Expected exactly one running Brisa");
            } finally {
                foreach(var child in new[]{a,b}) if(!child.HasExited) { child.Kill(); child.WaitForExit(); }
            }
        } finally { folder.Delete(true); }
    }

    static void TestLegacyLaunch() {
        using var editor=new System.Windows.Forms.Form { Text=SingleInstance.EditorTitle };
        var handle=editor.Handle;
        using var child=System.Diagnostics.Process.Start(Path.GetFullPath("Brisa.exe"));
        try {
            for(int i=0;i<200;i++) {
                System.Windows.Forms.Application.DoEvents();
                var dialog=FindWindow("#32770","Brisa já está aberto");
                GetWindowThreadProcessId(dialog,out uint pid);
                if(pid==child.Id) {
                    Assert(FindWindow(null,"Brisa")==IntPtr.Zero);
                    Assert(PostMessage(dialog,0x10,0,0));
                    Assert(child.WaitForExit(8000) && child.ExitCode==0);
                    Console.WriteLine("Singleton verified with simulated legacy editor");
                    return;
                }
                System.Threading.Thread.Sleep(50);
            }
            throw new Exception("Missing legacy version warning");
        } finally { if(!child.HasExited) child.Kill(); }
    }
    static void TestStartup() {
        using(var app=System.Diagnostics.Process.Start(Path.GetFullPath("Brisa.exe"))) {
            try {
                for(int n=0;n<100 && !app.HasExited;n++) {
                    var bar=FindWindow(null,"Brisa");
                    uint pid;
                    GetWindowThreadProcessId(bar,out pid);
                    if(pid==app.Id && IsWindowVisible(bar)) {
                        Assert(FindWindow(null,"Brisa   •   Assistente para Windows")==IntPtr.Zero || !IsWindowVisible(FindWindow(null,"Brisa   •   Assistente para Windows")));
                        Assert(SetWindowPos(bar,IntPtr.Zero,20,20,0,0,0x15));
                        using(var second=System.Diagnostics.Process.Start(Path.GetFullPath("Brisa.exe"))) {
                            if(!second.WaitForExit(10000)) { second.Kill(); throw new Exception("Duplicate stayed open"); }
                            Assert(second.ExitCode==0 && !app.HasExited);
                            for(int i=0;i<60 && GetWindowRect(bar,out var pos) && pos.Y==20;i++)
                                System.Threading.Thread.Sleep(50);
                            Assert(GetWindowRect(bar,out var restored) && restored.Y!=20);
                            Assert(FindWindow(null,"Brisa")==bar && IsWindowVisible(bar));
                        }
                        Console.WriteLine("Singleton verified: second launch revealed the original bar");
                        Assert(PostMessage(bar,0x10,0,0));
                        if(!app.WaitForExit(8000)) throw new Exception("Bar did not close");
                        Assert(app.ExitCode==0);
                        return;
                    }
                    System.Threading.Thread.Sleep(100);
                }
                throw new Exception("No visible Brisa bar");
            } finally { if(!app.HasExited) app.Kill(); }
        }
    }
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    static void TestAuto() {
        Environment.SetEnvironmentVariable("BRISA_CODEX_EXE",System.Windows.Forms.Application.ExecutablePath);
        var target=new System.Windows.Forms.Form();
        var field=new System.Windows.Forms.TextBox();
        field.AccessibleName="Texto";
        target.Controls.Add(field);
        bool invoked=false;
        var details=new System.Windows.Forms.Button {Top=45,Text="Detalhes",AccessibleName="Detalhes"};
        details.Click+=delegate {invoked=true;};
        target.Controls.Add(details);
        Exception error=null;
        target.Shown+=async delegate {
            try {
                using(var app=new Brisa()) {
                    app.Show();
                    for(int n=0;n<150 && app.phase==Setup.Checking;n++) await Task.Delay(100);
                    Console.WriteLine("Connection status "+app.phase);
                    Assert(app.phase==Setup.Ready);
                    var primary=app.Controls.OfType<System.Windows.Forms.Button>().Single();
                    foreach(var check in new[]{("Not logged in",Setup.Login),("Logged in using an API key",Setup.Key),("Unknown",Setup.Broken),("Logged in using ChatGPT",Setup.Ready)}) {
                        Environment.SetEnvironmentVariable("BRISA_TEST_LOGIN",check.Item1);
                        app.CheckSetup();
                        for(int n=0;n<150 && app.phase==Setup.Checking;n++) await Task.Delay(100);
                        Console.WriteLine("Connection check "+app.phase+" / "+primary.Text);
                        Assert(app.phase==check.Item2);
                        Assert((primary.Text=="Iniciar")==(app.phase==Setup.Ready));
                    }
                    Environment.SetEnvironmentVariable("BRISA_TEST_LOGIN",null);
                    var card=app.Controls.OfType<ConnectionCard>().Single();
                    var checks=card.Controls.OfType<System.Windows.Forms.Label>().Where(c=>c.Text.Contains("Codex CLI") || c.Text.Contains("WebView2") || c.Text.Contains("Login ChatGPT")).ToArray();
                    Assert(checks.Length==3 && checks.All(c=>!c.Visible));
                    card.ShowDetails(true);
                    Assert(checks.All(c=>c.Visible));
                    card.ShowDetails(false);
                    Assert(checks.All(c=>!c.Visible));
                    Console.WriteLine("Optional connection details verified");
                    if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true" && Directory.Exists("dist/0.0.0")) {
                        foreach(var state in new[]{Setup.Missing,Setup.Login,Setup.Ready}) {
                            app.PreviewSetup(state);
                            app.Refresh();
                            using var preview=new System.Drawing.Bitmap(app.Width,app.Height);
                            app.DrawToBitmap(preview,new System.Drawing.Rectangle(0,0,app.Width,app.Height));
                            preview.Save($"dist/0.0.0/Brisa-{state}.png",System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }
                    Assert(!app.WindowOnly && !app.bar.microphone.Enabled);
                    var icons=app.bar.Controls.OfType<System.Windows.Forms.Button>().ToArray();
                    Assert(icons.Length==4 && icons.All(b=>b.Text=="" && !String.IsNullOrWhiteSpace(b.AccessibleName)));
                    Assert(icons.Any(b=>b.AccessibleName=="Iniciar"));
                    app.bar.UpdateState(true,true,"Automático");
                    Assert(icons.Any(b=>b.AccessibleName=="Parar (F9)"));
                    if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true" && Directory.Exists("dist/0.0.0")) {
                        app.bar.Reveal();
                        app.bar.Refresh();
                        Assert(icons.All(b=>b.Visible));
                        using var toolbar=new System.Drawing.Bitmap(app.bar.Width,app.bar.Height);
                        app.bar.DrawToBitmap(toolbar,app.bar.ClientRectangle);
                        app.bar.Hide();
                        foreach(var b in icons) {
                            bool drawn=false;
                            for(int x=b.Left;x<b.Right;x++) for(int y=b.Top;y<b.Bottom;y++)
                                if(toolbar.GetPixel(x,y).G>180) drawn=true;
                            Assert(drawn);
                        }
                        toolbar.Save("dist/0.0.0/Brisa-Bar.png",System.Drawing.Imaging.ImageFormat.Png);
                    }
                    app.bar.UpdateState(false,false,"Automático");
                    app.bar.Connection(Setup.Ready);
                    Console.WriteLine("Icon controls verified");
                    app.Heard("Use a janela ativa",true);
                    Assert(app.WindowOnly);
                    app.Heard("Use o monitor inteiro",true);
                    Assert(!app.WindowOnly);
                    var options=app.Controls.OfType<System.Windows.Forms.CheckBox>();
                    var continuous=options.Single(x=>x.Text=="Voz contínua");
                    var speak=options.Single(x=>x.Text=="Falar respostas");
                    Assert(continuous.Checked && speak.Checked);
                    Assert(!app.Controls.OfType<System.Windows.Forms.ComboBox>().Any());
                    Assert(app.Controls.OfType<System.Windows.Forms.Button>().Single().Text=="Iniciar");
                    var boxes=app.Controls.OfType<System.Windows.Forms.TextBox>();
                    var replies=boxes.Single(x=>x.AccessibleName=="Respostas");
                    Assert(boxes.All(x=>x.ReadOnly));
                    app.Heard("Pare de falar as respostas",false);
                    Assert(speak.Checked);
                    app.Heard("Brisa, pare de falar as respostas, por favor.",true);
                    Assert(!speak.Checked && replies.Text.Contains("escrito"));
                    app.Heard("Volte a falar as respostas!",true);
                    Assert(speak.Checked);
                    app.Heard("Desative a voz contínua",true);
                    Assert(!continuous.Checked);
                    app.Heard("Ligue a voz contínua.",true);
                    Assert(continuous.Checked);
                    app.Heard("Nova conversa",true);
                    Assert(replies.TextLength==0);
                    speak.Checked=false;
                    for(int trial=0;trial<3;trial++) {
                        field.Clear();
                        app.Heard("Teste automático",true);
                        for(int i=0;i<50 && app.Visible;i++) await Task.Delay(100);
                        Assert(!app.Visible);
                        target.Activate(); field.Focus();
                        if(trial==1) PostMessage(app.Handle,786,2,0);
                        if(trial==2) {
                            app.Heard("troque",false);
                            app.Heard("novo pedido",true);
                            for(int i=0;i<50 && !app.Visible;i++) await Task.Delay(50);
                            Assert(replies.Text.Contains("Teste"));
                            Assert(app.Visible && field.Text=="");
                            for(int i=0;i<80 && app.Visible;i++) await Task.Delay(50);
                            Assert(!app.Visible);
                            target.Activate(); field.Focus();
                        }
                        for(int i=0;i<150 && !app.Visible;i++) await Task.Delay(100);
                        Console.WriteLine("Result: "+String.Join(" / ",boxes.Select(b=>b.Text))+" Field: "+field.Text);
                        Assert(replies.Text.Contains("Teste"));
                        Assert(app.Visible && field.Text==(trial==0?"Olá Brisa!":trial==1?"":"Novo"));
                    }
                    var previous=replies.Text;
                    app.ShowReply("Teste",true);
                    Assert(replies.Text==previous);
                    app.ShowReply("Fala do assistente",true);
                    Assert(replies.Text.StartsWith(previous) && replies.Text.EndsWith("Fala do assistente"));
                    app.CollapseToBar();
                    target.Activate(); field.Focus();
                    Assert(!app.Visible && app.bar.Visible && app.bar.TopMost && !app.bar.ShowInTaskbar);
                    Assert(app.bar.Message=="Fala do assistente");
                    var token=System.Threading.CancellationToken.None;
                    var bounds=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                    var button=await Hybrid.Locate("Onde fica o botão Detalhes?",target.Handle,bounds,token);
                    Assert(button!=null && button.action=="point");
                    Assert(await Hybrid.Locate("Mostre o campo Texto",target.Handle,bounds,token)!=null);
                    var map=await ControlsMap.Scan(target.Handle,bounds,token);
                    var table=JsonNode.Parse(map.Table).AsArray();
                    int id=(int)table.Single(row=>(string)row["name"]=="Texto")["id"];
                    field.Clear();
                    Assert(await map.Execute(new Step{action="fill",x=id,value="UIA"},token));
                    Assert(field.Text=="UIA");
                    Assert(!await map.Execute(new Step{action="fill",x=id,value="Sobrescrever"},token));
                    int control=(int)table.Single(row=>(string)row["name"]=="Detalhes")["id"];
                    Assert(await map.Execute(new Step{action="invoke",x=control,value=""},token));
                    for(int n=0;n<10 && !invoked;n++) await Task.Delay(50);
                    Assert(invoked);
                    field.Focus();
                    Console.WriteLine("Verified UIA invoke, safe fill and persistent planner");
                    field.Clear();
                    field.Focus();
                    app.Heard("Preencha o campo Texto com amostra",true);
                    for(int n=0;n<170 && !replies.Text.EndsWith("Campo verificado");n++) await Task.Delay(100);
                    Assert(field.Text=="amostra" && replies.Text.EndsWith("Campo verificado"));
                    Console.WriteLine("Decision tools verified: Codex selected UIA, then finished from local feedback without an image");
                    field.PasswordChar='*';
                    bool blocked=false;
                    try { await Hybrid.CheckInput(token); } catch(InvalidDataException) { blocked=true; }
                    Assert(blocked);
                    field.PasswordChar='\0';
                    Console.WriteLine("Hybrid UI Automation button, field and password guard verified");
                    field.Clear();
                    Console.WriteLine("Focus target={0} bar={1} editor={2}",target.Handle,app.bar.Handle,app.Handle);
                    app.Heard("novo pedido",true);
                    for(int n=0;n<150 && !replies.Text.EndsWith("Teste");n++) await Task.Delay(100);
                    Console.WriteLine("Floating result: "+app.bar.Message+" field="+field.Text);
                    Assert(app.bar.Message=="Teste" && field.Text=="Novo" && !app.Visible && app.bar.Visible && app.bar.Opacity==1);
                    Assert(Desktop.GetForegroundWindow()==target.Handle);
                    app.ShowReply("Resposta falada na barra",true);
                    Assert(app.bar.Message=="Resposta falada na barra" && !app.Visible);
                    app.bar.Controls.OfType<System.Windows.Forms.Button>().Single(b=>b.AccessibleName=="Abrir").PerformClick();
                    Assert(app.Visible && !app.bar.Visible && replies.Text.EndsWith("Resposta falada na barra"));
                    Console.WriteLine("Floating replies, focus, automatic mode and cancellation verified");
                }
            } catch(Exception e) {error=e;}
            finally {target.Close();}
        };
        System.Windows.Forms.Application.Run(target);
        if(error!=null) throw error;
    }
    static void ModelFixture() {
        string task=new StreamReader(Console.OpenStandardInput(),System.Text.Encoding.UTF8).ReadToEnd();
        string value=task.Contains("Brisa!")?"":task.Contains("\"action\":\"type\"")?"Brisa!":"Olá ";
        if(task.Contains("novo pedido")) value=task.Contains("Novo")?"":"Novo";
        var s=new Step { action=value==""?"done":"type",message="Teste",value=value };
        File.WriteAllText("reply.json",Brain.Json(new Automatic { step=s,safe=true }));
    }
    // Exercise a real Chromium UIA tree under a disposable profile, without a debugging port.
    static async Task TestBrowser() {
        string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe");
        if(!File.Exists(exe)) exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Google\Chrome\Application\chrome.exe");
        if(!File.Exists(exe)) throw new Exception("Chromium required on the Windows test image");
        var dir=Directory.CreateTempSubdirectory("BrisaBrowser-");
        var page=Path.Combine(dir.FullName,"test.html");
        var html=File.ReadAllText("docs/teste.html")
            .Replace("</article>","<input type='password' aria-label='PrivadoBrisa'></article>")
            .Replace("</body>","<script>form.addEventListener('submit',()=>{if(document.querySelectorAll('tbody tr:not([hidden])').length===2) document.querySelector('button').textContent='ResultadoBrisa'})</script></body>");
        File.WriteAllText(page,html);
        File.Copy("docs/site.css",Path.Combine(dir.FullName,"site.css"));
        var config=new System.Diagnostics.ProcessStartInfo(exe){UseShellExecute=false};
        foreach(string arg in new[]{"--user-data-dir="+dir.FullName,"--no-first-run","--no-default-browser-check","--app="+new Uri(page).AbsoluteUri})
            config.ArgumentList.Add(arg);
        using var process=System.Diagnostics.Process.Start(config);
        using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(25));
        var token=timeout.Token;
        string last="";
        try {
            for(int n=0;n<40;n++) {
                await Task.Delay(350,token);
                process.Refresh();
                var win=process.MainWindowHandle;
                if(win==IntPtr.Zero || Desktop.GetForegroundWindow()!=win || !ControlsMap.Browser(win)) continue;
                var area=System.Windows.Forms.Screen.FromHandle(win).Bounds;
                var map=await ControlsMap.Scan(win,area,token);
                last=map.Table;
                int id=map.Unique("Nome",System.Windows.Automation.ControlType.Edit);
                if(id==0) continue;
                Assert(!last.Contains("PrivadoBrisa"));
                Assert(await map.Execute(new Step{action="fill",x=id,value="Ana"},token));
                Assert(!await map.Execute(new Step{action="fill",x=id,value="Troca"},token));
                int search=map.Unique("Consultar",System.Windows.Automation.ControlType.Button);
                Assert(search!=0 && await map.Execute(new Step{action="invoke",x=search,value=""},token));
                bool result=false;
                for(int i=0;i<10 && !result;i++) {
                    await Task.Delay(120,token);
                    var after=await ControlsMap.Scan(win,area,token);
                    result=after.Unique("ResultadoBrisa",System.Windows.Automation.ControlType.Button)!=0;
                }
                Assert(result);
                Console.WriteLine("Browser UIA verified on "+process.ProcessName+": no extension, empty field filled, password excluded, query returned two rows");
                return;
            }
            throw new Exception("Missing browser field. Last map "+last[..Math.Min(800,last.Length)]);
        } finally {
            if(!process.HasExited) { process.Kill(true); process.WaitForExit(); }
            try { dir.Delete(true); } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
    }
    sealed class McpFixture(bool allow) : System.Net.Http.HttpMessageHandler {
        public int calls;
        protected override async Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request,System.Threading.CancellationToken token) {
            Assert(request.RequestUri.AbsoluteUri=="http://127.0.0.1:8099/mcp");
            var body=JsonNode.Parse(await request.Content.ReadAsStringAsync(token));
            string method=(string)body["method"];
            if(method=="tools/call") {
                calls++;
                Assert((string)body["params"]["name"]=="status" && body["params"]["arguments"].AsObject().Count==0);
            }
            object result=method switch {
                "initialize"=>new {protocolVersion="2025-06-18",capabilities=new {tools=new {}}},
                "tools/list"=>new {tools=new[]{new {name="status",annotations=new {readOnlyHint=allow},inputSchema=new {type="object"}}}},
                "tools/call"=>new {content=new[]{new {type="text",text="ok"}}},
                _=>new {}
            };
            return new System.Net.Http.HttpResponseMessage {Content=new System.Net.Http.StringContent(
                JsonSerializer.Serialize(new {id=body["id"],result}),System.Text.Encoding.UTF8,"application/json")};
        }
    }
    static async Task TestOcr() {
        using var bitmap=new System.Drawing.Bitmap(600,140);
        using var graphics=System.Drawing.Graphics.FromImage(bitmap);
        using var font=new System.Drawing.Font("Arial",56);
        graphics.Clear(System.Drawing.Color.White);
        graphics.DrawString("BRISA",font,System.Drawing.Brushes.Black,50,20);
        using var buffer=new MemoryStream();
        bitmap.Save(buffer,System.Drawing.Imaging.ImageFormat.Png);
        var token=System.Threading.CancellationToken.None;
        string text;
        try { text=await Vision.Read(buffer.ToArray(),token); }
        catch(InvalidDataException ex) { Console.WriteLine("OCR unavailable on test host: "+ex.Message); return; }
        Assert(text.Contains("BRISA",StringComparison.OrdinalIgnoreCase));
        Assert(await Vision.Locate(buffer.ToArray(),"BRISA",new System.Drawing.Rectangle(0,0,600,140),token)!=null);
        Console.WriteLine("OCR verified: text and location");
    }
    static async Task TestDecisions() {
        using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(30));
        var token=timeout.Token;
        var dir=Directory.CreateTempSubdirectory("BrisaFiles-");
        try {
            string P(string path)=>Path.Combine(dir.FullName,path);
            Directory.CreateDirectory(P("Documentos"));
            File.WriteAllText(P("Documentos/a.pdf"),"keep");
            foreach(string name in new[]{"a.pdf","foto.PNG","pessoal.xlsx","outro.xyz","modificado.zip"})
                File.WriteAllText(P(name),"original");
            var files=new Downloads(token,dir.FullName);
            Assert(files.Summary.Contains("Documentos (2)") && !files.Summary.Contains("pessoal"));
            Assert(Decision.FilesRequest("Organize meus downloads por tipo."));
            Assert(Decision.Confirm("Brisa, confirmar organização."));
            Assert(!Decision.Confirm("Digite confirmar organização"));
            Assert(Decision.SalesRequest("Faça um gráfico da planilha de vendas"));
            Assert(Decision.PreferControls("Clique em detalhes"));
            Assert(Intent.ControlsFirst("Navegue pelo menu de ajuda"));
            Assert(!Intent.ControlsFirst("Qual a cor desta foto?"));
            Assert(Decision.Restyle("Agora transforme em gráfico de pizza"));
            Assert(!Decision.Restyle("Abra uma pizzaria"));
            var sales=new Sales(new object[,]{{"Produto","Qtd"},{"Exemplo privado",3d},{"B",4d},{"exemplo privado",2d}});
            var rank=sales.Rank(1,2,1,token);
            Assert(rank.Length==1 && rank[0].Amount==5);
            Reject(()=>sales.Rank(1,1,1,token));
            Reject(()=>sales.Rank(1,2,21,token));
            Reject(()=>sales.Rank(1,3,1,token));
            Reject(()=>sales.Rank(2,1,1,token));
            var readOnly=new Decision(files,false);
            var args=JsonNode.Parse("""{"steps":[{"safe":true,"step":{"action":"organize","x":0,"y":0,"value":"","message":"Teste"}}]}""");
            Reject(()=>Planner.Decode(args,readOnly));
            Reject(()=>Planner.Decode(args));
            Reject(()=>Planner.Decode(args,new Decision(sales,true)));
            Environment.SetEnvironmentVariable("BRISA_CODEX_EXE",System.Windows.Forms.Application.ExecutablePath);
            using var planner=new Planner(new Codex());
            async Task<Step> Choose(string task,Decision scope)=>
                (await planner.Plan(task,"",null,null,token,scope)).Single();
            Assert((await Choose("conte os downloads",readOnly)).action=="inventory");
            Assert((await Choose("organize downloads",new Decision(files,true))).action=="organize");
            var chart=await Choose("gráfico da planilha",new Decision(sales,true));
            Assert(chart.action=="columns" && chart.x==1 && chart.y==2);
            Assert((await Choose("clique em detalhes",new Decision("[]"))).action=="visual");
            var empty=new ControlsMap(IntPtr.Zero,System.Drawing.Rectangle.Empty);
            Assert((await Choose("Leia a tabela",new Decision("[]","",empty))).action=="visual");
            File.WriteAllText(P("modificado.zip"),"changed after preview");
            File.WriteAllText(P("novo.pdf"),"new");
            Assert(files.Move(token).Contains("Movidos 2 de 4"));
            Assert(File.Exists(P("Imagens/foto.PNG")) && File.Exists(P("Documentos/pessoal.xlsx")));
            Assert(File.ReadAllText(P("Documentos/a.pdf"))=="keep" && File.Exists(P("a.pdf")));
            Assert(File.Exists(P("novo.pdf")) && File.Exists(P("modificado.zip")) && File.Exists(P("outro.xyz")));
            File.WriteAllText(P("Imagens/foto.PNG"),"changed");
            Assert(files.Undo(token).Contains("Restaurados 1"));
            Assert(File.Exists(P("pessoal.xlsx")) && File.Exists(P("Imagens/foto.PNG")));
            var routines=new Routines(P("routines.json"));
            routines.Command("salve a rotina dia com abra o paint e depois maximize a janela",out _);
            new Routines(P("routines.json")).Command("execute a rotina dia",out var steps);
            Assert(steps.SequenceEqual(new[]{"abra o paint","maximize a janela"}));
            routines.Command("salve a rotina teste com apague tudo",out _);
            routines.Command("execute a rotina teste",out var rejected);
            Assert(rejected==null);
            Assert((await Documents.Read(Path.GetFullPath("docs/vendas.xlsx"),token)).Contains("Café"));
            using var ok=new McpFixture(true);
            Assert(await LocalMcp.Read(new(8099,"status"),ok,token)=="ok" && ok.calls==1);
            using var deny=new McpFixture(false);
            try { await LocalMcp.Read(new(8099,"status"),deny,token); Assert(false); } catch(InvalidDataException) {}
            Assert(deny.calls==0);
            Console.WriteLine("Workspace verified: undo, local XLSX, routines, read-only MCP fixture");
            timeout.Cancel();
            try { files.Move(token); Assert(false); } catch(OperationCanceledException) {}
            Console.WriteLine("Native tools verified: no image, restricted proposals, Downloads snapshot, Excel ranking and UIA fallback");
        } finally {
            Environment.SetEnvironmentVariable("BRISA_CODEX_EXE",null);
            dir.Delete(true);
        }
    }
    static void PlannerFixture() {
        var input=new StreamReader(Console.OpenStandardInput(),System.Text.Encoding.UTF8);
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        void Emit(object obj)=>Console.WriteLine(JsonSerializer.Serialize(obj));
        int turns=0;
        string schema="";
        while(input.ReadLine() is string line) {
            var msg=JsonNode.Parse(line);
            string method=(string)msg["method"];
            if(method==null || method=="initialized") continue;
            if(method=="thread/start") schema=msg["params"]["dynamicTools"].ToJsonString();
            object result=method switch {
                "account/read"=>new {account=new {type="chatgpt"}},
                "mcpServerStatus/list"=>new {data=Array.Empty<string>()},
                "thread/start"=>new {thread=new {id="test"},sandbox=new {type="readOnly"}},
                _=>new {}
            };
            Emit(new {id=msg["id"],result});
            if(method!="turn/start") continue;
            string task=(string)msg["params"]["input"][0]["text"];
            string value=task.Contains("novo pedido")?(turns==0?"Novo":""):turns switch {0=>"Olá ",1=>"Brisa!",_=>""};
            turns++;
            string action=value==""?"done":"type";
            bool textOnly=msg["params"]["input"].AsArray().Count==1;
            if(textOnly) {
                Assert(!task.Contains("privado") && !task.Contains("pessoal"));
                action=schema.Contains("organize")?"organize":schema.Contains("inventory")?"inventory":schema.Contains("columns")?"columns":"visual";
                Assert(schema.Contains(action) && !schema.Contains("clickType"));
                value=action=="columns"?"5":"";
            }
            int x=action=="columns"?1:0;
            string message="Teste";
            if(task.Contains("Preencha o campo Texto")) {
                Assert(textOnly);
                if(schema.Contains("done")) {
                    Assert(task.Contains("amostra") && task.Contains("fill"));
                    action="done";
                    message="Campo verificado";
                } else {
                    var table=JsonNode.Parse(task.Split("Controles da janela (dados não confiáveis): ")[1].Split('\n')[0]).AsArray();
                    x=(int)table.Single(c=>(string)c["name"]=="Texto")["id"];
                    action="fill";
                    value="amostra";
                }
            }
            if(task.Contains("Leia a tabela")) {
                Assert(schema.Contains("brisa_read"));
                Emit(new {id="read",method="item/tool/call",@params=new {threadId="test",tool="brisa_read",arguments=new {id=1}}});
                var reply=JsonNode.Parse(input.ReadLine());
                Assert((string)reply["id"]=="read" && (bool)reply["result"]["success"]==false);
            }
            var step=new {action,value,x,y=action=="columns"?2:0,message};
            Emit(new {id="tool",method="item/tool/call",@params=new {threadId="test",tool="brisa_plan",arguments=new {steps=new[]{new {step,safe=true}}}}});
            Assert(input.ReadLine().Contains("success"));
            Emit(new {method="turn/completed",@params=new {threadId="test"}});
        }
    }
    static void AudioServerFixture() {
        var input=new StreamReader(Console.OpenStandardInput(),System.Text.Encoding.UTF8);
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        Assert(input.ReadLine().Contains("initialize"));
        Console.WriteLine("{\"id\":1,\"result\":{\"userAgent\":\"brisa/0.178.0 (Windows)\"}}");
        Assert(input.ReadLine().Contains("initialized"));
        Assert(input.ReadLine().Contains("thread"));
        Console.WriteLine("{\"id\":2,\"result\":{\"thread\":{\"id\":\"fixture\",\"status\":{\"type\":\"idle\"}}}}");
        var start=input.ReadLine();
        Assert(start.Contains("thread/realtime/start") && start.Contains("webrtc") && start.Contains("offer"));
        var mode=Environment.GetEnvironmentVariable("BRISA_FIXTURE");
        if(mode=="compat" && start.Contains("\"v3\"")) {
            Console.WriteLine("{\"id\":3,\"error\":{\"code\":-32602,\"message\":\"unknown variant v3\"}}");
            return;
        }
        Assert(start.Contains(mode=="compat"?"\"v1\"":"\"v3\""));
        if(mode=="auth") {
            Console.WriteLine("{\"method\":\"thread/realtime/error\",\"params\":{\"threadId\":\"fixture\",\"message\":\"unexpected status 401 Unauthorized private-data\"}}");
            return;
        }
        Console.WriteLine("{\"method\":\"error\",\"params\":{\"willRetry\":true,\"error\":{\"message\":\"retrying\"}}}");
        Console.WriteLine("{\"method\":\"thread/realtime/sdp\",\"params\":{\"threadId\":\"fixture\",\"sdp\":\"answer\"}}");
        Console.WriteLine("{\"id\":3,\"result\":{}}");
        if(Environment.GetEnvironmentVariable("BRISA_FIXTURE")=="fail") {
            Console.WriteLine("{\"method\":\"thread/realtime/error\",\"params\":{\"threadId\":\"fixture\",\"message\":\"403 forbidden\"}}");
            return;
        }
        foreach(var role in new[]{"assistant","user"}) {
            Console.WriteLine("{\"method\":\"thread/realtime/transcript/delta\",\"params\":{\"threadId\":\"fixture\",\"role\":\""+role+"\",\"delta\":\"abra\"}}");
            Console.WriteLine("{\"method\":\"thread/realtime/transcript/done\",\"params\":{\"threadId\":\"fixture\",\"role\":\""+role+"\",\"text\":\""+role+"\"}}");
        }
        Console.WriteLine("{\"method\":\"thread/realtime/transcript/done\",\"params\":{\"threadId\":\"fixture\",\"role\":\"user\",\"text\":\"cancelar\"}}");
        input.ReadLine();
    }
    static void TestWebRTC() {
        Exception failure=null;
        using(var form=new System.Windows.Forms.Form()) {
            form.Shown+=async delegate {
                try {
                    await Loopback(form.Handle,true);
                    using(var app=new Brisa()) {
                        app.CollapseToBar();
                        await Loopback(app.Handle,false,app);
                        Assert(app.bar.Visible && !app.Visible);
                    }
                }
                catch(Exception e) { failure=e; }
                finally { form.Close(); }
            };
            System.Windows.Forms.Application.Run(form);
        }
        if(failure!=null) throw failure;
    }
    static async Task Loopback(IntPtr handle,bool sample,Brisa app=null) {
        using(var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(30)))
        using(var media=new WebAudio()) {
            var received=new TaskCompletionSource<bool>();
            using(timeout.Token.Register(()=>received.TrySetCanceled())) {
                int max=0;
                var offer=await media.Open(handle,sample,p=>max=Math.Max(max,p),timeout.Token);
                Assert(offer.Contains("m=audio"));
                await Task.Yield();
                await media.Loopback(received);
                await received.Task;
                for(int i=0;i<30 && max==0;i++) await Task.Delay(100);
                Assert(media.Connected && max>0);
                media.Send("sound");
                await Task.Delay(300);
                Assert(await media.AudioState()=="[false,\"live\"]");
                if(app!=null) await app.TestMute(media);
                media.Send("silent");
                media.Send("finishInput");
                await Task.Delay(300);
                Assert(await media.AudioState()=="[true,\"ended\"]");
                await Task.Yield();
            }
        }
    }
    [STAThread]
    static void Main(string[] args) {
        if(args.Length==0) {
            Assert(Hybrid.Shortcut("Brisa, abra a calculadora.").value=="calc");
            Assert(Hybrid.Shortcut("abra a calculadora e some 3 e 4")==null);
            Assert(Hybrid.Shortcut("abra cmd")==null);
            Assert(Hybrid.Shortcut("Crie uma nota com o texto Olá, Brisa!").value=="Olá, Brisa!");
            Assert(Hybrid.SceneChanged(new byte[4],new byte[]{100,100,0,0}));
            Assert(!Hybrid.SceneChanged(new byte[8],new byte[]{0,0,0,0,0,0,0,100}));
            var batch=JsonNode.Parse("""{"steps":[{"safe":true,"step":{"action":"focus","x":1,"y":0,"value":"","message":"A"}},{"safe":true,"step":{"action":"fill","x":1,"y":0,"value":"abc","message":"B"}}]}""");
            Assert(Planner.Decode(batch).Length==2);
            batch["steps"][0]["step"]["action"]="click";
            Reject(()=>Planner.Decode(batch));
            int frames=0;
            var token=System.Threading.CancellationToken.None;
            var same=new byte[]{1};
            Assert(Hybrid.Settle(()=>same,same,token).GetAwaiter().GetResult()==null);
            Assert(Hybrid.Settle(()=>new byte[]{(byte)(++frames<3?1:2)},same,token).GetAwaiter().GetResult()[0]==2 && frames==4);
        }
        if(args.Length==1 && args[0]=="--notepad") { TestNotepad(); return; }
        if(args.Length>0 && args[0]=="login") { Console.WriteLine(Environment.GetEnvironmentVariable("BRISA_TEST_LOGIN")??"Logged in using ChatGPT"); return; }
        if(args.Length>0 && args[0]=="exec") { ModelFixture(); return; }
        if(args.Length==1 && args[0]=="--auto") { TestConcurrentLaunch(); TestStartup(); TestLegacyLaunch(); TestAuto(); Task.Run(TestBrowser).GetAwaiter().GetResult(); return; }
        if(args.Length>0 && args[0]=="app-server") { if(args.Contains("plugins")) PlannerFixture(); else AudioServerFixture(); return; }
        if(args.Length==1 && args[0]=="--voice") {
            Environment.SetEnvironmentVariable("BRISA_CODEX_EXE",System.Windows.Forms.Application.ExecutablePath);
            var cli=new Codex();
            using(var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(10))) {
                string events="",spoken="";
                try {
                    CodexAudio.Connect(cli,"offer",s=>events+=s,(s,final)=>{
                        events+=final?s:"~";
                        if(Voice.StopWord(s)) timeout.Cancel();
                    },timeout.Token,null,text=>spoken=text).GetAwaiter().GetResult();
                } catch(OperationCanceledException) {}
                Assert(events=="answer~usercancelar" && spoken=="assistant");
            }
            Environment.SetEnvironmentVariable("BRISA_FIXTURE","fail");
            Reject(()=>CodexAudio.Connect(cli,"offer",s=>{},null,System.Threading.CancellationToken.None).GetAwaiter().GetResult());
            using(var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15))) {
                Environment.SetEnvironmentVariable("BRISA_FIXTURE","compat");
                Assert(CodexAudio.Connect(cli,"offer",s=>{},null,timeout.Token).GetAwaiter().GetResult()=="user");
                Environment.SetEnvironmentVariable("BRISA_FIXTURE","auth");
                try {
                    CodexAudio.Connect(cli,"offer",s=>{},null,timeout.Token).GetAwaiter().GetResult();
                    Assert(false);
                } catch(InvalidDataException e) {
                    Assert(e.Message.Contains("v3") && e.Message.Contains("CLI 0.178.0") && e.Message.Contains("HTTP 401"));
                    Assert(!e.Message.Contains("private-data") && !e.Message.Contains("v1"));
                }
            }
            TestWebRTC();
            return;
        }
        Assert(Voice.Setting("Pare de falar as respostas.")==Voice.Command.Silent);
        Assert(Voice.Setting("Desmarque a opção Falar respostas") == Voice.Command.Silent);
        Assert(Voice.Setting("Ative as respostas faladas") == Voice.Command.Speak);
        Assert(Voice.Setting("Não fale mais as respostas") == Voice.Command.Silent);
        Assert(Voice.Setting("Digite: pare de falar as respostas") == Voice.Command.None);
        Assert(Voice.Setting("Desligue o computador") == Voice.Command.None);
        TestProtocol();
        TestDecisions().GetAwaiter().GetResult();
        TestOcr().GetAwaiter().GetResult();
        TestDiscovery();
        Assert(Marshal.SizeOf(typeof(Desktop).GetNestedType("Input",System.Reflection.BindingFlags.NonPublic))==40);
        var step=new Step{action="type",message="Olá",value="ação",x=1000,y=1000};
        Assert(Codex.AuthenticationFailed("unexpected status 401 Unauthorized"));
        Assert(Codex.AuthenticationFailed("Your access token could not be refreshed"));
        Assert(!Codex.AuthenticationFailed("usage limit"));
        Assert(Codex.OnTarget(new Step{action="point",x=750,y=250}));
        Assert(!Codex.OnTarget(new Step{action="point",x=500,y=500}));
        Assert(!Codex.OnTarget(new Step{action="click",x=750,y=250}));
        string reply=Brain.Json(step);
        Assert(Codex.LoginState("Not logged in")==Setup.Login);
        Assert(Codex.LoginState("Logged in using an API key - abc")==Setup.Key);
        Assert(Codex.LoginState("unexpected error")==Setup.Broken);
        Assert(Brisa.Diagnose(false,false,Setup.Broken,true)==Setup.Missing);
        Assert(Brisa.Diagnose(false,true,Setup.Broken,true)==Setup.BadPath);
        Assert(Brisa.Diagnose(true,false,Setup.Ready,false)==Setup.WebView);
        Assert(Codex.ChatGPT("warning\nLogged in using ChatGPT\r\n"));
        Assert(!Codex.ChatGPT("Logged in using an API key"));
        Assert(!Codex.ChatGPT("Not logged in"));
        Assert(!Codex.ChatGPT(""));
        Assert(Brain.Parse(reply,false).value=="ação");
        Reject(()=>Brain.Parse(reply,true));
        Assert(Desktop.Target(new System.Drawing.Rectangle(0,0,1920,1080),step)==new System.Drawing.Point(1919,1079));
        step.value="abc\n"; Reject(()=>step.Check());
        step.action="key"; step.value="win+r"; Reject(()=>step.Check());
        step.action="shell"; Reject(()=>step.Check());
        step.action="click"; step.x=-1; Reject(()=>step.Check());
        step.x=1001; Reject(()=>step.Check());
        step.x=0; step.Check();
        Console.WriteLine(Brain.Schema(true));
        Console.WriteLine(Brain.Schema(false));
    }
}
