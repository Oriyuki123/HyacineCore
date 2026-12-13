using HyacineCore.Server.Database.Inventory;
using HyacineCore.Server.GameServer.Server.Packet.Send.Shop;
using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Recv.Shop;

[Opcode(CmdIds.BuyGoodsCsReq)]
public class HandlerBuyGoodsCsReq : Handler
{
    public override async Task OnHandle(Connection connection, byte[] header, byte[] data)
    {
        var player = connection.Player!;
        var req = BuyGoodsCsReq.Parser.ParseFrom(data);
        var (retcode, items) = req.ShopId > int.MaxValue || req.GoodsId > int.MaxValue
            ? (Retcode.RetFail, new List<ItemData>())
            : await player.ShopService!.BuyItem((int)req.ShopId, (int)req.GoodsId, req.GoodsNum);

        await connection.SendPacket(new PacketBuyGoodsScRsp(req, items, retcode));
    }
}