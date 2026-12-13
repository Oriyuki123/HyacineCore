using HyacineCore.Server.Data;
using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Send.Player;

public class PacketGetVideoVersionKeyScRsp : BasePacket
{
    public PacketGetVideoVersionKeyScRsp() : base(CmdIds.GetVideoVersionKeyScRsp)
    {
        var proto = new GetVideoVersionKeyScRsp
        {
            ActivityVideoKeyInfoList =
            {
                GameData.VideoKeysConfig.ActivityVideoKeyData.Select(activity => new VideoKeyInfo
                {
                    Id = (uint)activity.Id,
                    HHCAKADKHAN = activity.VideoKey
                })
            },
            VideoKeyInfoList =
            {
                GameData.VideoKeysConfig.VideoKeyInfoData.Select(video => new VideoKeyInfo
                {
                    Id = (uint)video.Id,
                    HHCAKADKHAN = video.VideoKey
                })
            }
        };

        SetData(proto);
    }
}