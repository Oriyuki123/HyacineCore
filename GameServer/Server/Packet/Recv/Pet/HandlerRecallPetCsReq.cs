using HyacineCore.Server.GameServer.Server.Packet.Send.Pet;
using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Recv.Pet;

[Opcode(CmdIds.RecallPetCsReq)]
public class HandlerRecallPetCsReq : Handler
{
    public override async Task OnHandle(Connection connection, byte[] header, byte[] data)
    {
        // 4.7: the request is empty - the pet to recall is the one the server already tracks.
        connection.Player!.Data.Pet = 0;

        await connection.SendPacket(new PacketRecallPetScRsp());
    }
}
