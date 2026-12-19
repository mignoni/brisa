using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

using System.Threading;
using System.Threading.Tasks;

// A snapshot of the foreground Excel sheet. Only column headings leave this class for planning.
sealed class Sales {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window,out int id);
    [DllImport("oleacc.dll")]
    static extern int AccessibleObjectFromWindow(IntPtr hwnd,uint id,in Guid iid,[MarshalAs(UnmanagedType.IDispatch)] out object result);
    readonly object[,] data;
    readonly IntPtr window;
    readonly string sheetId;
    internal readonly string[] Headers;
    internal Sales(object[,] values,IntPtr handle=default,string sheet="") {
        data=values; window=handle; sheetId=sheet;
        Headers=Enumerable.Range(1,data.GetLength(1)).Select(i=>Cell(1,i) is string h && h.Length<=60?h.Trim():"").ToArray();
    }
    object Cell(int row,int col)=>data[row-1+data.GetLowerBound(0),col-1+data.GetLowerBound(1)];
    internal record Total(string Label,double Amount);
    internal Total[] Rank(int label,int amount,int limit,CancellationToken token) {
        if(label==amount || new[]{label,amount}.Any(i=>i<1 || i>Headers.Length || Headers[i-1]=="") || limit<1 || limit>20)
            throw new InvalidDataException("Indique duas colunas diferentes com cabeçalhos e até 20 resultados.");
        var sums=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
        for(int i=2;i<=data.GetLength(0);i++) {
            token.ThrowIfCancellationRequested();
            var key=Cell(i,label); var value=Cell(i,amount);
            if(key==null && value==null) continue;
            if(key is not string name || string.IsNullOrWhiteSpace(name) || name.Length>120 || name.Any(char.IsControl) ||
                value is not double number || !double.IsFinite(number))
                throw new InvalidDataException("Use uma tabela com nomes em texto e valores numéricos, sem linhas de totais ou campos incompletos.");
            name=name.Trim();
            sums[name]=sums.GetValueOrDefault(name)+number;
            if(!double.IsFinite(sums[name])) throw new InvalidDataException("Valor fora do limite.");
        }
        if(sums.Count==0) throw new InvalidDataException("Não encontrei dados para somar.");
        return sums.OrderByDescending(p=>p.Value).ThenBy(p=>p.Key).Take(limit).Select(p=>new Total(p.Key,p.Value)).ToArray();
    }
    sealed class Office : IDisposable {
        readonly Stack<object> refs=new();
        public dynamic Hold(object value) {
            if(value==null) throw new InvalidDataException("Ative uma planilha comum no Excel.");
            if(Marshal.IsComObject(value)) refs.Push(value);
            return value;
        }
        public void Dispose() { while(refs.TryPop(out var value)) Marshal.ReleaseComObject(value); }
    }
    static void Check(IntPtr win,CancellationToken token) {
        token.ThrowIfCancellationRequested();
        if(win==IntPtr.Zero || win!=Desktop.GetForegroundWindow())
            throw new InvalidDataException("Mantenha a mesma planilha em primeiro plano.");
    }
    static dynamic Connect(Office office,IntPtr win,CancellationToken token) {
        Check(win,token);
        GetWindowThreadProcessId(win,out int pid);
        using var process=System.Diagnostics.Process.GetProcessById(pid);
        if(!process.ProcessName.Equals("EXCEL",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Abra a planilha de vendas no Excel para Windows e repita o pedido.");
        var desk=FindWindowEx(win,IntPtr.Zero,"XLDESK",null);
        var child=desk==IntPtr.Zero?IntPtr.Zero:FindWindowEx(desk,IntPtr.Zero,"EXCEL7",null);
        var iid=new Guid("00020400-0000-0000-C000-000000000046");
        if(child==IntPtr.Zero || AccessibleObjectFromWindow(child,0xFFFFFFF0,in iid,out var obj)!=0)
            throw new InvalidDataException("Não consegui acessar a janela ativa do Excel.");
        return office.Hold(obj);
    }
    static Sales Read(Office office,IntPtr win,CancellationToken token) {
        dynamic native=Connect(office,win,token);
        dynamic sheet=office.Hold(native.ActiveSheet);
        dynamic book=office.Hold(sheet.Parent);
        dynamic range=office.Hold(sheet.UsedRange);
        dynamic rows=office.Hold(range.Rows),cols=office.Hold(range.Columns);
        if((int)rows.Count is <2 or >10001 || (int)cols.Count is <2 or >32)
            throw new InvalidDataException("Use uma tabela com cabeçalhos, até 10 mil linhas de dados e 2 a 32 colunas.");
        return new Sales((object[,])range.Value2,win,(string)book.FullName+"|"+(string)sheet.Name);
    }
    static Task<T> Work<T>(Func<Office,T> run,CancellationToken token)=>Task.Run(()=>{
        try { using var office=new Office(); return run(office); }
        catch(Exception e) when(e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException) {
            throw new InvalidDataException("O Excel não concluiu a operação. Confira a planilha e feche caixas de diálogo.");
        }
    },token);
    internal static Task<Sales> Capture(IntPtr win,CancellationToken token)=>Work(o=>Read(o,win,token),token);
    internal Task<string> Report(Step step,string id,CancellationToken token)=>Work(office=>{
        if(!int.TryParse(step.value,out int count)) throw new InvalidDataException("Quantidade inválida.");
        var top=Rank(step.x,step.y,count,token);
        string summary=string.Join(", ",top.Select(t=>$"{t.Label} ({t.Amount:G})"));
        if(step.action=="rank") return summary;
        if(step.action is not ("pie" or "columns")) throw new InvalidDataException("Gráfico inválido.");
        if(step.action=="pie" && (top.Any(t=>t.Amount<0) || top.All(t=>t.Amount==0)))
            throw new InvalidDataException("O gráfico de pizza exige valores positivos.");
        var now=Read(office,window,token);
        if(now.sheetId!=sheetId || !Headers.SequenceEqual(now.Headers) || !top.SequenceEqual(now.Rank(step.x,step.y,count,token)))
            throw new InvalidDataException("Os dados da planilha mudaram. Repita o pedido.");
        dynamic native=Connect(office,window,token);
        dynamic excel=office.Hold(native.Application);
        dynamic books=office.Hold(excel.Workbooks);
        Check(window,token);
        dynamic book=office.Hold(books.Add(-4167)); // xlWBATWorksheet, never save over the source
        dynamic sheet=office.Hold(book.ActiveSheet);
        int end=top.Length+1;
        dynamic names=office.Hold(sheet.Range["A1","A"+end]);
        names.NumberFormat="@";
        var values=new object[end,2];
        values[0,0]="Grupo"; values[0,1]="Total";
        for(int i=0;i<top.Length;i++) {
            values[i+1,0]="'"+top[i].Label;
            values[i+1,1]=top[i].Amount;
        }
        token.ThrowIfCancellationRequested();
        dynamic source=office.Hold(sheet.Range["A1","B"+end]);
        source.Value2=values;
        if(source.HasFormula is not false) throw new InvalidDataException("Não foi possível verificar os valores no Excel.");
        dynamic charts=office.Hold(sheet.ChartObjects());
        dynamic shape=office.Hold(charts.Add(180,10,520,320));
        shape.Name=id;
        dynamic chart=office.Hold(shape.Chart);
        int type=step.action=="pie"?5:51;
        chart.ChartType=type;
        chart.SetSourceData(source,2);
        if((int)chart.ChartType!=type || (int)charts.Count!=1)
            throw new InvalidDataException("Confira o gráfico na nova pasta de trabalho.");
        return "Gráfico criado em uma nova pasta de trabalho, sem salvar. Primeiro lugar: "+top[0].Label+" ("+top[0].Amount+").";
    },token);
    internal static Task<string> Restyle(IntPtr win,string id,string action,CancellationToken token)=>Work(office=>{
        dynamic native=Connect(office,win,token);
        dynamic sheet=office.Hold(native.ActiveSheet);
        dynamic charts=office.Hold(sheet.ChartObjects());
        if(string.IsNullOrEmpty(id) || (int)charts.Count!=1)
            throw new InvalidDataException("Ative a planilha com o último gráfico do Brisa.");
        dynamic shape=office.Hold(charts.Item(1));
        if((string)shape.Name!=id) throw new InvalidDataException("Esse gráfico não é o último criado pelo Brisa.");
        int type=action=="to_pie"?5:51;
        dynamic chart=office.Hold(shape.Chart);
        if(type==5) {
            dynamic series=office.Hold(chart.SeriesCollection(1));
            var points=((Array)series.Values).Cast<object>().Select(Convert.ToDouble).ToArray();
            if(points.Any(p=>p<0) || !points.Any(p=>p>0)) throw new InvalidDataException("A pizza exige valores positivos.");
        }
        Check(win,token);
        chart.ChartType=type;
        if((int)chart.ChartType!=type) throw new InvalidDataException("Não consegui verificar o tipo do gráfico.");
        return type==5?"Mudei o gráfico para pizza.":"Mudei o gráfico para colunas.";
    },token);
}
