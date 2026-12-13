using HyacineCore.Server.Data;
using HyacineCore.Server.Database;
using HyacineCore.Server.Internationalization;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.Command.Command.Cmd;

/// <summary>
///     Forces the next pulls of a banner to be specific items.
///     <c>/gachaitem 2001 1102 3</c> → the next 3 items from banner 2001 are avatar 1102.
///     Queue is stored per account, so it survives a relog (until consumed).
/// </summary>
[CommandInfo("gachaitem", "Game.Command.Gachaitem.Desc",
    "/gachaitem <bannerId|any> <itemId> [count] | /gachaitem list | /gachaitem clear",
    permission: "command.gachaitem")]
public class CommandGachaitem : ICommand
{
    [CommandMethod("list")]
    public async ValueTask List(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        var forced = player.GachaManager!.GachaData.ForcedGachaItems;
        if (forced.Count == 0)
        {
            await arg.SendMsg("No forced gacha items queued.");
            return;
        }

        foreach (var (bannerId, items) in forced)
            await arg.SendMsg($"Banner {bannerId}: {string.Join(", ", items)}");
    }

    [CommandMethod("clear")]
    public async ValueTask Clear(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        player.GachaManager!.GachaData.ForcedGachaItems.Clear();
        DatabaseHelper.ToSaveUidList.SafeAdd(player.Uid);
        await arg.SendMsg("Forced gacha queue cleared.");
    }

    [CommandDefault]
    public async ValueTask Default(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        var tokens = arg.Raw.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 2 || !int.TryParse(tokens[0], out var bannerId) ||
            !int.TryParse(tokens[1], out var itemId))
        {
            await arg.SendMsg("Usage: /gachaitem <bannerId> <itemId> [count]\n" +
                             "       /gachaitem list | /gachaitem clear");
            return;
        }

        var count = 1;
        if (tokens.Length >= 3 && (!int.TryParse(tokens[2], out count) || count < 1 || count > 10))
        {
            await arg.SendMsg("Count must be between 1 and 10 (one pull gives at most 10 items).");
            return;
        }

        if (!GameData.ItemConfigData.ContainsKey(itemId))
        {
            await arg.SendMsg($"Item {itemId} does not exist in ItemConfig.");
            return;
        }

        if (GameData.BannersConfig.Banners.All(x => x.GachaId != bannerId))
        {
            var banners = string.Join(", ", GameData.BannersConfig.Banners.Select(x => x.GachaId).Distinct().Take(20));
            await arg.SendMsg($"Banner {bannerId} does not exist. Available: {banners}");
            return;
        }

        var queueMap = player.GachaManager!.GachaData.ForcedGachaItems;
        if (!queueMap.TryGetValue(bannerId, out var queue))
        {
            queue = [];
            queueMap[bannerId] = queue;
        }

        for (var i = 0; i < count; i++) queue.Add(itemId);
        DatabaseHelper.ToSaveUidList.SafeAdd(player.Uid);

        await arg.SendMsg($"Next {count} item(s) from banner {bannerId} will be {itemId} " +
                          $"(queued: {queue.Count}).");
    }
}