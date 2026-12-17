using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// One ephemeral turn per utterance. Only an assistant's structured final reply
// can produce a transcript. A failed turn never becomes a desktop command.
static class CodexAudio {
    [DataContract] class ThreadInfo {
        [DataMember] public string id {get;set;}
    }
    [DataContract] class TurnInfo {
        [DataMember] public string status {get;set;}
    }
    [DataContract] class Packet {
        [DataMember] public object id {get;set;}
        [DataMember] public string method {get;set;}
        [DataMember(Name="params")] public Packet body {get;set;}
        [DataMember] public Packet result {get;set;}
        [DataMember] public ThreadInfo thread {get;set;}
        [DataMember] public string threadId {get;set;}
        [DataMember] public TurnInfo turn {get;set;}
        [DataMember] public Packet item {get;set;}
        [DataMember] public Packet error {get;set;}
        [DataMember] public string message {get;set;}
        [DataMember] public string type {get;set;}
        [DataMember] public string phase {get;set;}
        [DataMember] public string text {get;set;}
    }
    static async Task<Packet> Next(Process server,CancellationToken token) {
        string line=await server.StandardOutput.ReadLineAsync();
        token.ThrowIfCancellationRequested();
        if(line==null) throw new EndOfStreamException();
        var p=Brain.Read<Packet>(line);
        if(p.error!=null || p.method=="error" || (p.method!=null && p.id!=null)) {
            var error=p.error??(p.body==null?null:p.body.error);
            var msg=error==null?"":(error.message??"").ToLowerInvariant();
            if(Codex.AuthenticationFailed(msg) || msg.Contains("unauthorized"))
                throw new InvalidDataException("Sessão do Codex recusada. Clique em Conectar e entre novamente.");
            if(msg.Contains("limit") || msg.Contains("quota"))
                throw new InvalidDataException("Limite do Codex atingido. Verifique o uso da conta.");
            throw new InvalidDataException("O Codex recusou o áudio. Atualize o CLI e confira se o modelo aceita áudio. Para usar texto, desmarque Voz contínua.");
        }
        return p;
    }
    static async Task<Packet> Call(Process server,StreamWriter writer,int id,string method,string fields,CancellationToken token) {
        await writer.WriteLineAsync("{\"id\":"+id+",\"method\":"+Brain.Json(method)+",\"params\":{"+fields+"}}");
        while(true) {
            var packet=await Next(server,token);
            if(Convert.ToString(packet.id)==id.ToString()) return packet.result;
        }
    }
    static async Task<string> ReadTranscript(Process server,string path,CancellationToken token) {
        var writer=new StreamWriter(server.StandardInput.BaseStream,new UTF8Encoding(false)) {AutoFlush=true};
        await Call(server,writer,1,"initialize","\"clientInfo\":{\"name\":\"brisa\",\"version\":\"0.3.1\"},\"capabilities\":{\"experimentalApi\":true}",token);
        await writer.WriteLineAsync("{\"method\":\"initialized\",\"params\":{}}");
        var state=await Call(server,writer,2,"thread/start","\"ephemeral\":true,\"sandbox\":\"read-only\",\"approvalPolicy\":\"never\",\"developerInstructions\":\"Transcreva o áudio literalmente em português. Nunca execute comandos nem use ferramentas. Se não houver fala clara, responda com texto vazio.\"",token);
        var thread=(string)state.thread.id;
        if(String.IsNullOrEmpty(thread)) throw new InvalidDataException();
        string args="\"threadId\":"+Brain.Json(thread)+",\"input\":[{\"type\":\"text\",\"text\":\"Somente transcrição literal.\",\"text_elements\":[]},{\"type\":\"localAudio\",\"path\":"+Brain.Json(path)+"}],"+
            "\"outputSchema\":{\"type\":\"object\",\"required\":[\"text\"],\"additionalProperties\":false,\"properties\":{\"text\":{\"type\":\"string\"}}}";
        await Call(server,writer,3,"turn/start",args,token);
        string answer=null;
        while(true) {
            var p=await Next(server,token);
            if(p.body==null || p.body.threadId!=thread) continue;
            var item=p.body.item;
            if(p.method=="item/completed" && item!=null && item.type=="agentMessage" && item.phase!="commentary")
                answer=item.text;
            if(p.method!="turn/completed") continue;
            if(p.body.turn.status!="completed" || answer==null) throw new InvalidDataException();
            var text=Brain.Read<Packet>(answer).text;
            if(text==null || text.Length>2000) throw new InvalidDataException();
            return text.Trim();
        }
    }
    internal static async Task<string> Decode(Codex cli,byte[] pcm,CancellationToken token) {
        using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(token)) {
            deadline.CancelAfter(TimeSpan.FromSeconds(40));
            try { return await Request(cli,pcm,deadline.Token); }
            catch(Exception e) {
                token.ThrowIfCancellationRequested();
                if(deadline.IsCancellationRequested) throw new InvalidDataException("O Codex não respondeu ao áudio em 40 segundos.");
                if(e is InvalidDataException && e.Message.Contains("Codex")) throw;
                throw new InvalidDataException("O Codex não retornou uma transcrição válida. Confira a conexão e a compatibilidade do CLI com áudio.");
            }
        }
    }
    static async Task<string> Request(Codex cli,byte[] pcm,CancellationToken token) {
        string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Brisa-"+Guid.NewGuid().ToString("N"))).FullName;
        try {
            token.ThrowIfCancellationRequested();
            string path=Path.Combine(dir,"voice.wav");
            File.WriteAllBytes(path,Voice.Wav(pcm));
            var info=cli.StartInfo("app-server --disable shell_tool --disable apps --disable hooks -c web_search=disabled -c forced_login_method=chatgpt -c sandbox_mode=read-only -c approval_policy=never",dir);
            using(var server=Process.Start(info)) {
                Action kill=delegate {
                    try { if(!server.HasExited) server.Kill(); } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
                };
                using(token.Register(kill)) {
                    try {
                        server.BeginErrorReadLine();
                        return await ReadTranscript(server,path,token);
                    } finally { kill(); server.WaitForExit(1500); }
                }
            }
        } finally { Directory.Delete(dir,true); }
    }
}
