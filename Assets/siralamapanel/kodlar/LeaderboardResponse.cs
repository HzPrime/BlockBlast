
using System;

[Serializable]
public class LeaderboardResponse
{
    public bool success;
    public LeaderboardEntry myEntry;
    public LeaderboardEntry[] results;
}

[Serializable]
public class LeaderboardEntry
{
    public string playerId;
    public string playerName;
    public string avatarUrl;
    public int rank;
    public int score;
}
