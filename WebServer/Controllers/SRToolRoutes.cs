using System.Text.Json;
using System.Text.Json.Serialization;
using HyacineCore.Server.Command.Command.Cmd;
using HyacineCore.Server.Database.Account;
using HyacineCore.Server.GameServer.Server;
using HyacineCore.Server.Util;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace HyacineCore.Server.WebServer.Controllers;

/// <summary>
///     SRTool (srtools.neonteam.dev / srtools.pages.dev) bridge: the website pushes a freesr-data
///     payload onto a player, and can pull the current build back out as freesr-data.json.
///     Same contract as the LunarCore plugin (POST /sr-tools, GET /sr-tools-export?uid=).
/// </summary>
[ApiController]
[EnableCors("AllowAll")]
[Route("/")]
public class SRToolRoutes : ControllerBase
{
    private static readonly Logger Logger = new("SRTool");

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    /// <summary>探活：网站或浏览器直接打开时返回 200，方便确认地址通了。</summary>
    [HttpGet("sr-tools")]
    [HttpHead("sr-tools")]
    public IActionResult Ping()
    {
        Logger.Info("[SRTool] GET /sr-tools (ping)");
        return new JsonResult(new SRToolResponse(200, "OK"));
    }

    /// <summary>浏览器直接访问根路径时的说明页，用来判断域名/端口是否指对。</summary>
    [HttpGet("sr-tools/health")]
    public IActionResult Health()
    {
        return new JsonResult(new SRToolResponse(200, "HyacineCore SRTool bridge OK"));
    }

    [HttpPost("sr-tools")]
    [HttpPost("sr-tools/import")]
    [HttpPost("sr-tools/apply")]
    public async Task<IActionResult> Import([FromBody] SRToolRequest? req)
    {
        Logger.Info($"[SRTool] POST /sr-tools username={req?.Username} data={(req?.Data == null ? "null(health check)" : "present")}");

        if (req == null || string.IsNullOrWhiteSpace(req.Username))
            return new JsonResult(new SRToolResponse(400, "malformed body")) { StatusCode = 400 };

        var account = AccountData.GetAccountByUserName(req.Username);
        if (account == null)
            return new JsonResult(new SRToolResponse(401, $"username not found on server {req.Username}")) { StatusCode = 401 };

        var player = Listener.GetActiveConnection(account.Uid)?.Player;
        if (player == null)
            return new JsonResult(new SRToolResponse(400, $"player is offline {req.Username}")) { StatusCode = 400 };

        // A bare connect (no data) is a health check: report OK without touching the account.
        if (req.Data == null)
            return new JsonResult(new SRToolResponse(200, "OK"));

        try
        {
            var (avatars, items) = await CommandJson.ApplyAsync(player, req.Data,
                msg =>
                {
                    Logger.Info($"[SRTool] uid {player.Uid}: {msg}");
                    return Task.CompletedTask;
                });

            return new JsonResult(new SRToolResponse(200, $"OK (avatars {avatars}, items {items})"));
        }
        catch (Exception e)
        {
            return new JsonResult(new SRToolResponse(500, "Internal Server Error: " + e.Message)) { StatusCode = 500 };
        }
    }

    [HttpGet("sr-tools-export")]
    [HttpGet("sr-tools/export")]
    public IActionResult Export([FromQuery] int uid)
    {
        if (uid == 0)
            return new JsonResult(new SRToolResponse(400, "uid query param is missing")) { StatusCode = 400 };

        var player = Listener.GetActiveConnection(uid)?.Player;
        if (player == null)
            return new JsonResult(new SRToolResponse(401, $"player with uid: {uid} not found on the server")) { StatusCode = 401 };

        try
        {
            var data = CommandJson.Export(player);
            var json = JsonSerializer.Serialize(data, Options);
            return File(System.Text.Encoding.UTF8.GetBytes(json), "application/json", "freesr-data.json");
        }
        catch (Exception e)
        {
            return new JsonResult(new SRToolResponse(500, "Internal Server Error: " + e.Message)) { StatusCode = 500 };
        }
    }

    public sealed class SRToolRequest
    {
        [JsonPropertyName("username")] public string? Username { get; set; }
        [JsonPropertyName("password")] public string? Password { get; set; }
        [JsonPropertyName("data")] public CommandJson.FreeSrData? Data { get; set; }
    }

    public sealed class SRToolResponse(int status, string message)
    {
        [JsonPropertyName("status")] public int Status { get; } = status;
        [JsonPropertyName("message")] public string Message { get; } = message;
    }
}