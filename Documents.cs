using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Documents {
    internal static string Limit(string text,int max=1800)=>string.IsNullOrWhiteSpace(text)?"Não encontrei texto legível.":
        text.Length>max?text[..max]+"… (trecho)":text;
    // Only read files explicitly copied from Explorer. Never resolve external relationships.
    internal static async Task<string> Read(string path,CancellationToken token) {
        var file=new FileInfo(path);
        if(!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\") || new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed ||
           (file.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.System))!=0 || file.Length>16_000_000)
            throw new InvalidDataException("Copie um arquivo local de até 16 MB.");
        var ext=file.Extension.ToLowerInvariant();
        if(ext is not (".txt" or ".docx" or ".pptx" or ".xlsx" or ".pdf")) throw new InvalidDataException("Use TXT, DOCX, PPTX, XLSX ou PDF.");
        byte[] bytes=await File.ReadAllBytesAsync(path,token);
        if(ext==".txt") return Limit(Encoding.UTF8.GetString(bytes));
        if(ext==".pdf") return Limit(await Vision.Read(bytes,token,true));
        using var zip=new ZipArchive(new MemoryStream(bytes));
        var output=new StringBuilder();
        string[] parts=ext switch {
            ".docx"=>["word/document.xml"],
            ".pptx"=>["ppt/slides/slide1.xml"],
            _=>["xl/worksheets/sheet1.xml"]
        };
        var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4000000};
        var shared=new System.Collections.Generic.List<string>();
        if(ext==".xlsx" && zip.GetEntry("xl/sharedStrings.xml") is {} strings) {
            using var stream=strings.Open();
            using var reader=XmlReader.Create(stream,settings);
            while(reader.Read() && shared.Count<10000) {
                token.ThrowIfCancellationRequested();
                if(reader.NodeType==XmlNodeType.Element && reader.LocalName=="si") {
                    using var entry=reader.ReadSubtree();
                    var value=new StringBuilder();
                    while(entry.Read()) if(entry.NodeType==XmlNodeType.Text) value.Append(entry.Value);
                    shared.Add(value.ToString());
                }
            }
        }
        foreach(var part in parts) {
            if(zip.GetEntry(part) is not {} entry) continue;
            using var stream=entry.Open();
            using var reader=XmlReader.Create(stream,settings);
            bool index=false;
            while(output.Length<1800 && reader.Read()) {
                token.ThrowIfCancellationRequested();
                if(reader.NodeType!=XmlNodeType.Element) continue;
                if(reader.LocalName=="c") index=reader.GetAttribute("t")=="s";
                if(reader.LocalName is not ("t" or "v") || reader.IsEmptyElement) continue;
                if(!reader.Read() || reader.NodeType!=XmlNodeType.Text) continue;
                string text=reader.Value;
                if(index) text=int.TryParse(text,out int n) && n>=0 && n<shared.Count?shared[n]:"";
                output.Append(text).Append(' ');
            }
        }
        return Limit(output.ToString());
    }
    internal static async Task<string> ClipboardRequest(string command,CancellationToken token) {
        if(command=="leia a área de transferência") return Limit(Clipboard.GetText());
        if(command=="leia o arquivo copiado") {
            var files=Clipboard.GetFileDropList();
            if(files.Count!=1) return "Copie um único arquivo no Explorador e repita o pedido.";
            string path=files[0];
            return await Task.Run(()=>Read(path,token),token);
        }
        if(command=="leia a imagem copiada") {
            using var image=Clipboard.GetImage();
            if(image==null) return "Copie uma imagem para usar o OCR local.";
            using var stream=new MemoryStream();
            image.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
            return Limit(await Vision.Read(stream.ToArray(),token));
        }
        return null;
    }
    internal static string Draft(string kind,string text) {
        if(text.Length>1500 || text.Any(char.IsControl)) return "Dite um texto curto em uma linha.";
        string service=kind switch {"documento"=>"Word","apresentação"=>"PowerPoint","planilha"=>"Excel",_=>"Outlook"};
        var type=Type.GetTypeFromProgID(service+".Application");
        if(type==null) return "É necessário ter o "+service+" clássico instalado para criar o rascunho.";
        dynamic app=Activator.CreateInstance(type);
        try {
            switch(service) {
                case "Word":
                    app.Visible=true;
                    app.Documents.Add().Content.Text=text;
                    break;
                case "PowerPoint":
                    app.Visible=-1;
                    var slide=app.Presentations.Add().Slides.Add(1,1);
                    slide.Shapes.Title.TextFrame.TextRange.Text=text;
                    break;
                case "Excel":
                    app.Visible=true;
                    var cell=app.Workbooks.Add(-4167).ActiveSheet.Range["A1"];
                    cell.NumberFormat="@";
                    cell.Value2="'"+text;
                    break;
                default:
                    var item=app.CreateItem(kind=="compromisso"?1:0);
                    if(kind=="compromisso") item.Subject=text;
                    else item.Body=text;
                    item.Display(false);
                    break;
            }
            return "Rascunho aberto no "+service+". Confira antes de salvar ou enviar.";
        } finally { Marshal.ReleaseComObject(app); }
    }
}
