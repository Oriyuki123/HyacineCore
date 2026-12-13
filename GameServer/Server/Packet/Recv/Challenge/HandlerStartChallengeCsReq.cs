using HyacineCore.Server.Kcp;
using HyacineCore.Server.Proto;

namespace HyacineCore.Server.GameServer.Server.Packet.Recv.Challenge;

[Opcode(CmdIds.StartChallengeCsReq)]
public class HandlerStartChallengeCsReq : Handler
{
    public override async Task OnHandle(Connection connection, byte[] header, byte[] data)
    {
        var req = StartChallengeCsReq.Parser.ParseFrom(data);

        ChallengeStoryBuffInfo? storyBuffInfo = null;
        if (req.StageInfo is { StoryInfo: not null })
            storyBuffInfo = req.StageInfo.StoryInfo;

        ChallengeBossBuffInfo? bossBuffInfo = null;
        if (req.StageInfo != null && req.StageInfo.BossInfo != null) bossBuffInfo = req.StageInfo.BossInfo;

        // 4.7: the client sends the two lineups as repeated AvatarIdentifier (avatar_lineup_first/second).
        // The flat first_lineup/second_lineup lists are only kept as a fallback for older clients.
        var firstLineup = req.AvatarLineupFirst.Count > 0
            ? req.AvatarLineupFirst.Select(x => (int)x.Id).Where(x => x > 0).ToList()
            : req.FirstLineup.Select(x => (int)x).ToList();
        var secondLineup = req.AvatarLineupSecond.Count > 0
            ? req.AvatarLineupSecond.Select(x => (int)x.Id).Where(x => x > 0).ToList()
            : req.SecondLineup.Select(x => (int)x).ToList();

        if (firstLineup.Count > 0)
            connection.Player!.LineupManager!.SetExtraLineup(ExtraLineupType.LineupChallenge, firstLineup);

        if (secondLineup.Count > 0)
            connection.Player!.LineupManager!.SetExtraLineup(ExtraLineupType.LineupChallenge2, secondLineup);

        await connection.Player!.ChallengeManager!.StartChallenge((int)req.ChallengeId, storyBuffInfo, bossBuffInfo);
    }
}
