using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;

// Keep UIA references on the worker side. Only a bounded list of labels goes to the model.
sealed class ControlsMap(IntPtr window, Rectangle bounds) {
    public static readonly string[] Actions=["focus","fill","toggle","select","invoke","expand"];
    record Target(AutomationElement Element,int[] Runtime,string Name,ControlType Kind,System.Windows.Rect Box);
    readonly List<Target> targets=new();
    public string Table=>JsonSerializer.Serialize(targets.Select((t,i)=>new {id=i+1,kind=t.Kind.ProgrammaticName,name=t.Name}));
    static readonly ControlType[] kinds=[ControlType.Edit,ControlType.Button,ControlType.CheckBox,ControlType.MenuItem,
        ControlType.ListItem,ControlType.TabItem,ControlType.RadioButton,ControlType.ComboBox,ControlType.Hyperlink,ControlType.TreeItem];
    static bool Risk(string name)=>Regex.IsMatch(name,@"\b(delete|remove|submit|purchase|send|buy|pay|install|password|execute|excluir|apagar|remover|enviar|confirmar|comprar|pagar|instalar|senha|executar|publicar|transferir)\b",RegexOptions.IgnoreCase);
    public static Task<ControlsMap> Scan(IntPtr window,Rectangle bounds,CancellationToken token) =>
        Hybrid.Query(()=>{
            var result=new ControlsMap(window,bounds);
            var walker=TreeWalker.ControlViewWalker;
            var pending=new Queue<AutomationElement>();
            pending.Enqueue(AutomationElement.FromHandle(window));
            long deadline=Environment.TickCount64+340;
            int budget=240;
            while(pending.Count>0 && budget>0 && result.targets.Count<64) {
                var parent=pending.Dequeue();
                for(var node=walker.GetFirstChild(parent);node!=null && --budget>0 && result.targets.Count<64;node=walker.GetNextSibling(node)) {
                    token.ThrowIfCancellationRequested();
                    if(Environment.TickCount64>=deadline) return result;
                    var c=node.Current;
                    if(c.IsPassword || !c.IsEnabled || c.IsOffscreen) continue;
                    if(c.ControlType!=ControlType.Edit) pending.Enqueue(node);
                    if(!kinds.Contains(c.ControlType)) continue;
                    var r=c.BoundingRectangle;
                    if(r.IsEmpty || !bounds.Contains((int)(r.X+r.Width/2),(int)(r.Y+r.Height/2))) continue;
                    string name=c.Name;
                    if(name.Length>80 || Risk(name) || name.Length==0 && c.ControlType!=ControlType.Edit) continue;
                    result.targets.Add(new(node,node.GetRuntimeId(),name,c.ControlType,r));
                }
            }
            return result;
        },new ControlsMap(window,bounds),token,450);

    public bool Has(int id)=>id>0 && id<=targets.Count;
    public Task<bool> Execute(Step step,CancellationToken token) {
        if(!Has(step.x)) return Task.FromResult(false);
        var target=targets[step.x-1];
        return Task.Run(()=>{
            var node=target.Element;
            try {
                var c=node.Current;
                if(c.IsOffscreen || !c.IsEnabled || c.IsPassword || c.ControlType!=target.Kind ||
                    !node.GetRuntimeId().SequenceEqual(target.Runtime) || c.Name!=target.Name || c.BoundingRectangle!=target.Box) return false;
                var root=AutomationElement.FromHandle(window);
                var parent=node;
                for(int depth=0;depth<32 && parent!=null && !Automation.Compare(parent,root);depth++)
                    parent=TreeWalker.ControlViewWalker.GetParent(parent);
                if(parent==null || !Automation.Compare(parent,root)) return false;
                void Check() {
                    Automatic.Guard(window);
                    Desktop.Check(window,bounds,token);
                    if(node.Current.IsPassword || !node.Current.IsEnabled || node.Current.IsOffscreen)
                        throw new InvalidDataException("O controle mudou. Ação interrompida.");
                }
                switch(step.action) {
                    case "focus" when c.IsKeyboardFocusable:
                        Check(); node.SetFocus(); return Verify(()=>node.Current.HasKeyboardFocus,token);
                    case "fill" when c.ControlType==ControlType.Edit && node.TryGetCurrentPattern(ValuePattern.Pattern,out var v):
                        var value=(ValuePattern)v;
                        if(value.Current.IsReadOnly || value.Current.Value!="") return false;
                        Check(); value.SetValue(step.value);
                        return Verify(()=>value.Current.Value==step.value,token);
                    case "invoke" when c.Name.Length>0 && node.TryGetCurrentPattern(InvokePattern.Pattern,out var i):
                        Check(); ((InvokePattern)i).Invoke(); return true; // visual checkpoint required next
                    case "toggle" when node.TryGetCurrentPattern(TogglePattern.Pattern,out var t):
                        var toggle=(TogglePattern)t;
                        var before=toggle.Current.ToggleState;
                        Check(); toggle.Toggle(); return Verify(()=>toggle.Current.ToggleState!=before,token);
                    case "select" when node.TryGetCurrentPattern(SelectionItemPattern.Pattern,out var s):
                        var select=(SelectionItemPattern)s;
                        Check(); select.Select(); return Verify(()=>select.Current.IsSelected,token);
                    case "expand" when node.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out var e):
                        var expand=(ExpandCollapsePattern)e;
                        Check(); expand.Expand(); return Verify(()=>expand.Current.ExpandCollapseState==ExpandCollapseState.Expanded,token);
                    default: return false;
                }
            } catch(ElementNotAvailableException) { return false; }
        },token).WaitAsync(TimeSpan.FromSeconds(3),token);
    }
    static bool Verify(Func<bool> observed,CancellationToken token) {
        for(int n=0;n<6;n++) {
            token.ThrowIfCancellationRequested();
            if(observed()) return true;
            token.WaitHandle.WaitOne(40);
        }
        throw new InvalidDataException("Não consegui confirmar o resultado. Confira o controle antes de repetir.");
    }
}
