using System.Collections.Concurrent;
using System.Net;
using System.Text;
using HyacineCore.Server.Kcp.KcpSharp;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.Kcp;

public class HyacineCoreConnection
{
    public const int HANDSHAKE_SIZE = 20;
    public static readonly ConcurrentBag<int> BannedPackets = [];
    private static readonly Logger Logger = new("GameServer");
    public static readonly ConcurrentDictionary<int, string> LogMap = [];
    public static readonly ConcurrentDictionary<string, int> NameToOpcode = new(StringComparer.Ordinal);

    public static readonly ConcurrentBag<int> IgnoreLog =
    [
        CmdIds.PlayerHeartBeatCsReq, CmdIds.PlayerHeartBeatScRsp, CmdIds.SceneEntityMoveCsReq,
        CmdIds.SceneEntityMoveScRsp, CmdIds.GetShopListCsReq, CmdIds.GetShopListScRsp, CmdIds.PlayerHeartBeatScRsp
    ];

    protected readonly CancellationTokenSource CancelToken;
    protected readonly KcpConversation Conversation;
    public readonly IPEndPoint RemoteEndPoint;

    public string DebugFile = "";
    public bool IsOnline = true;
    public StreamWriter? Writer;

    public HyacineCoreConnection(KcpConversation conversation, IPEndPoint remote)
    {
        Conversation = conversation;
        RemoteEndPoint = remote;
        CancelToken = new CancellationTokenSource();
        if (ConfigManager.Config.GameServer.UsePacketEncryption) XorKey = Crypto.ClientSecretKey!.GetXorKey();

        Start();
    }

    public byte[]? XorKey { get; set; }
    public ulong ClientSecretKeySeed { get; set; }

    public long? ConversationId => Conversation.ConversationId;

    public SessionStateEnum State { get; set; } = SessionStateEnum.INACTIVE;
    //public PlayerInstance? Player { get; set; }

    public virtual void Start()
    {
        Logger.Info($"New connection from {RemoteEndPoint}.");
        State = SessionStateEnum.WAITING_FOR_TOKEN;
    }

    public virtual void Stop()
    {
        //Player?.OnLogoutAsync();
        //Listener.UnregisterConnection(this);
        Conversation.Dispose();
        try
        {
            CancelToken.Cancel();
            CancelToken.Dispose();
        }
        catch
        {
        }

        IsOnline = false;
    }

    public void LogPacket(string sendOrRecv, ushort opcode, byte[] payload)
    {
        var logOption = ConfigManager.Config.ServerOption.LogOption;
        if (!logOption.EnableGamePacketLog) return;
        if (IgnoreLog.Contains(opcode)) return;

        var packetName = LogMap.GetValueOrDefault(opcode, "UnknownPacket");
        var output = $"{sendOrRecv}: {packetName}({opcode})";
        var showJsonText = !logOption.DisableLogDetailPacket;

        if (showJsonText)
        {
            try
            {
                var asJson = PacketLogHelper.ConvertPacketToJson(opcode, payload);
                output += "\r\n" + asJson;
            }
            catch
            {
                // ignore json parse failure and keep plain packet line
            }
        }

        if (logOption.LogPacketToConsole)
            Logger.Debug(output);

        if (DebugFile == "" || !logOption.SavePersonalDebugFile) return;

        var sw = GetWriter();
        sw.WriteLine(BuildDebugLogLine(output));
        sw.Flush();
    }

    private StreamWriter GetWriter()
    {
        // Create the file if it doesn't exist
        var file = new FileInfo(DebugFile);
        if (!file.Exists)
        {
            Directory.CreateDirectory(file.DirectoryName!);
            File.Create(DebugFile).Dispose();
        }

        Writer ??= new StreamWriter(DebugFile, true);
        return Writer;
    }

    private static string BuildDebugLogLine(string output)
    {
        if (Logger.ShouldShowTimeInLog())
        {
            return $"[{DateTime.Now:HH:mm:ss}] [GameServer] [DEBUG] {output}";
        }

        return $"[GameServer] [DEBUG] {output}";
    }

    public async Task SendPacket(byte[] packet)
    {
        try
        {
            if (ConfigManager.Config.GameServer.UsePacketEncryption)
                Crypto.Xor(packet, XorKey!);

            _ = await Conversation.SendAsync(packet, CancelToken.Token);
        }
        catch
        {
            // ignore
        }
    }

    public async Task SendPacket(BasePacket packet)
    {
        // Test
        if (packet.CmdId <= 0)
        {
            if (ConfigManager.Config.ServerOption.LogOption.EnableGamePacketLog)
                Logger.Debug("Tried to send packet with missing cmd id!");
            return;
        }

        // DO NOT REMOVE (unless we find a way to validate code before sending to client which I don't think we can)
        if (BannedPackets.Contains(packet.CmdId)) return;
        LogPacket("Send", packet.CmdId, packet.Data);
        // Header
        var packetBytes = packet.BuildPacket();

        try
        {
            await SendPacket(packetBytes);
        }
        catch
        {
            // ignore
        }

        await OnPacketSentAsync(packet);
    }

    /// <summary>发送后钩子：4.x 客户端在收到 SetClientPausedScRsp 之后才重绘版本/水印图层。</summary>
    protected virtual Task OnPacketSentAsync(BasePacket packet)
    {
        return Task.CompletedTask;
    }

    protected virtual string? GetLuaUidText()
    {
        return null;
    }

    private static string EscapeLuaString(string text)
    {
        return text.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
    }

    private byte[] BuildLuaHandshakePayload(string base64Script)
    {
        var scriptBytes = Convert.FromBase64String(base64Script);
        var uidText = GetLuaUidText();

        if (string.IsNullOrWhiteSpace(uidText))
        {
            return scriptBytes;
        }

        var script = Encoding.UTF8.GetString(scriptBytes);
        var escapedUid = EscapeLuaString(uidText);

        script = script.Replace(
            "local uidText = \"UID:UNKNOWN\"",
            $"local uidText = \"{escapedUid}\"",
            StringComparison.Ordinal);

        const string marker = "textComponent.text =";
        var markerIndex = script.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex >= 0)
        {
            script = script.Insert(markerIndex, $"uidText = \"{escapedUid}\"\n    ");
        }

        return Encoding.UTF8.GetBytes(script);
    }

    public async Task SendPacket(int cmdId)
    {
        await SendPacket(new BasePacket((ushort)cmdId));
    }

    public static bool TryResolveResponseForRequest(ushort requestOpcode, out int responseOpcode, out string responseName)
    {
        responseOpcode = 0;
        responseName = "";

        var reqName = LogMap.GetValueOrDefault(requestOpcode);
        if (string.IsNullOrWhiteSpace(reqName)) return false;

        // Common naming: XxxCsReq -> XxxScRsp
        var standard = reqName.Replace("Cs", "Sc").Replace("Req", "Rsp");
        if (!string.Equals(standard, reqName, StringComparison.Ordinal) &&
            NameToOpcode.TryGetValue(standard, out responseOpcode))
        {
            responseName = standard;
            return true;
        }

        // Some modules use GetXxxScRsp for responses (e.g. SwitchHandUpdateCsReq -> GetSwitchHandUpdateScRsp).
        if (reqName.EndsWith("CsReq", StringComparison.Ordinal))
        {
            var baseName = reqName[..^"CsReq".Length];
            var getPrefix = "Get" + baseName + "ScRsp";
            if (NameToOpcode.TryGetValue(getPrefix, out responseOpcode))
            {
                responseName = getPrefix;
                return true;
            }
        }

        return false;
    }
}
