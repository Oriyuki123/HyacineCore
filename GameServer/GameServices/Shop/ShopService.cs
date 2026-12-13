using HyacineCore.Server.Data;
using HyacineCore.Server.Database.Inventory;
using HyacineCore.Server.Enums.Item;
using HyacineCore.Server.Enums.Mission;
using HyacineCore.Server.GameServer.Game.Player;
using HyacineCore.Server.Proto;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.GameServer.Game.Shop;

public class ShopService(PlayerInstance player) : BasePlayerManager(player)
{
    /// <summary>没有堆叠上限的商品的单次购买上限。</summary>
    private const int DefaultMaxBuyCount = 9999;

    public async ValueTask<(Retcode Retcode, List<ItemData> Items)> BuyItem(int shopId, int goodsId, long count)
    {
        GameData.ShopConfigData.TryGetValue(shopId, out var shopConfig);
        if (shopConfig == null) return (Retcode.RetFail, []);
        var goods = shopConfig.Goods.Find(g => g.GoodsID == goodsId);
        if (goods == null) return (Retcode.RetFail, []);
        GameData.ItemConfigData.TryGetValue(goods.ItemID, out var itemConfig);
        if (itemConfig == null) return (Retcode.RetItemConfigNotExist, []);

        var inventory = Player.InventoryManager!;

        // 4.7：先按商品类型算出这一次购买的上限，越界就回对应 retcode，而不是让客户端无限拉数量
        var (maxCount, limitRetcode) = itemConfig.ItemMainType switch
        {
            ItemMainTypeEnum.Equipment => (GameConstants.INVENTORY_MAX_EQUIPMENT - inventory.Data.EquipmentItems.Count,
                Retcode.RetEquipmentExceedLimit),
            ItemMainTypeEnum.Relic => (GameConstants.INVENTORY_MAX_RELIC - inventory.Data.RelicItems.Count,
                Retcode.RetRelicExceedLimit),
            _ => (itemConfig.PileLimit > 0 ? itemConfig.PileLimit : DefaultMaxBuyCount, Retcode.RetFail)
        };

        if (count < 1) return (Retcode.RetFail, []);
        if (count > maxCount) return (limitRetcode, []);

        var costs = goods.CostList.Where(cost => cost.Value != 0)
            .Select(cost => (cost.Key, (long)cost.Value * count));
        if (!await inventory.TryRemoveItems(costs)) return (Retcode.RetItemNotEnough, []);

        var items = new List<ItemData>();
        if (itemConfig.ItemMainType is ItemMainTypeEnum.Equipment or ItemMainTypeEnum.Relic)
        {
            for (var i = 0; i < count; i++)
            {
                var item = await inventory.AddItem(itemConfig.ID, 1, false);
                if (item != null) items.Add(item);
            }
        }
        else
        {
            var item = await inventory.AddItem(itemConfig.ID, (int)count, false);
            if (item != null)
            {
                if (GameData.ItemUseDataData.TryGetValue(item.ItemId, out var useData) && useData.IsAutoUse)
                {
                    var res = await inventory.UseItem(item.ItemId);
                    if (res.returnItems != null) items.AddRange(res.returnItems);
                }
                else
                {
                    items.Add(item);
                }
            }
        }

        if (Player.MissionManager != null)
            await Player.MissionManager.HandleFinishType(MissionFinishTypeEnum.BuyShopGoods, goods);

        return (Retcode.RetSucc, items);
    }
}