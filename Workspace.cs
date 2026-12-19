using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

static class Workspace {
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    internal static string Words(string input)=>Regex.Replace(input.Trim().TrimEnd('.','!','?'),@"^(?:brisa,? )?(?:por favor,? )?","",RegexOptions.IgnoreCase);
    internal static async Task<string> Window(string input,IntPtr window,bool single,CancellationToken token) {
        string words=Words(input).ToLowerInvariant();
        if(words is "restaure a janela" or "janela à esquerda" or "janela à direita") {
            var area=Screen.FromHandle(window).WorkingArea;
            ShowWindowAsync(window,9);
            if(words=="restaure a janela") return "Solicitei a restauração da janela.";
            await Task.Delay(70,token);
            Desktop.Check(window,Screen.FromHandle(window).Bounds,token);
            int w=area.Width/2;
            if(!SetWindowPos(window,IntPtr.Zero,area.Left+(words.EndsWith("direita")?w:0),area.Top,w,area.Height,0x4014))
                throw new InvalidDataException("Não consegui mover a janela.");
            return "Posicionamento solicitado.";
        }
        var match=Regex.Match(words,@"^ative a janela (.{2,80})$");
        if(match.Success || words=="liste as janelas") {
            if(single) return "Ative o modo Monitor para consultar outras janelas.";
            var list=new List<(string Name,IntPtr Handle)>();
            foreach(var p in Process.GetProcesses()) using(p) {
                token.ThrowIfCancellationRequested();
                try {
                    if(p.Id==Environment.ProcessId || p.MainWindowHandle==IntPtr.Zero || p.MainWindowTitle=="") continue;
                    if(!match.Success || p.MainWindowTitle.Contains(match.Groups[1].Value,StringComparison.OrdinalIgnoreCase))
                        list.Add((p.MainWindowTitle,p.MainWindowHandle));
                } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
            }
            if(!match.Success) return list.Count==0?"Nenhuma janela encontrada.":string.Join(" • ",list.Take(10).Select(i=>i.Name));
            if(list.Count!=1) return $"Encontrei {list.Count} janelas. Repita com um título único.";
            var target=list[0].Handle;
            Automatic.Guard(target);
            if(IsIconic(target)) ShowWindowAsync(target,9);
            SetForegroundWindow(target);
            await Task.Delay(120,token);
            return Desktop.GetForegroundWindow()==target?"Janela ativada.":"O Windows não permitiu trocar o foco.";
        }
        if(ControlsMap.Browser(window)) {
            var tab=Regex.Match(words,@"^(?:ative|selecione) a aba (.{1,80})$");
            if(tab.Success || words=="liste as abas") {
                var map=await ControlsMap.Scan(window,Screen.FromHandle(window).Bounds,token);
                if(!tab.Success) return map.Tabs();
                int id=map.Unique(tab.Groups[1].Value,System.Windows.Automation.ControlType.TabItem);
                if(id==0) return "Diga o nome exato de uma aba visível ou peça para listar as abas.";
                return await map.Execute(new Step{action="select",x=id,value=""},token)?"Aba selecionada.":"A aba mudou. Repita o pedido.";
            }
        }
        return null;
    }
    internal static string Search(string query) {
        if(query.Length>100 || query.Any(char.IsControl)) return "Use um termo com até 100 caracteres.";
        using var p=Process.Start(new ProcessStartInfo("search-ms:query="+Uri.EscapeDataString(query)){UseShellExecute=true});
        return "Pesquisa aberta no Windows.";
    }
}
