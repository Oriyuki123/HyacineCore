using System.Text;
using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;
using Google.Protobuf;

namespace HyacineCore.Server.GameServer.Server.Packet.Send.ClientLua;

/// <summary>
///     Pushes a Lua chunk for the client to execute. Every push bumps the version counter, so the client
///     accepts repeated pushes instead of deduplicating them (the old fixed "81" made re-pushes a no-op).
/// </summary>
public class PacketClientDownloadDataScNotify : BasePacket
{
    private static long VersionCounter = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public PacketClientDownloadDataScNotify(byte[] lua) : base(CmdIds.ClientDownloadDataScNotify)
    {
        var downloadData = new ClientDownloadData
        {
            Data = ByteString.CopyFrom(lua),
            Version = unchecked((uint)Interlocked.Increment(ref VersionCounter)),
            Time = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        SetData(new ClientDownloadDataScNotify { DownloadData = downloadData });
    }

    public PacketClientDownloadDataScNotify(string lua) : this(Encoding.UTF8.GetBytes(lua))
    {
    }
}