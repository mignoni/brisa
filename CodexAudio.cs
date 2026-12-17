using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

// Only final user transcripts can become commands.
static class CodexAudio {
    [DataContract] class ThreadInfo {
        [DataMember] public string id {get;set;}
    }
    [DataContract] class Packet {
        [DataMember] public bool willRetry {get;set;}
        [DataMember] public string userAgent {get;set;}
        [DataMember] public object code {get;set;}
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
    // Show only protocol metadata. Raw server errors may contain private data.
    sealed class Attempt {
        internal readonly string protocol;
        internal string stage="initialize",cli="",reason="";
        internal bool retry;
        internal Attempt(string version) { protocol=version; }
        internal InvalidDataException Error(Packet error,bool request) {
            string msg=error==null?"":(error.message??"").ToLowerInvariant();
            string rpc=error==null?"":Convert.ToString(error.code);
            if(!Regex.IsMatch(rpc,@"^-?[0-9]{1,6}$")) rpc="";
            var status=Regex.Match(msg,@"\b(?:status(?: code)?|http(?:/\d(?:\.\d)?)?|response)?[ :=]*(\b[45]\d\d)\b").Groups[1].Value;
            bool start=stage=="abertura";
            string hint;
            reason=status!=""?"HTTP "+status:rpc!=""?"RPC "+rpc:request?"solicitação do servidor":"erro do serviço";
            if(status=="401" || Codex.AuthenticationFailed(msg) || msg.Contains("unauthorized"))
                hint="Login recusado. Clique em Conectar e entre novamente com o ChatGPT.";
            else if(status=="403" || msg.Contains("not entitled") || msg.Contains("forbidden"))
                hint="Acesso negado. Confira se a conta e a organização permitem voz no Codex.";
            else if(status=="429" || msg.Contains("rate limit") || msg.Contains("quota"))
                hint="Limite do Codex atingido. Confira o uso da conta e aguarde.";
            else if(msg.Contains("api key"))
                hint="Esta conexão exige chave. Atualize o CLI e confira o login do ChatGPT.";
            else if(msg.Contains("certificate") || msg.Contains("tls"))
                hint="Falha de certificado TLS. Confira o relógio e o proxy do Windows.";
            else if(msg.Contains("timed out") || msg.Contains("timeout") || msg.Contains("dns") || msg.Contains("error sending request") || msg.Contains("connection refused"))
                hint="Falha de rede. Confira a conexão e o proxy do Windows.";
            else if(status.StartsWith("5"))
                hint="Serviço indisponível. Tente novamente em alguns minutos.";
            else if(status=="400" || status=="404" || status=="410" || status=="422" || rpc=="-32602" ||
                    msg.Contains("unsupported") || msg.Contains("unknown variant") || msg.Contains("invalid params") ||
                    msg.Contains("unknown field") || msg.Contains("not supported") || msg.Contains("model_not_found")) {
                retry=start && protocol=="v3" && !request;
                hint="Protocolo ou modelo recusado. Atualize o Codex e clique em Iniciar.";
            } else if(rpc=="-32601" || msg.Contains("method not found"))
                hint="Este CLI não reconheceu o método. Atualize o Codex.";
            else if(request)
                hint="O CLI pediu uma interação inesperada. Verifique o login no Codex.";
            else
                hint="O Codex interrompeu a chamada. Confira se a voz funciona no próprio Codex.";
            return new InvalidDataException("Realtime "+protocol+" • "+stage+" • "+reason+cli+"\r\n"+hint);
        }
    }
    static async Task<Packet> Next(Process server,Attempt attempt,CancellationToken token) {
        string line=await server.StandardOutput.ReadLineAsync();
        token.ThrowIfCancellationRequested();
        if(line==null) throw new InvalidDataException("O Codex CLI encerrou a sessão Realtime. Atualize o Codex.");
        var p=Brain.Read<Packet>(line);
        if(p.error!=null || p.method=="error" || p.method=="thread/realtime/error" || (p.method!=null && p.id!=null)) {
            var error=p.error??(p.body==null?null:p.body.error??p.body);
            if(p.method=="error" && p.body!=null && p.body.willRetry) return p;
            throw attempt.Error(error,p.method!=null && p.id!=null);
        }
        return p;
    }
    static async Task<Packet> Call(Process server,Attempt attempt,StreamWriter writer,int id,string method,string fields,CancellationToken token) {
        await writer.WriteLineAsync("{\"id\":"+id+",\"method\":"+Brain.Json(method)+",\"params\":{"+fields+"}}");
        while(true) {
            var packet=await Next(server,attempt,token);
            if(Convert.ToString(packet.id)==id.ToString()) return packet.result;
        }
    }
    static async Task<string> Stream(Process server,Attempt attempt,Action<Func<string,Task>> output,Action<string> transcript,string offer,Action<string> answer,Action<string,bool> heard,CancellationToken token) {
        var writer=new StreamWriter(server.StandardInput.BaseStream,new UTF8Encoding(false)) {AutoFlush=true};
        var init=await Call(server,attempt,writer,1,"initialize","\"clientInfo\":{\"name\":\"brisa\",\"version\":\"0.5.0\"},\"capabilities\":{\"experimentalApi\":true}",token);
        await writer.WriteLineAsync("{\"method\":\"initialized\",\"params\":{}}");
        var version=Regex.Match(init.userAgent??"",@"/(\d{1,4}\.\d{1,4}\.\d{1,4})\b");
        if(version.Success) attempt.cli=" • CLI "+version.Groups[1].Value;
        attempt.stage="thread/start";
        var state=await Call(server,attempt,writer,2,"thread/start","\"ephemeral\":true,\"sandbox\":\"read-only\",\"approvalPolicy\":\"never\",\"developerInstructions\":\"Não execute ações nem use ferramentas.\"",token);
        var thread=state.thread.id;
        if(String.IsNullOrEmpty(thread)) throw new InvalidDataException("O Codex não iniciou a conversa.");
        attempt.stage="abertura";
        // SDP may arrive before the RPC acknowledgement.
        await writer.WriteLineAsync("{\"id\":3,\"method\":\"thread/realtime/start\",\"params\":{\"threadId\":"+Brain.Json(thread)+
            ",\"version\":"+Brain.Json(attempt.protocol)+",\"outputModality\":\"audio\",\"includeStartupContext\":false,\"clientManagedHandoffs\":true,"+
            "\"prompt\":\"Escute em português brasileiro. Não use ferramentas nem delegue. Aguarde em silêncio. Só fale ao receber uma resposta do aplicativo para ler em voz alta.\","+
            "\"transport\":{\"type\":\"webrtc\",\"sdp\":"+Brain.Json(offer)+"}}}");
        int sequence=3;
        if(output!=null) output(text=>writer.WriteLineAsync("{\"id\":"+(++sequence)+",\"method\":\"thread/realtime/appendSpeech\",\"params\":{\"threadId\":"+Brain.Json(thread)+",\"text\":"+Brain.Json(text)+"}}"));
        bool negotiated=false;
        while(true) {
            var p=await Next(server,attempt,token);
            var b=p.body;
            if(b==null || b.threadId!=thread) continue;
            if(p.method=="thread/realtime/closed") throw new InvalidDataException("O Codex encerrou o Realtime. Inicie uma nova chamada.");
            if(p.method=="thread/realtime/sdp" && !negotiated && !String.IsNullOrEmpty(b.sdp)) {
                attempt.stage="sessão";
                answer(b.sdp);
                negotiated=true;
            }
            if(!negotiated) continue;
            if(b.role=="assistant" && p.method=="thread/realtime/transcript/done" && transcript!=null)
                transcript(b.text);
            if(b.role!="user") continue;
            if(p.method=="thread/realtime/transcript/delta" && heard!=null && !String.IsNullOrEmpty(b.delta))
                heard("Detectei fala…",false);
            if(p.method!="thread/realtime/transcript/done" || String.IsNullOrWhiteSpace(b.text)) continue;
            if(b.text.Length>2000) throw new InvalidDataException("Pedido longo demais. Tente uma frase mais curta.");
            if(heard==null) return b.text.Trim();
            heard(b.text.Trim(),true);
        }
    }
    internal static async Task<string> Connect(Codex cli,string offer,Action<string> answer,Action<string,bool> heard,CancellationToken token,Action<Func<string,Task>> output=null,Action<string> transcript=null) {
        var first=new Attempt("v3");
        try { return await Start(first,cli,offer,answer,heard,token,output,transcript); }
        catch(InvalidDataException) { if(!first.retry) throw; }
        // No SDP answer has been applied, so the original local offer is still valid.
        token.ThrowIfCancellationRequested();
        try { return await Start(new Attempt("v1"),cli,offer,answer,heard,token,output,transcript); }
        catch(InvalidDataException ex) {
            throw new InvalidDataException(ex.Message+"\r\nTentativa anterior em v3 • "+first.reason);
        }
    }
    static async Task<string> Start(Attempt attempt,Codex cli,string offer,Action<string> answer,Action<string,bool> heard,CancellationToken token,Action<Func<string,Task>> output,Action<string> transcript) {
        var info=cli.StartInfo("app-server --disable shell_tool --disable apps --disable hooks -c web_search=disabled -c forced_login_method=chatgpt -c sandbox_mode=read-only -c approval_policy=never",Path.GetTempPath());
        token.ThrowIfCancellationRequested();
        using(var server=Process.Start(info)) {
            Action kill=delegate {
                try { if(!server.HasExited) server.Kill(); } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
            };
            using(token.Register(kill)) {
                try {
                    server.BeginErrorReadLine();
                    return await Stream(server,attempt,output,transcript,offer,answer,heard,token);
                } finally { kill(); }
            }
        }
    }
    internal static async Task<string> Run(Codex cli,IntPtr handle,Action<int> level,Action<string,bool> heard,Func<bool> speak,Action<Func<string,Task>> output,CancellationToken token,Action<string> transcript) {
        bool audible=false;
        using(var life=CancellationTokenSource.CreateLinkedTokenSource(token))
        using(var media=new WebAudio()) {
            life.CancelAfter(TimeSpan.FromSeconds(45));
            try {
                string offer=await media.Open(handle,false,peak=>{
                    if(life.IsCancellationRequested) return;
                    life.CancelAfter(Timeout.Infinite);
                    if(audible!=speak()) { audible=speak(); media.Send(audible?"sound":"silent"); }
                    level(peak);
                },life.Token);
                await Task.Yield();
                var session=Connect(cli,offer,s=>media.Send("answer:"+s),heard,life.Token,output,transcript);
                if(await Task.WhenAny(session,media.Failure.Task)==media.Failure.Task) {
                    life.Cancel();
                    try { await session; } catch(Exception) {}
                    await media.Failure.Task;
                }
                return await session;
            } catch(Exception e) {
                token.ThrowIfCancellationRequested();
                if(life.IsCancellationRequested && !media.Failure.Task.IsCompleted)
                    throw new InvalidDataException("O Realtime não conectou em 45 segundos. Confira a rede e a versão do Codex.");
                if(e is InvalidDataException) throw;
                throw new InvalidDataException("Falha no Realtime ("+e.GetType().Name+"). Confira o Microsoft Edge WebView2 Runtime e o Codex CLI.");
            } finally { life.Cancel(); }
        }
    }
}
