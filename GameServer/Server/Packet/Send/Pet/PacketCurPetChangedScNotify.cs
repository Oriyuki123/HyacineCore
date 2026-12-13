using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Send.Pet;

public class PacketCurPetChangedScNotify : BasePacket
{
    // 4.7 removed CurPetChangedScNotify; the current pet now rides on PetDataChangeScNotify's
    // cur_pet branch (CBHJJCBDJHA.GJALNEHICDE).
    public PacketCurPetChangedScNotify(uint newPetId) : base(CmdIds.PetDataChangeScNotify)
    {
        var proto = new PetDataChangeScNotify();
        proto.DGNGMJMPFGK.Add(new CBHJJCBDJHA
        {
            GJALNEHICDE = new EHDNPMEKPCA
            {
                ODNGMIJLKKA = newPetId
            }
        });

        SetData(proto);
    }
}
