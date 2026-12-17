using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Only final user transcripts can become commands.
static class CodexAudio {
    [DataContract] class ThreadInfo {
        [DataMember] public string id {get;set;}
    }
    [DataContract] class Packet {
        [DataMember] public object id {get;set;}
        [DataMember] public string method {get;set;}
        [DataMember(Name="params")] public Packet body {get;set;}
        [DataMember] public Packet result {get;set;}
        [DataMember] public ThreadInfo thread {get;set;}
        [DataMember] public string threadId {get;set;}
        [DataMember] public string sdp {get;set;}
        [DataMember] public Packet error {get;set;}
        [DataMember] public string message {get;set;}
        [DataMember] public string role {get;set;}
        [DataMember] public string delta {get;set;}
        [DataMember] public string text {get;set;}
    }
    static async Task<Packet> Next(Process server,CancellationToken token) {
        string line=await server.StandardOutput.ReadLineAsync();
        token.ThrowIfCancellationRequested();
        if(line==null) throw new InvalidDataException("O Codex CLI encerrou a sessão Realtime. Atualize o Codex.");
        var p=Brain.Read<Packet>(line);
        if(p.error!=null || p.method=="error" || p.method=="thread/realtime/error" || (p.method!=null && p.id!=null)) {
            var error=p.error??(p.body==null?null:p.body.error??p.body);
            var msg=error==null?"":(error.message??"").ToLowerInvariant();
            if(Codex.AuthenticationFailed(msg) || msg.Contains("unauthorized"))
                throw new InvalidDataException("Sessão do Codex recusada. Clique em Conectar e entre novamente.");
            if(msg.Contains("limit") || msg.Contains("quota"))
                throw new InvalidDataException("Limite do Codex atingido. Verifique o uso da conta.");
            if(msg.Contains("403") || msg.Contains("not entitled") || msg.Contains("forbidden"))
                throw new InvalidDataException("O Codex negou acesso ao Realtime. Confira a disponibilidade na sua conta.");
            if(msg.Contains("method") || msg.Contains("invalid params") || msg.Contains("unknown field"))
                throw new InvalidDataException("Este Codex CLI não reconheceu o protocolo Realtime. Atualize o Codex.");
            if(msg.Contains("api key"))
                throw new InvalidDataException("O Codex exigiu chave para esta conexão Realtime. Atualize o CLI e confira o login do ChatGPT.");
            throw new InvalidDataException("Falha no Realtime do Codex. Confira a conexão e o acesso a voz na conta.");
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
    static async Task<string> Stream(Process server,Action<Func<string,Task>> output,string offer,Action<string> answer,Action<string,bool> heard,CancellationToken token) {
        var writer=new StreamWriter(server.StandardInput.BaseStream,new UTF8Encoding(false)) {AutoFlush=true};
        await Call(server,writer,1,"initialize","\"clientInfo\":{\"name\":\"brisa\",\"version\":\"0.4.0\"},\"capabilities\":{\"experimentalApi\":true}",token);
        await writer.WriteLineAsync("{\"method\":\"initialized\",\"params\":{}}");
        var state=await Call(server,writer,2,"thread/start","\"ephemeral\":true,\"sandbox\":\"read-only\",\"approvalPolicy\":\"never\",\"developerInstructions\":\"Não execute ações nem use ferramentas.\"",token);
        var thread=state.thread.id;
        if(String.IsNullOrEmpty(thread)) throw new InvalidDataException("O Codex não iniciou a conversa.");
        // SDP may arrive before the RPC acknowledgement.
        await writer.WriteLineAsync("{\"id\":3,\"method\":\"thread/realtime/start\",\"params\":{\"threadId\":"+Brain.Json(thread)+
            ",\"version\":\"v1\",\"outputModality\":\"audio\",\"includeStartupContext\":false,\"clientManagedHandoffs\":true,"+
            "\"prompt\":\"Escute em português brasileiro. Não use ferramentas nem delegue. Aguarde em silêncio. Só fale ao receber uma resposta do aplicativo para ler em voz alta.\","+
            "\"transport\":{\"type\":\"webrtc\",\"sdp\":"+Brain.Json(offer)+"}}}");
        int sequence=3;
        if(output!=null) output(text=>writer.WriteLineAsync("{\"id\":"+(++sequence)+",\"method\":\"thread/realtime/appendSpeech\",\"params\":{\"threadId\":"+Brain.Json(thread)+",\"text\":"+Brain.Json(text)+"}}"));
        bool negotiated=false;
        while(true) {
            var p=await Next(server,token);
            var b=p.body;
            if(b==null || b.threadId!=thread) continue;
            if(p.method=="thread/realtime/closed") throw new InvalidDataException("O Codex encerrou o Realtime. Inicie uma nova chamada.");
            if(p.method=="thread/realtime/sdp" && !negotiated && !String.IsNullOrEmpty(b.sdp)) {
                answer(b.sdp);
                negotiated=true;
            }
            if(!negotiated || b.role!="user") continue;
            if(p.method=="thread/realtime/transcript/delta" && heard!=null && !String.IsNullOrEmpty(b.delta))
                heard("Detectei fala…",false);
            if(p.method!="thread/realtime/transcript/done" || String.IsNullOrWhiteSpace(b.text)) continue;
            if(b.text.Length>2000) throw new InvalidDataException("Pedido longo demais. Tente uma frase mais curta.");
            if(heard==null) return b.text.Trim();
            heard(b.text.Trim(),true);
        }
    }
    internal static async Task<string> Connect(Codex cli,string offer,Action<string> answer,Action<string,bool> heard,CancellationToken token,Action<Func<string,Task>> output=null) {
        var info=cli.StartInfo("app-server --disable shell_tool --disable apps --disable hooks -c web_search=disabled -c forced_login_method=chatgpt -c sandbox_mode=read-only -c approval_policy=never",Path.GetTempPath());
        token.ThrowIfCancellationRequested();
        using(var server=Process.Start(info)) {
            Action kill=delegate {
                try { if(!server.HasExited) server.Kill(); } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
            };
            using(token.Register(kill)) {
                try {
                    server.BeginErrorReadLine();
                    return await Stream(server,output,offer,answer,heard,token);
                } finally { kill(); }
            }
        }
    }
    internal static async Task<string> Run(Codex cli,IntPtr handle,Action<int> level,Action<string,bool> heard,Func<bool> speak,Action<Func<string,Task>> output,CancellationToken token) {
        bool test=heard==null, audible=false;
        using(var life=CancellationTokenSource.CreateLinkedTokenSource(token))
        using(var media=new WebAudio()) {
            life.CancelAfter(TimeSpan.FromSeconds(45));
            try {
                string offer=await media.Open(handle,false,peak=>{
                    if(life.IsCancellationRequested) return;
                    if(!test) life.CancelAfter(Timeout.Infinite);
                    if(!test && audible!=speak()) { audible=speak(); media.Send(audible?"sound":"silent"); }
                    level(peak);
                },life.Token);
                await Task.Yield();
                var session=Connect(cli,offer,s=>media.Send("answer:"+s),heard,life.Token,output);
                if(await Task.WhenAny(session,media.Failure.Task)==media.Failure.Task) {
                    life.Cancel();
                    try { await session; } catch(Exception) {}
                    await media.Failure.Task;
                }
                return await session;
            } catch(Exception e) {
                token.ThrowIfCancellationRequested();
                if(life.IsCancellationRequested && !media.Failure.Task.IsCompleted)
                    throw new InvalidDataException("O Realtime não conectou ou não transcreveu o teste em 45 segundos. Confira a rede e a versão do Codex.");
                if(e is InvalidDataException) throw;
                throw new InvalidDataException("Falha no Realtime ("+e.GetType().Name+"). Confira o Microsoft Edge WebView2 Runtime e o Codex CLI.");
            } finally { life.Cancel(); }
        }
    }
}
