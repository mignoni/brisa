using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;

static class Hybrid {
    // Only complete, independent utterances can bypass visual planning.
    internal static Step Shortcut(string request) {
        string text=request.Trim().TrimEnd('.','!').ToLowerInvariant();
        text=Regex.Replace(text,@"^(brisa,? )?(por favor,? )?|,? por favor$","");
        string key=text switch {
            "selecione tudo" or "selecionar tudo"=>"ctrl+a",
            "desfaça" or "desfazer"=>"ctrl+z",
            "abra a busca" or "localizar nesta página"=>"ctrl+f",
            "próximo campo"=>"tab", "pressione escape"=>"escape",
            "vá para o início"=>"home","vá para o fim"=>"end", _=>null
        };
        if(key!=null) return new Step {action="key",value=key,message="Atalho enviado."};
        if(text is "role para cima" or "role para baixo" or "desça a página" or "suba a página")
            return new Step {action="scroll",x=500,y=500,value=text.Contains("cima") || text.StartsWith("suba")?"up":"down",message="Rolagem enviada."};
        var open=Regex.Match(text,@"^(abra|abre|abrir|inicie) (?:a |o |as )?(.+)$");
        if(open.Success) {
            string app;
            switch(open.Groups[2].Value) {
                case "calculadora": app="calc"; break;
                case "bloco de notas": app="notepad"; break;
                case "paint": app="paint"; break;
                case "explorador de arquivos": app="explorer"; break;
                case "configurações": app="settings"; break;
                default: return null;
            }
            return new Step {action="open",value=app,message="Abrindo "+open.Groups[2].Value+"."};
        }
        var note=Regex.Match(request.Trim(),@"^(?:brisa,? )?(?:crie|faça) (?:uma )?nota (?:com o texto|dizendo) (.+)$",RegexOptions.IgnoreCase);
        if(note.Success && note.Groups[1].Value.Length<=2000)
            return new Step {action="note",value=note.Groups[1].Value,message="Texto inserido na nova nota."};
        return null;
    }

    // A stalled accessibility provider cannot block the UI or queue unlimited workers.
    static readonly SemaphoreSlim provider=new SemaphoreSlim(1);
    internal static async Task<T> Query<T>(Func<T> read,T fallback,CancellationToken token,int timeout=1800) {
        token.ThrowIfCancellationRequested();
        if(!provider.Wait(0)) return fallback;
        var work=Task.Run(()=>{
            try { return read(); }
            catch(Exception error) {
#if TESTS
                Console.WriteLine(error);
#else
                System.Diagnostics.Debug.WriteLine(error.GetType().Name);
#endif
                return fallback;
            }
            finally { provider.Release(); }
        });
        await Task.WhenAny(work,Task.Delay(timeout,token));
        token.ThrowIfCancellationRequested();
        return work.IsCompleted?await work:fallback;
    }

    internal static Task<Step> Locate(string request,IntPtr window,Rectangle bounds,CancellationToken token) {
        var m=Regex.Match(request.Trim(),@"^(?:brisa,? )?(?:mostre|onde fica|onde está) (?:o )?(botão|campo|menu) (.{1,80}?)\s*[?!.]?$",RegexOptions.IgnoreCase);
        if(!m.Success) return Task.FromResult<Step>(null);
        string kind=m.Groups[1].Value.ToLowerInvariant(),name=m.Groups[2].Value;
        return Query<Step>(()=>{
            var type=kind=="botão"?ControlType.Button:kind=="campo"?ControlType.Edit:ControlType.MenuItem;
            var filter=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,type),
                new PropertyCondition(AutomationElement.NameProperty,name,PropertyConditionFlags.IgnoreCase),
                new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
            var found=AutomationElement.FromHandle(window).FindAll(TreeScope.Descendants,filter);
            if(found.Count!=1) return null;
            var element=found[0].Current;
            var r=element.BoundingRectangle;
            if(r.IsEmpty || r.Width<=0 || r.Height<=0 || element.IsPassword) return null;
            int x=(int)(r.X+r.Width/2),y=(int)(r.Y+r.Height/2);
            if(!bounds.Contains(x,y)) return null;
            return new Step {action="point",value="",message="Aqui está o "+kind+" "+name+".",
                x=(int)Math.Round((x-bounds.Left)*1000.0/(bounds.Width-1)),
                y=(int)Math.Round((y-bounds.Top)*1000.0/(bounds.Height-1))};
        },null,token);
    }

    internal static async Task CheckInput(CancellationToken token) {
        bool allowed=await Query(()=>{
            var focus=AutomationElement.FocusedElement;
            return focus!=null && focus.Current.IsEnabled && !focus.Current.IsPassword;
        },false,token);
        if(!allowed) throw new InvalidDataException("Não consegui confirmar um destino seguro para digitar. Verifique o campo.");
    }

    // Sample in memory until two adjacent frames agree. Only the selected JPEG leaves this loop.
    internal static async Task<byte[]> Settle(Func<byte[]> capture,byte[] previous,CancellationToken token) {
        byte[] last=null;
        for(int n=0;n<14;n++) {
            token.ThrowIfCancellationRequested();
            byte[] frame=await Task.Run(capture,token);
            token.ThrowIfCancellationRequested();
            bool changed=previous==null || !previous.SequenceEqual(frame);
            if(changed && (n>=4 || (last!=null && last.SequenceEqual(frame)))) return frame;
            last=frame;
            if(n<13) await Task.Delay(80,token);
        }
        return null;
    }

    internal static bool SceneChanged(byte[] a,byte[] b) {
        if(a==null || b==null) return false;
        int count=0;
        for(int i=0;i<a.Length;i++)
            if(Math.Abs(a[i]-b[i])>36 && ++count>a.Length/5) return true;
        return false;
    }

    // Continue sampling during inference. Never act on a stale layout, even if focus returns.
    internal static async Task<Step[]> Observe(IntPtr window,Rectangle bounds,
        Func<CancellationToken,Task<Step[]>> ask,CancellationToken token) {
        using(var linked=CancellationTokenSource.CreateLinkedTokenSource(token)) {
            var baseline=await Task.Run(()=>Desktop.Preview(bounds),token);
            Desktop.Check(window,bounds,token);
            var pending=ask(linked.Token);
            Exception interruption;
            try {
                while(!pending.IsCompleted) {
                    await Task.WhenAny(pending,Task.Delay(250,token));
                    Desktop.Check(window,bounds,token);
                    if(pending.IsCompleted) break;
                    var current=await Task.Run(()=>Desktop.Preview(bounds),token);
                    if(SceneChanged(baseline,current))
                        throw new InvalidDataException("A tela mudou durante a análise. Repita o pedido na nova tela.");
                }
                return await pending;
            } catch(Exception ex) {
                if(pending.IsCompleted) throw;
                interruption=ex;
            }
            linked.Cancel();
            try { await pending; } catch(Exception) { /* Preserve the original interruption. */ }
            throw interruption;
        }
    }

    // Compare the intended click area again after remote inference.
    internal static bool SameTarget(byte[] before,byte[] after,Step step) {
        using(var a=new MemoryStream(before))
        using(var b=new MemoryStream(after))
        using(var first=new Bitmap(a))
        using(var next=new Bitmap(b)) {
            if(first.Size!=next.Size) return false;
            var p=Desktop.Target(new Rectangle(Point.Empty,first.Size),step);
            int changes=0;
            for(int y=Math.Max(0,p.Y-20);y<Math.Min(first.Height,p.Y+21);y++)
                for(int x=Math.Max(0,p.X-20);x<Math.Min(first.Width,p.X+21);x++) {
                    var c=first.GetPixel(x,y);
                    var d=next.GetPixel(x,y);
                    if(Math.Abs(c.R-d.R)+Math.Abs(c.G-d.G)+Math.Abs(c.B-d.B)>72 && ++changes>=20) return false;
                }
            return true;
        }
    }
}
