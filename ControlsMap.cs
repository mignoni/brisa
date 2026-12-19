using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;

// Keep UIA references on the worker side. Only a bounded list of labels goes to the model.
sealed class ControlsMap(IntPtr window, Rectangle bounds) {
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    internal static bool Browser(IntPtr window) {
        GetWindowThreadProcessId(window,out int pid);
        try {
            using var p=Process.GetProcessById(pid);
            return p.ProcessName.ToLowerInvariant() is "chrome" or "msedge" or "brave" or "firefox" or "opera";
        } catch(ArgumentException) { return false; }
    }
    public static readonly string[] Actions=["focus","fill","toggle","select","invoke","expand","collapse","scrollDown","scrollUp"];
    record Target(AutomationElement Element,int[] Runtime,string Name,ControlType Kind,System.Windows.Rect Box,bool Focused,string[] Capabilities);
    readonly List<Target> targets=new();
    public string Table=>JsonSerializer.Serialize(targets.Select((t,i)=>new {id=i+1,kind=t.Kind.ProgrammaticName,name=t.Name,focused=t.Focused,patterns=t.Capabilities}));
    static readonly ControlType[] kinds=[ControlType.Edit,ControlType.Button,ControlType.CheckBox,ControlType.MenuItem,
        ControlType.ListItem,ControlType.TabItem,ControlType.RadioButton,ControlType.ComboBox,ControlType.Hyperlink,ControlType.TreeItem,
        ControlType.Document,ControlType.Table,ControlType.DataGrid,ControlType.List,ControlType.DataItem,ControlType.Slider,ControlType.ProgressBar];
    static readonly (AutomationProperty Prop,string Name)[] patterns=[
        (AutomationElement.IsRangeValuePatternAvailableProperty,"range"),(AutomationElement.IsGridPatternAvailableProperty,"grid"),(AutomationElement.IsTablePatternAvailableProperty,"table"),
        (AutomationElement.IsTextPatternAvailableProperty,"text"),(AutomationElement.IsScrollPatternAvailableProperty,"scroll"),
        (AutomationElement.IsValuePatternAvailableProperty,"value"),(AutomationElement.IsTogglePatternAvailableProperty,"toggle"),
        (AutomationElement.IsSelectionItemPatternAvailableProperty,"select"),(AutomationElement.IsInvokePatternAvailableProperty,"invoke"),
        (AutomationElement.IsExpandCollapsePatternAvailableProperty,"expand")];
    static CacheRequest Cache() {
        var cache=new CacheRequest();
        foreach(var prop in new[]{AutomationElement.NameProperty,AutomationElement.ControlTypeProperty,AutomationElement.IsPasswordProperty,
            AutomationElement.HasKeyboardFocusProperty,AutomationElement.IsEnabledProperty,AutomationElement.IsOffscreenProperty,
            AutomationElement.BoundingRectangleProperty}) cache.Add(prop);
        foreach(var pair in patterns) cache.Add(pair.Prop);
        return cache;
    }
    static bool Risk(string name)=>Regex.IsMatch(name,@"\b(delete|remove|submit|purchase|send|buy|pay|install|password|execute|excluir|apagar|remover|enviar|confirmar|comprar|pagar|instalar|senha|executar|publicar|transferir)\b",RegexOptions.IgnoreCase);
    public static Task<ControlsMap> Scan(IntPtr window,Rectangle bounds,CancellationToken token) =>
        Hybrid.Query(()=>{
            var result=new ControlsMap(window,bounds);
            var walker=TreeWalker.ControlViewWalker;
            var cache=Cache();
            var pending=new Queue<AutomationElement>();
            pending.Enqueue(AutomationElement.FromHandle(window));
            long deadline=Environment.TickCount64+340;
            int budget=240;
            while(pending.Count>0 && budget>0 && result.targets.Count<64) {
                var parent=pending.Dequeue();
                for(var node=walker.GetFirstChild(parent,cache);node!=null && --budget>0 && result.targets.Count<64;node=walker.GetNextSibling(node,cache)) {
                    token.ThrowIfCancellationRequested();
                    if(Environment.TickCount64>=deadline) return result;
                    var c=node.Cached;
                    if(c.IsPassword || !c.IsEnabled || c.IsOffscreen) continue;
                    if(c.ControlType!=ControlType.Edit) pending.Enqueue(node);
                    if(!kinds.Contains(c.ControlType)) continue;
                    var r=c.BoundingRectangle;
                    if(r.IsEmpty || !bounds.Contains((int)(r.X+r.Width/2),(int)(r.Y+r.Height/2))) continue;
                    string name=c.Name;
                    if(name.Length>80 || Risk(name) || name.Length==0 && c.ControlType!=ControlType.Edit && c.ControlType!=ControlType.Document && c.ControlType!=ControlType.Table && c.ControlType!=ControlType.DataGrid) continue;
                    var caps=patterns.Where(p=>node.GetCachedPropertyValue(p.Prop) is true).Select(p=>p.Name).ToArray();
                    result.targets.Add(new(node,node.GetRuntimeId(),name,c.ControlType,r,c.HasKeyboardFocus,caps));
                }
            }
            return result;
        },new ControlsMap(window,bounds),token,450);

    public bool Has(int id)=>id>0 && id<=targets.Count;
    internal string Label(int id)=>Has(id)?targets[id-1].Name:"";
    internal string Tabs() {
        var names=targets.Where(t=>t.Kind==ControlType.TabItem).Select(t=>t.Name).Take(12).ToArray();
        return names.Length==0?"O navegador não expôs as abas.":string.Join(" • ",names);
    }
    internal int Unique(string label,ControlType kind) {
        var ids=targets.Select((t,i)=>(t,id:i+1)).Where(p=>p.t.Kind==kind &&
            p.t.Name.Equals(label,StringComparison.OrdinalIgnoreCase)).ToArray();
        return ids.Length==1?ids[0].id:0;
    }
    // Only available for explicit reading requests. Never export a field value or the entire document.
    internal Task<string> Read(int id,CancellationToken token)=>Hybrid.Query(()=>{
        if(!Has(id)) return null;
        var target=targets[id-1];
        var node=target.Element;
        Desktop.Check(window,bounds,token);
        Automatic.Guard(window);
        var c=node.Current;
        var root=AutomationElement.FromHandle(window);
        var parent=node;
        for(int depth=0;depth<32 && parent!=null && !Automation.Compare(parent,root);depth++)
            parent=TreeWalker.ControlViewWalker.GetParent(parent);
        if(parent==null || !Automation.Compare(parent,root)) return null;
        if(c.IsPassword || c.IsOffscreen || !c.IsEnabled || c.ControlType==ControlType.Edit ||
           c.BoundingRectangle!=target.Box || c.Name!=target.Name || !node.GetRuntimeId().SequenceEqual(target.Runtime)) return null;
        string text="";
        if(node.TryGetCurrentPattern(RangeValuePattern.Pattern,out var rangeObject)) {
            var range=((RangeValuePattern)rangeObject).Current;
            text=JsonSerializer.Serialize(new {range.Minimum,range.Maximum,range.Value});
        } else if(node.TryGetCurrentPattern(GridPattern.Pattern,out var gridObject)) {
            var grid=(GridPattern)gridObject;
            int rows=grid.Current.RowCount,cols=grid.Current.ColumnCount;
            var cells=new List<object>();
            for(int row=0;row<Math.Min(rows,12);row++) for(int col=0;col<Math.Min(cols,8);col++) {
                token.ThrowIfCancellationRequested();
                var cell=grid.GetItem(row,col).Current;
                if(!cell.IsPassword && !cell.IsOffscreen && cell.ControlType!=ControlType.Edit && !Risk(cell.Name))
                    cells.Add(new {row,col,text=cell.Name[..Math.Min(cell.Name.Length,80)]});
            }
            if(cells.Count>0) text=JsonSerializer.Serialize(new {rows,cols,cells});
        } else if(node.TryGetCurrentPattern(TextPattern.Pattern,out var textObject)) {
            foreach(var range in ((TextPattern)textObject).GetVisibleRanges().Take(8)) {
                token.ThrowIfCancellationRequested();
                var part=range.GetText(1600-text.Length);
                if(!Risk(part)) text+=part;
                if(text.Length>=1600) break;
            }
        } else if(node.TryGetCurrentPattern(SelectionPattern.Pattern,out var list)) {
            text=string.Join(", ",((SelectionPattern)list).Current.GetSelection().Take(10)
                .Where(e=>!e.Current.IsPassword && !e.Current.IsOffscreen && !Risk(e.Current.Name)).Select(e=>e.Current.Name));
        }
        Desktop.Check(window,bounds,token);
        return string.IsNullOrWhiteSpace(text)?null:text[..Math.Min(5000,text.Length)];
    },null,token,1200);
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
                    case "collapse" when node.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out var cp):
                        var collapse=(ExpandCollapsePattern)cp;
                        Check(); collapse.Collapse(); return Verify(()=>collapse.Current.ExpandCollapseState==ExpandCollapseState.Collapsed,token);
                    case "scrollUp" or "scrollDown" when node.TryGetCurrentPattern(ScrollPattern.Pattern,out var sp):
                        var scroll=(ScrollPattern)sp;
                        if(!scroll.Current.VerticallyScrollable) return false;
                        var start=scroll.Current.VerticalScrollPercent;
                        Check(); scroll.Scroll(ScrollAmount.NoAmount,step.action=="scrollUp"?ScrollAmount.LargeDecrement:ScrollAmount.LargeIncrement);
                        return Verify(()=>scroll.Current.VerticalScrollPercent!=start,token);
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
