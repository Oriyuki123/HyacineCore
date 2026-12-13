using HyacineCore.Server.GameServer.Server.Packet.Send.Message;
using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Recv.Message;

// 4.5+ nests the payload: FinishPerformSectionIdCsReq.HBMLBLAJKKL carries the section id and the
// picked bubbles, and the response has to echo that payload back - a bare retcode makes the client
// re-send the request and the player soft-locks.
[Opcode(CmdIds.FinishPerformSectionIdCsReq)]
public class HandlerFinishPerformSectionIdCsReq : Handler
{
    public override async Task OnHandle(Connection connection, byte[] header, byte[] data)
    {
        var req = FinishPerformSectionIdCsReq.Parser.ParseFrom(data);

        var payload = req.HBMLBLAJKKL;
        var sectionId = (int)(payload?.MGPGDLIJKLM ?? 0);

        if (sectionId != 0 && connection.Player!.MessageManager != null)
        {
            if (payload != null)
                foreach (var item in payload.DPPAFBAHEFH)
                    await connection.Player.MessageManager.FinishMessageItem((int)item.ItemId);

            await connection.Player.MessageManager.FinishSection(sectionId);
        }

        await connection.SendPacket(new PacketFinishPerformSectionIdScRsp(payload));
    }
}
