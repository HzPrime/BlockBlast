
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Services.CloudCode;

public class LeaderboardManager : MonoBehaviour
{
    [Header("Leaderboard Tabs")]
    public Button DailyButton;
    public Button WeeklyButton;
    public Button MonthlyButton;
    public Button AllTimeButton;

    [Header("Leaderboard UI")]
    public Transform MyPlayerContent;
    public Transform Content;
    public GameObject LeaderboardItemPrefab;
    public TMP_Text MyRankText;

    [Header("Default Avatar")]
    public Sprite DefaultAvatar;

    [Header("Bot Avatars - 5 Existing Sprites")]
    public Sprite[] BotAvatars = new Sprite[5];

    private const string GET_SCORES_SCRIPT = "GetLeaderboardScores";
    private const int MAX_OTHER_PLAYERS = 2;
    private const int MIN_OTHER_ROWS = 2;

    private string currentLeaderboardId = "daily";
    private int requestVersion;

    private readonly Dictionary<string, string> leaderboardNames =
        new Dictionary<string, string>
        {
            { "daily", "Günlük" },
            { "weekly", "Haftalýk" },
            { "monthly", "Aylýk" },
            { "all_time", "Tüm Zamanlar" }
        };

    [Serializable]
    private class LeaderboardResponse
    {
        public bool success;
        public string leaderboardId;
        public int total;
        public LeaderboardEntry myEntry;
        public LeaderboardEntry[] results;
    }

    [Serializable]
    private class LeaderboardEntry
    {
        public string playerId;
        public string playerName;
        public string avatarUrl;
        public string avatarDataBase64;
        public int avatarIndex;
        public int rank;
        public int score;
        public bool isBot;
    }

    private void Start()
    {
        if (MyRankText != null)
            MyRankText.gameObject.SetActive(false);

        if (DailyButton != null)
            DailyButton.onClick.AddListener(ShowDaily);

        if (WeeklyButton != null)
            WeeklyButton.onClick.AddListener(ShowWeekly);

        if (MonthlyButton != null)
            MonthlyButton.onClick.AddListener(ShowMonthly);

        if (AllTimeButton != null)
            AllTimeButton.onClick.AddListener(ShowAllTime);

        CheckBotAvatars();
    }

    private void CheckBotAvatars()
    {
        if (BotAvatars == null || BotAvatars.Length < 5)
        {
            Debug.LogWarning("BotAvatars dizisinde 5 avatar olmalý.");
            return;
        }

        for (int i = 0; i < 5; i++)
        {
            if (BotAvatars[i] == null)
                Debug.LogWarning("Bot avatar " + (i + 1) + " atanmamýþ.");
        }
    }

    public void ShowDaily()
    {
        _ = LoadLeaderboard("daily");
    }

    public void ShowWeekly()
    {
        _ = LoadLeaderboard("weekly");
    }

    public void ShowMonthly()
    {
        _ = LoadLeaderboard("monthly");
    }

    public void ShowAllTime()
    {
        _ = LoadLeaderboard("all_time");
    }

    private async Task<bool> WaitForPlayerAuthentication()
    {
        float startTime = Time.realtimeSinceStartup;
        const float timeout = 20f;

        while (Time.realtimeSinceStartup - startTime < timeout)
        {
            if (
                PlayerAuthentication.Instance != null &&
                PlayerAuthentication.Instance.IsReady &&
                PlayerAuthentication.Instance.IsProfileLoaded
            )
            {
                return true;
            }

            await Task.Yield();
        }

        return false;
    }

    private async Task LoadLeaderboard(string leaderboardId)
    {
        if (
            MyPlayerContent == null ||
            Content == null ||
            LeaderboardItemPrefab == null
        )
        {
            Debug.LogError("LeaderboardManager Inspector referanslarý eksik!");
            return;
        }

        if (!leaderboardNames.ContainsKey(leaderboardId))
        {
            Debug.LogError("Geçersiz liderlik tablosu: " + leaderboardId);
            return;
        }

        currentLeaderboardId = leaderboardId;
        int thisRequestVersion = ++requestVersion;

        if (MyRankText != null)
            MyRankText.gameObject.SetActive(false);

        bool authenticated = await WaitForPlayerAuthentication();

        if (thisRequestVersion != requestVersion)
            return;

        if (!authenticated)
        {
            Debug.LogWarning("Oyuncu giriþi veya profil yüklemesi tamamlanmadý.");
            return;
        }

        try
        {
            Dictionary<string, object> arguments =
                new Dictionary<string, object>
                {
                    { "leaderboardId", leaderboardId }
                };

            string responseJson =
                await CloudCodeService.Instance.CallEndpointAsync(
                    GET_SCORES_SCRIPT,
                    arguments
                );

            if (thisRequestVersion != requestVersion)
                return;

            LeaderboardResponse response =
                JsonUtility.FromJson<LeaderboardResponse>(responseJson);

            if (response == null || !response.success)
                throw new Exception("Liderlik tablosu sunucu cevabý geçersiz.");

            DisplayLeaderboard(response, thisRequestVersion);
        }
        catch (Exception e)
        {
            if (thisRequestVersion != requestVersion)
                return;

            Debug.LogError("Liderlik tablosu yüklenemedi: " + e.Message);
        }
    }

    private LeaderboardItem GetOrCreateItem(Transform parent, int index)
    {
        if (parent == null)
            return null;

        while (parent.childCount <= index)
        {
            GameObject newObject = Instantiate(LeaderboardItemPrefab, parent);

            if (newObject.GetComponent<LeaderboardItem>() == null)
            {
                Debug.LogError(
                    "LeaderboardItemPrefab üzerinde LeaderboardItem scripti yok!"
                );

                Destroy(newObject);
                return null;
            }
        }

        Transform child = parent.GetChild(index);
        LeaderboardItem item = child.GetComponent<LeaderboardItem>();

        if (item == null)
        {
            Debug.LogError(
                parent.name + " içindeki " + child.name +
                " nesnesinde LeaderboardItem scripti yok!"
            );

            return null;
        }

        child.gameObject.SetActive(true);
        return item;
    }

    private Sprite GetBotAvatar(int avatarIndex)
    {
        if (BotAvatars == null || BotAvatars.Length < 5)
            return DefaultAvatar;

        if (avatarIndex < 0 || avatarIndex >= BotAvatars.Length)
            return DefaultAvatar;

        return BotAvatars[avatarIndex] != null
            ? BotAvatars[avatarIndex]
            : DefaultAvatar;
    }

    private void SetEmptyItem(LeaderboardItem item)
    {
        if (item == null)
            return;

        item.SetData(0, "-", 0, "", "", DefaultAvatar);
    }

    private void SetPlayerItem(
        LeaderboardItem item,
        LeaderboardEntry entry,
        bool isMyPlayer
    )
    {
        if (item == null)
            return;

        PlayerAuthentication authentication = PlayerAuthentication.Instance;

        string playerName = "";
        string avatarUrl = "";
        string avatarData = "";

        int score = entry != null ? entry.score : 0;
        int rank = entry != null && entry.rank > 0 ? entry.rank : 0;

        Sprite fallbackAvatar = DefaultAvatar;

        if (isMyPlayer)
        {
            if (authentication != null)
            {
                playerName = authentication.PlayerName;
                avatarUrl = authentication.AvatarUrl;
                avatarData = authentication.AvatarDataBase64;
            }
        }
        else if (entry != null)
        {
            playerName = entry.playerName;
            avatarUrl = entry.avatarUrl;
            avatarData = entry.avatarDataBase64;

            if (entry.isBot)
            {
                fallbackAvatar = GetBotAvatar(entry.avatarIndex);
                avatarUrl = "";
                avatarData = "";
            }
        }

        if (string.IsNullOrWhiteSpace(playerName))
            playerName = "-";

        item.SetData(
            rank,
            playerName,
            score,
            avatarUrl,
            avatarData,
            fallbackAvatar
        );
    }

    private void DisplayLeaderboard(
        LeaderboardResponse response,
        int thisRequestVersion
    )
    {
        if (thisRequestVersion != requestVersion)
            return;

        LeaderboardItem myPlayerItem = GetOrCreateItem(MyPlayerContent, 0);

        if (myPlayerItem != null)
            SetPlayerItem(myPlayerItem, response.myEntry, true);

        string currentPlayerId =
            PlayerAuthentication.Instance != null
                ? PlayerAuthentication.Instance.PlayerID
                : "";

        List<LeaderboardEntry> otherPlayers =
            new List<LeaderboardEntry>();

        if (response.results != null)
        {
            foreach (LeaderboardEntry entry in response.results)
            {
                if (entry == null)
                    continue;

                if (
                    !string.IsNullOrEmpty(currentPlayerId) &&
                    entry.playerId == currentPlayerId
                )
                {
                    continue;
                }

                otherPlayers.Add(entry);
            }
        }

        otherPlayers.Sort((a, b) =>
        {
            if (a.rank > 0 && b.rank > 0)
                return a.rank.CompareTo(b.rank);

            if (a.rank > 0)
                return -1;

            if (b.rank > 0)
                return 1;

            return b.score.CompareTo(a.score);
        });

        if (otherPlayers.Count > MAX_OTHER_PLAYERS)
        {
            otherPlayers.RemoveRange(
                MAX_OTHER_PLAYERS,
                otherPlayers.Count - MAX_OTHER_PLAYERS
            );
        }

        int requiredRows = Mathf.Max(MIN_OTHER_ROWS, otherPlayers.Count);

        for (int i = 0; i < requiredRows; i++)
        {
            if (thisRequestVersion != requestVersion)
                return;

            LeaderboardItem item = GetOrCreateItem(Content, i);

            if (item == null)
                continue;

            if (i < otherPlayers.Count)
                SetPlayerItem(item, otherPlayers[i], false);
            else
                SetEmptyItem(item);
        }

        for (int i = requiredRows; i < Content.childCount; i++)
            Content.GetChild(i).gameObject.SetActive(false);

        Debug.Log(
            leaderboardNames[currentLeaderboardId] +
            " yüklendi. Diðer oyuncular: " + otherPlayers.Count
        );
    }

    private void OnDestroy()
    {
        requestVersion++;

        if (DailyButton != null)
            DailyButton.onClick.RemoveListener(ShowDaily);

        if (WeeklyButton != null)
            WeeklyButton.onClick.RemoveListener(ShowWeekly);

        if (MonthlyButton != null)
            MonthlyButton.onClick.RemoveListener(ShowMonthly);

        if (AllTimeButton != null)
            AllTimeButton.onClick.RemoveListener(ShowAllTime);
    }
}
