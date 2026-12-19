using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

sealed class Downloads {
    [DllImport("shell32.dll",ExactSpelling=true)]
    static extern int SHGetKnownFolderPath(in Guid folder,uint flags,IntPtr user,out IntPtr path);
    static string Location() {
        var id=new Guid("374DE290-123F-4565-9164-39C4925E467B");
        Marshal.ThrowExceptionForHR(SHGetKnownFolderPath(in id,0,IntPtr.Zero,out var path));
        try { return Marshal.PtrToStringUni(path); }
        finally { Marshal.FreeCoTaskMem(path); }
    }
    record Item(string Name,string Group,long Size,DateTime Modified);
    readonly List<Item> items=new();
    readonly List<Item> movedItems=new();
    readonly string root;
    internal bool HasUndo=>movedItems.Count!=0;
    internal string Undo(CancellationToken token) {
        int count=0;
        foreach(var item in movedItems.ToArray()) {
            token.ThrowIfCancellationRequested();
            try {
                CheckFolder(root);
                string folder=Path.Combine(root,item.Group);
                CheckFolder(folder);
                var source=new FileInfo(Path.Combine(folder,item.Name));
                if(!Eligible(source) || source.Length!=item.Size || source.LastWriteTimeUtc!=item.Modified) continue;
                File.Move(source.FullName,Path.Combine(root,item.Name),false);
                movedItems.Remove(item);
                count++;
            } catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException) {}
        }
        return $"Restaurados {count}. Pendentes {movedItems.Count}.";
    }
    const FileAttributes Skip=FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint|FileAttributes.Offline;
    static string Group(string ext)=>ext.ToLowerInvariant() switch {
        ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif"=>"Imagens",
        ".pdf" or ".docx" or ".txt" or ".xlsx" or ".csv" or ".pptx"=>"Documentos",
        ".msi" or ".exe"=>"Instaladores",
        ".zip" or ".7z" or ".rar"=>"Compactados",
        _=>null
    };
    static bool Eligible(FileInfo file)=>file.Exists && (file.Attributes&Skip)==0 &&
        !file.Name.StartsWith("~") && !file.Name.StartsWith(".");
    static void CheckFolder(string folder) {
        if((File.GetAttributes(folder)&(Skip|FileAttributes.Directory))!=FileAttributes.Directory)
            throw new InvalidDataException("Use uma pasta Downloads local, sem links ou redirecionamentos.");
    }
    internal Downloads(CancellationToken token,string folder=null) {
        root=folder??Location();
        if(!Path.IsPathFullyQualified(root) || root.StartsWith(@"\\") ||
            new DriveInfo(Path.GetPathRoot(root)).DriveType!=DriveType.Fixed)
            throw new InvalidDataException("Use uma pasta Downloads em disco local.");
        CheckFolder(root);
        int seen=0;
        foreach(var file in new DirectoryInfo(root).EnumerateFiles()) {
            token.ThrowIfCancellationRequested();
            if(++seen>5000) throw new InvalidDataException("Downloads tem mais de 5 mil arquivos. Reduza a pasta antes de organizar.");
            if(Group(file.Extension) is string group && Eligible(file))
                items.Add(new(file.Name,group,file.Length,file.LastWriteTimeUtc));
        }
    }
    internal string Summary=>items.Count==0?"Não encontrei arquivos compatíveis em Downloads.":
        string.Join(", ",items.GroupBy(f=>f.Group).Select(g=>g.Key+" ("+g.Count()+")"))+".";
    internal bool CanMove=>items.Count is >0 and <=500;
    internal string Move(CancellationToken token) {
        if(!CanMove) throw new InvalidDataException("Organize no máximo 500 arquivos por vez.");
        int moved=0;
        foreach(var item in items) {
            token.ThrowIfCancellationRequested();
            try {
                CheckFolder(root);
                var src=new FileInfo(Path.Combine(root,item.Name));
                if(!Eligible(src) || item.Size!=src.Length || item.Modified!=src.LastWriteTimeUtc) continue;
                string folder=Path.Combine(root,item.Group);
                Directory.CreateDirectory(folder);
                CheckFolder(folder);
                string target=Path.Combine(folder,item.Name);
                token.ThrowIfCancellationRequested();
                File.Move(src.FullName,target,false);
                if(File.Exists(target)) { movedItems.Add(item); moved++; }
            } catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException) {
                // Locked files, collisions and unsafe folders are left alone.
            }
        }
        return $"Downloads organizado. Movidos {moved} de {items.Count}. Ignorados {items.Count-moved}.";
    }
}
