using System.Text;
using HyacineCore.Server.GameServer.Server.Packet.Send.ClientLua;
using HyacineCore.Server.GameServer.Server.ClientLua;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.GameServer.Server;

/// <summary>
///     单条连接的客户端 Lua 通道：负责水印/界面脚本的推送。
///     推送时机跟 4.7 客户端一致——收到 <c>SetClientPausedScRsp</c> 之后，客户端才会重绘版本与水印图层。
/// </summary>
public sealed class ClientLuaSession(Connection connection)
{
    private static readonly Logger Logger = new("ClientLua");

    public async Task SendAsync(string lua)
    {
        await connection.SendPacket(new PacketClientDownloadDataScNotify(lua));
    }

    public async Task SendWatermarkAsync()
    {
        if (connection.Player is not { } player) return;

        var lua = WatermarkLua.Build(player.Uid, player.Data.Name);
        if (lua == null) return;

        await SendAsync(lua);
        Logger.Debug($"[水印] 已推送 UID {player.Uid} 的水印脚本");
    }

    /// <summary>登录界面稳定后调用：水印 + 上面的对话框文字处理，一次推完。</summary>
    public async Task SendClientUiAsync()
    {
        if (connection.Player is not { } player) return;

        var watermark = WatermarkLua.Build(player.Uid, player.Data.Name);
        if (watermark == null) return;

        await SendAsync(watermark);
        Logger.Debug($"[水印] SetClientPaused 后推送 UID {player.Uid} 的水印脚本");
    }
}