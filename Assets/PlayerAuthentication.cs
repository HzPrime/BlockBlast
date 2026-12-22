
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.CloudSave.Models.Data.Player;
using Unity.Services.CloudCode;
using SaveOptions = Unity.Services.CloudSave.Models.Data.Player.SaveOptions;

public class PlayerAuthentication : MonoBehaviour
{
    public static PlayerAuthentication Instance;

    [Header("Authentication")]
    public bool IsReady { get; private set; }
    public string PlayerID { get; private set; }

    [Header("Player Profile")]
    public bool IsProfileLoaded { get; private set; }
    public string PlayerName { get; private set; }
    public string AvatarUrl { get; private set; }
    public string AvatarDataBase64 { get; private set; }

    public event Action OnLoginSuccess;
    public event Action<string> OnLoginFailed;
    public event Action OnProfileLoaded;

    private const string PLAYER_NAME_KEY = "PlayerName";
    private const string AVATAR_URL_KEY = "AvatarUrl";
    private const string AVATAR_DATA_KEY = "AvatarDataBase64";

    private const string UGS_ENVIRONMENT = "development";
    private const string RESERVE_NAME_SCRIPT = "ReservePlayerName";
    private const int MAX_AUTO_NAME_ATTEMPTS = 20;

    private static Task initializationTask;

    [Serializable]
    private class ReservePlayerNameResponse
    {
        public bool success = false;
        public string message = "";
        public string playerName = "";
    }

    private async void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        await InitializeAndLogin();
    }

    private async Task InitializeAndLogin()
    {
        try
        {
            await InitializeServicesSafely();

            if (AuthenticationService.Instance == null)
                throw new Exception("Authentication servisi oluþturulamadý.");

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            PlayerID = AuthenticationService.Instance.PlayerId;
            IsReady = true;

            Debug.Log("Oyuncu giriþi baþarýlý: " + PlayerID);

            try
            {
                await LoadProfileAsync();
            }
            catch (Exception profileError)
            {
                Debug.LogWarning("Profil yüklenemedi: " + profileError.Message);
            }

            OnLoginSuccess?.Invoke();
        }
        catch (Exception e)
        {
            IsReady = false;
            Debug.LogError("Oyuncu giriþi baþarýsýz: " + e);
            OnLoginFailed?.Invoke(e.Message);
        }
    }

    private async Task InitializeServicesSafely()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized)
            return;

        if (initializationTask != null)
        {
            await initializationTask;
            return;
        }

        initializationTask = InitializeServicesInternal();

        try
        {
            await initializationTask;
        }
        finally
        {
            initializationTask = null;
        }
    }

    private async Task InitializeServicesInternal()
    {
        InitializationOptions options = new InitializationOptions();
        options.SetEnvironmentName(UGS_ENVIRONMENT);
        await UnityServices.InitializeAsync(options);
    }

    private async Task<bool> ReservePlayerNameAsync(string playerName)
    {
        if (!IsReady)
            throw new InvalidOperationException("Oyuncu henüz giriþ yapmadý!");

        if (string.IsNullOrWhiteSpace(playerName))
            throw new ArgumentException("Oyuncu adý boþ býrakýlamaz.");

        Dictionary<string, object> arguments =
            new Dictionary<string, object>
            {
                { "playerName", playerName }
            };

        string responseJson =
            await CloudCodeService.Instance.CallEndpointAsync(
                RESERVE_NAME_SCRIPT,
                arguments
            );

        ReservePlayerNameResponse response =
            JsonUtility.FromJson<ReservePlayerNameResponse>(responseJson);

        if (response == null)
            throw new Exception("Sunucudan geçerli isim kontrol cevabý alýnamadý.");

        if (!response.success)
        {
            Debug.LogWarning("Oyuncu adý alýnamadý: " + response.message);
            return false;
        }

        return true;
    }

    private Dictionary<string, object> CreateProfileData()
    {
        return new Dictionary<string, object>
        {
            { PLAYER_NAME_KEY, PlayerName ?? "" },
            { AVATAR_URL_KEY, AvatarUrl ?? "" },
            { AVATAR_DATA_KEY, AvatarDataBase64 ?? "" }
        };
    }

    private async Task SavePublicProfileAsync()
    {
        if (string.IsNullOrWhiteSpace(PlayerName))
            throw new InvalidOperationException("Oyuncu adý boþ.");

        await CloudSaveService.Instance.Data.Player.SaveAsync(
            CreateProfileData(),
            new SaveOptions(new PublicWriteAccessClassOptions())
        );

        Debug.Log("Herkese açýk profil kaydedildi: " + PlayerName);
    }

    public async Task SaveProfileAsync(string playerName, string avatarUrl)
    {
        if (!IsReady)
            throw new InvalidOperationException("Oyuncu henüz giriþ yapmadý!");

        if (string.IsNullOrWhiteSpace(playerName))
            throw new ArgumentException("Oyuncu adý boþ býrakýlamaz.");

        playerName = playerName.Trim();
        avatarUrl = avatarUrl ?? "";

        if (playerName.Length < 3 || playerName.Length > 16)
            throw new ArgumentException("Oyuncu adý 3-16 karakter arasýnda olmalý.");

        string oldName = PlayerName;
        string oldAvatarUrl = AvatarUrl;
        string oldAvatarData = AvatarDataBase64;

        try
        {
            bool nameChanged =
                string.IsNullOrWhiteSpace(oldName) ||
                !string.Equals(
                    oldName,
                    playerName,
                    StringComparison.OrdinalIgnoreCase
                );

            if (nameChanged)
            {
                bool reserved = await ReservePlayerNameAsync(playerName);

                if (!reserved)
                    throw new InvalidOperationException(
                        "Bu oyuncu adý zaten kullanýlýyor."
                    );
            }

            PlayerName = playerName;
            AvatarUrl = avatarUrl;

            if (!string.IsNullOrWhiteSpace(avatarUrl))
                AvatarDataBase64 = "";

            await CloudSaveService.Instance.Data.Player.SaveAsync(
                CreateProfileData()
            );

            await SavePublicProfileAsync();

            IsProfileLoaded = true;
            OnProfileLoaded?.Invoke();

            Debug.Log("Oyuncu profili kaydedildi.");
        }
        catch (Exception e)
        {
            PlayerName = oldName;
            AvatarUrl = oldAvatarUrl;
            AvatarDataBase64 = oldAvatarData;

            Debug.LogError("Profil kaydetme hatasý: " + e);
            throw;
        }
    }

    public async Task SaveAvatarDataAsync(string base64Image)
    {
        if (!IsReady || !IsProfileLoaded)
            throw new InvalidOperationException("Oyuncu profili henüz hazýr deðil.");

        if (string.IsNullOrWhiteSpace(base64Image))
            throw new ArgumentException("Avatar verisi boþ.");

        if (base64Image.Length > 120000)
            throw new ArgumentException(
                "Avatar çok büyük. Fotoðraf daha küçük boyutta hazýrlanmalý."
            );

        string oldAvatarData = AvatarDataBase64;
        string oldAvatarUrl = AvatarUrl;

        try
        {
            AvatarDataBase64 = base64Image;
            AvatarUrl = "";

            await CloudSaveService.Instance.Data.Player.SaveAsync(
                CreateProfileData()
            );

            await SavePublicProfileAsync();

            Debug.Log("Profil fotoðrafý buluta kaydedildi.");
            OnProfileLoaded?.Invoke();
        }
        catch (Exception e)
        {
            AvatarDataBase64 = oldAvatarData;
            AvatarUrl = oldAvatarUrl;

            Debug.LogError("Avatar kaydetme hatasý: " + e);
            throw;
        }
    }

    private async Task CreateAutomaticPlayerNameAsync()
    {
        for (int attempt = 1; attempt <= MAX_AUTO_NAME_ATTEMPTS; attempt++)
        {
            string generatedName =
                "Oyuncu" + UnityEngine.Random.Range(10000, 100000);

            bool reserved = await ReservePlayerNameAsync(generatedName);

            if (!reserved)
                continue;

            PlayerName = generatedName;
            AvatarUrl = "";
            AvatarDataBase64 = "";

            await CloudSaveService.Instance.Data.Player.SaveAsync(
                CreateProfileData()
            );

            await SavePublicProfileAsync();
            return;
        }

        throw new Exception("Otomatik oyuncu adý oluþturulamadý.");
    }

    public async Task LoadProfileAsync()
    {
        if (!IsReady)
        {
            Debug.LogError("Oyuncu henüz giriþ yapmadý!");
            return;
        }

        try
        {
            HashSet<string> keys = new HashSet<string>
            {
                PLAYER_NAME_KEY,
                AVATAR_URL_KEY,
                AVATAR_DATA_KEY
            };

            var playerData =
                await CloudSaveService.Instance.Data.Player.LoadAsync(keys);

            PlayerName = "";
            AvatarUrl = "";
            AvatarDataBase64 = "";

            if (playerData.TryGetValue(PLAYER_NAME_KEY, out var nameItem))
                PlayerName = nameItem.Value.GetAs<string>();

            if (playerData.TryGetValue(AVATAR_URL_KEY, out var urlItem))
                AvatarUrl = urlItem.Value.GetAs<string>();

            if (playerData.TryGetValue(AVATAR_DATA_KEY, out var dataItem))
                AvatarDataBase64 = dataItem.Value.GetAs<string>();

            if (string.IsNullOrWhiteSpace(PlayerName))
                await CreateAutomaticPlayerNameAsync();
            else
                await SavePublicProfileAsync();

            IsProfileLoaded = true;
            OnProfileLoaded?.Invoke();

            Debug.Log("Profil yüklendi: " + PlayerName);
        }
        catch (Exception e)
        {
            IsProfileLoaded = false;
            Debug.LogError("Profil yükleme hatasý: " + e);
            throw;
        }
    }
}
