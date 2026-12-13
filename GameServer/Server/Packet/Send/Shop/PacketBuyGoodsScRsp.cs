using HyacineCore.Server.Database.Inventory;
using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Send.Shop;

public class PacketBuyGoodsScRsp : BasePacket
{
    public PacketBuyGoodsScRsp(BuyGoodsCsReq req, List<ItemData> items,
        Retcode retcode = Retcode.RetSucc) : base(CmdIds.BuyGoodsScRsp)
    {
        var proto = new BuyGoodsScRsp
        {
            Retcode = (uint)retcode,
            ShopId = req.ShopId,
            GoodsBuyTimes = req.GoodsNum,
            GoodsId = req.GoodsId,
            ReturnItemList = new ItemList
            {
                ItemList_ = { items.Select(item => item.ToProto()) }
            }
        };

        SetData(proto);
    }
}