using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Send.Pet;

public class PacketRecallPetScRsp : BasePacket
{
    public PacketRecallPetScRsp() : base(CmdIds.RecallPetScRsp)
    {
        // The official reply to a recall carries an empty cur_pet wrapper.
        var proto = new RecallPetScRsp
        {
            PLKBLNMOOPH = new EHDNPMEKPCA()
        };

        SetData(proto);
    }
}
