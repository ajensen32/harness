using System.Text.Json;
#pragma warning disable MCPSDK001
using Harness.Infrastructure.Ai;
using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

namespace Harness.Infrastructure.Ai.Tests;

public sealed class SyntheticMcpTests
{
    [Fact]
    public void InvalidEditorServerDoesNotDisableValidSiblings()
    {
        var options = new CreateSessionOptions();
        var skipped = new List<string>();
        McpSessionConfig.Apply(options, [
            new("broken", "fixture", """{"type":"stdio","command":"node","envFile":"missing.env"}"""),
            new("inputs", "fixture", """{"command":"node","args":["${input:missing}"]}"""),
            new("working", "fixture", """{"command":"node","args":[],"type":"stdio"}"""),
            new("web", "fixture", """{"url":"https://example.org/mcp"}""")], skipped.Add);
        Assert.Equal(["broken", "inputs"], skipped);
        Assert.Equal(["working", "web"], options.Mcp.Servers!.Keys);
    }

    [Fact]
    public async Task Selected_stdio_server_exposes_and_runs_a_synthetic_read_only_probe()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        await using var client = new CopilotClient(new CopilotClientOptions
        {
            Mode = CopilotClientMode.CodingAgent,
            Runtime = RuntimeConnection.ForSpawnedStdio()
        });
        await client.StartAsync(timeout.Token);
        var options = new CreateSessionOptions
        {
            Model = "gpt-5.4",
            WorkingDirectory = Path.GetTempPath(),
            EnableConfigDiscovery = false,
            Tools = new() { AvailableTools = [] },
            Permissions = new() { OnRequest = (permission, _) => Task.FromResult(
                permission is PermissionRequestMcp { ServerName: "synthetic", ReadOnly: true }
                    ? PermissionDecision.ApproveOnce()
                    : PermissionDecision.UserNotAvailable()) }
        };
        const string server = "const r=require('readline').createInterface({input:process.stdin});r.on('line',s=>{let m;try{m=JSON.parse(s)}catch{return}if(!m.id)return;let result;if(m.method==='initialize')result={protocolVersion:'2024-11-05',capabilities:{tools:{}},serverInfo:{name:'Harness synthetic',version:'1'}};else if(m.method==='notifications/initialized')return;else if(m.method==='tools/list')result={tools:[{name:'read_probe',description:'Returns a fixed synthetic status string',inputSchema:{type:'object',properties:{}},annotations:{readOnlyHint:true,destructiveHint:false,idempotentHint:true,openWorldHint:false}}]};else if(m.method==='tools/call')result={content:[{type:'text',text:'synthetic read ok'}],isError:false};else result={};process.stdout.write(JSON.stringify({jsonrpc:'2.0',id:m.id,result})+'\\n')});";
        var definition = new McpDefinition("synthetic", "test", JsonSerializer.Serialize(new
        {
            type = "stdio",
            command = "node",
            args = new[] { "-e", server },
            tools = new[] { "read_probe" },
            timeout = 8000
        }));
        McpSessionConfig.Apply(options, [definition]);
        await using var session = await client.CreateSessionAsync(options, timeout.Token);
        var servers = (await session.Rpc.Mcp.ListAsync(timeout.Token)).Servers;
        Assert.Contains(servers, x => x.Name == "synthetic");
        var result = await session.Rpc.Mcp.CallToolAsync("synthetic", "read_probe", new { }, timeout.Token);
        Assert.Contains("synthetic read ok", JsonSerializer.Serialize(result), StringComparison.Ordinal);
    }
}
