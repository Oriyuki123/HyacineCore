using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Send.Pet;

public class PacketSummonPetScRsp : BasePacket
{
    public PacketSummonPetScRsp(int curPetId, uint newPetId) : base(CmdIds.SummonPetScRsp)
    {
        // 4.7 folds cur_pet_id/select_pet_id into a single cur_pet wrapper.
        var proto = new SummonPetScRsp
        {
            PLKBLNMOOPH = new EHDNPMEKPCA
            {
                ODNGMIJLKKA = newPetId
            }
        };

        SetData(proto);
    }
}
