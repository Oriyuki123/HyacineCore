using HyacineCore.Server.Proto;
using HyacineCore.Server.Util;
using SqlSugar;

namespace HyacineCore.Server.Database.Challenge;

[SugarTable("Challenge")]
public class ChallengeData : BaseDatabaseDataHelper
{
    [SugarColumn(IsJson = true)] public Dictionary<int, ChallengeHistoryData> History { get; set; } = new();

    [SugarColumn(IsNullable = true)] public string? ChallengeInstance { get; set; }
    [SugarColumn] public string Instance { get; set; } = ""; // placeholder

    [SugarColumn(IsJson = true)] public Dictionary<int, ChallengeGroupReward> TakenRewards { get; set; } = new();
    [SugarColumn(IsJson = true)] public Dictionary<int, ChallengePeakLevelData> PeakLevelDatas { get; set; } = new();

    /// <summary>峰值挑战当前选中的组，0 = 由配置/进度推导（/peak 命令可改）。</summary>
    public int CurrentPeakGroupId { get; set; }

    [SugarColumn(IsJson = true)]
    public Dictionary<int, ChallengePeakBossLevelData> PeakBossLevelDatas { get; set; } = new();

    public void Delete(int challengeId)
    {
        History.Remove(challengeId);
    }
}

public class ChallengePeakLevelData
{
    public int LevelId { get; set; }
    public uint RoundCnt { get; set; }
    public uint PeakStar { get; set; }
    public List<uint> BaseAvatarList { get; set; } = [];
    public List<uint> FinishedTargetList { get; set; } = [];
}

public class ChallengePeakBossLevelData
{
    public int LevelId { get; set; }
    public uint BuffId { get; set; }
    public bool IsHard { get; set; }
    public uint RoundCnt { get; set; }
    public uint PeakStar { get; set; }
    public List<uint> BaseAvatarList { get; set; } = [];
    public List<uint> FinishedTargetList { get; set; } = [];
}

public class ChallengeHistoryData(int uid, int challengeId)
{
    public int OwnerId { get; set; } = uid;

    public int ChallengeId { get; set; } = challengeId;
    public int GroupId { get; set; }
    public int TakenReward { get; set; }
    public int Stars { get; set; }
    public int Score { get; set; }

    public void SetStars(int stars)
    {
        Stars = Math.Max(Stars, stars);
    }

    public int GetTotalStars()
    {
        var total = 0;
        for (var i = 0; i < 3; i++) total += (Stars & (1 << i)) != 0 ? 1 : 0;
        return total;
    }

    public Proto.Challenge ToProto()
    {
        var proto = new Proto.Challenge
        {
            ChallengeId = (uint)ChallengeId,
            TakenReward = (uint)TakenReward,
            ScoreId = (uint)Score,
            Star = (uint)Stars
        };

        return proto;
    }
}

public class ChallengeInstanceData
{
    public Position StartPos { get; set; } = new();
    public Position StartRot { get; set; } = new();
    public int ChallengeId { get; set; } = 0;
    public int CurrentStage { get; set; }
    public int CurrentExtraLineup { get; set; }
    public int Status { get; set; }
    public bool HasAvatarDied { get; set; }

    public int SavedMp { get; set; }
    public int RoundsLeft { get; set; }
    public int Stars { get; set; }
    public int ScoreStage1 { get; set; }
    public int ScoreStage2 { get; set; }
    public List<int> StoryBuffs { get; set; } = [];
    public List<int> BossBuffs { get; set; } = [];
}

public class ChallengeGroupReward(int uid, int groupId)
{
    public int OwnerUid = uid;
    public int GroupId { get; set; } = groupId;
    public long TakenStars { get; set; }

    public bool HasTakenReward(int starCount)
    {
        return (TakenStars & (1L << starCount)) != 0;
    }

    public void SetTakenReward(int starCount)
    {
        TakenStars |= 1L << starCount;
    }

    public ChallengeGroup ToProto()
    {
        var proto = new ChallengeGroup
        {
            GroupId = (uint)GroupId,
            TakenStarsCountReward = (ulong)TakenStars
        };

        return proto;
    }
}