using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

// Only a closed vocabulary is persisted. Revalidate even when the file came from this machine.
sealed class Routines {
    static readonly string[] allowed=["abra a calculadora","abra o bloco de notas","abra o paint",
        "abra o explorador de arquivos","maximize a janela","restaure a janela",
        "janela à esquerda","janela à direita","abra uma nova aba","vá para o início","vá para o fim"];
    readonly string path;
    readonly Dictionary<string,string[]> saved=new();
    internal Routines(string file=null) {
        path=file??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Brisa","rotinas.json");
        try {
            if(!File.Exists(path) || new FileInfo(path).Length>32768) return;
            var data=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(path));
            if(data!=null) foreach(var pair in data.Take(20))
                if(Valid(pair.Key,pair.Value)) saved[pair.Key]=pair.Value;
        } catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException) {}
    }
    static bool Valid(string name,string[] steps)=>Regex.IsMatch(name,@"^[\p{L}0-9 ]{1,30}$") &&
        steps is {Length:>=1 and <=6} && steps.All(s=>allowed.Contains(s));
    internal string Command(string words,out string[] steps) {
        steps=null;
        if(words=="liste as rotinas") return saved.Count==0?"Nenhuma rotina salva.":string.Join(", ",saved.Keys);
        var m=Regex.Match(words,@"^(salve|grave|execute|esqueça|mostre) a rotina (.+?)(?:,? com (.+))?$");
        if(!m.Success) return null;
        var name=m.Groups[2].Value.Trim();
        if(m.Groups[1].Value is "salve" or "grave") {
            var sequence=Regex.Split(m.Groups[3].Value,@",?\s+(?:e depois|depois|e)\s+");
            if(!Valid(name,sequence) || (saved.Count>=20 && !saved.ContainsKey(name)))
                return "Use até 6 atalhos permitidos e um nome curto. Veja os exemplos no guia.";
            saved[name]=sequence;
        } else {
            if(!saved.TryGetValue(name,out var items)) return "Rotina não encontrada.";
            if(m.Groups[1].Value=="mostre") return string.Join(", depois ",items);
            if(m.Groups[1].Value=="execute") { steps=items; return "Rotina concluída."; }
            saved.Remove(name);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp=path+"."+Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,JsonSerializer.Serialize(saved));
        File.Move(temp,path,true);
        return "Rotinas atualizadas.";
    }
}
