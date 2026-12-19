using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

// Opt-in subset of MCP Streamable HTTP. No shell, credentials, redirects or server-provided commands.
static class LocalMcp {
    internal record Config(int Port,string Tool);
    internal static async Task<string> Query(CancellationToken token) {
        string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Brisa","mcp.json");
        if(!File.Exists(file)) return "Integração local desativada. Consulte a seção MCP no guia.";
        if(new FileInfo(file).Length>2048) throw new InvalidDataException("Configuração MCP grande demais.");
        var config=JsonSerializer.Deserialize<Config>(await File.ReadAllTextAsync(file,token));
        using var handler=new HttpClientHandler {AllowAutoRedirect=false,UseCookies=false,UseProxy=false};
        return await Read(config,handler,token);
    }
    internal static async Task<string> Read(Config config,HttpMessageHandler handler,CancellationToken token) {
        const string version="2025-06-18";
        if(config==null || config.Port is <1024 or >65535 || !Regex.IsMatch(config.Tool??"",@"^[a-zA-Z0-9_.-]{1,64}\z"))
            throw new InvalidDataException("Verifique a porta e a ferramenta em mcp.json.");
        using var http=new HttpClient(handler,false){MaxResponseContentBufferSize=65536,Timeout=TimeSpan.FromSeconds(8)};
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/event-stream");
        var url=new Uri($"http://127.0.0.1:{config.Port}/mcp");
        async Task<JsonNode> Call(string method,int id,object args) {
            var request=new JsonObject {["jsonrpc"]="2.0",["method"]=method,["params"]=JsonSerializer.SerializeToNode(args)};
            if(id!=0) request["id"]=id;
            using var body=new StringContent(request.ToJsonString(),Encoding.UTF8,"application/json");
            using var response=await http.PostAsync(url,body,token);
            response.EnsureSuccessStatusCode();
            if(id==0) return null;
            if(id==1 && response.Headers.TryGetValues("Mcp-Session-Id",out var values))
                http.DefaultRequestHeaders.Add("Mcp-Session-Id",values.Single());
            if(response.Content.Headers.ContentType?.MediaType!="application/json")
                throw new InvalidDataException("O servidor MCP precisa responder em JSON.");
            var msg=JsonNode.Parse(await response.Content.ReadAsStringAsync(token));
            if((int?)msg?["id"]!=id || msg["result"]==null) throw new InvalidDataException("Resposta MCP inválida.");
            return msg["result"];
        }
        var hello=await Call("initialize",1,new {protocolVersion=version,capabilities=new {},clientInfo=new {name="brisa",version="2.0.0"}});
        if((string)hello["protocolVersion"]!=version || hello["capabilities"]?["tools"]==null)
            throw new InvalidDataException("Servidor MCP incompatível com a consulta.");
        http.DefaultRequestHeaders.Add("MCP-Protocol-Version",version);
        await Call("notifications/initialized",0,new {});
        var list=await Call("tools/list",2,new {});
        var tool=list["tools"].AsArray().SingleOrDefault(t=>(string)t["name"]==config.Tool);
        if((bool?)tool?["annotations"]?["readOnlyHint"]!=true || tool["inputSchema"]?["required"] is JsonArray {Count:>0})
            throw new InvalidDataException("Autorize uma ferramenta MCP de leitura sem parâmetros obrigatórios.");
        var result=await Call("tools/call",3,new {name=config.Tool,arguments=new {}});
        if((bool?)result["isError"]==true) throw new InvalidDataException("A consulta MCP não foi concluída.");
        var text=string.Join(" ",result["content"].AsArray().Where(p=>(string)p["type"]=="text").Select(p=>(string)p["text"]));
        return Documents.Limit(text);
    }
}
