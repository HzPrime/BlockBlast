
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;

public class PlayerProfileUI : MonoBehaviour
{
    [Header("Player Name")]
    public Button playerNameButton;
    public TMP_Text playerNameText;

    [Header("Name Editing - Same Panel")]
    public InputField usernameInput;
    public Button saveNameButton;
    public TMP_Text nameStatusText;

    [Header("Player Name Position")]
    public float playerNameY = 276f;
    public float playerNameWidthPadding = 12f;

    [Header("Player Avatar")]
    public Button avatarButton;
    public Image playerAvatarImage;

    [Header("Avatar Selection Panel")]
    public GameObject avatarSelectionPanel;
    public Image avatarPreviewImage;

    [Header("Additional Avatar Displays")]
    [Tooltip("PlayerPanel, sýralama görselleri ve diðer avatar Image nesneleri.")]
    public Image[] additionalAvatarImages;

    [Header("Preset Avatar Buttons")]
    public Button avatar1Button;
    public Button avatar2Button;
    public Button avatar3Button;
    public Button avatar4Button;
    public Button avatar5Button;

    [Header("Avatar Panel Buttons")]
    public Button addAvatarButton;
    public Button closeAvatarButton;

    private PlayerAuthentication authentication;

    private bool isSubscribed;
    private bool isSaving;

    private Texture2D selectedAvatarTexture;
    private Sprite selectedAvatarSprite;

    private readonly HashSet<Image> avatarDisplays =
        new HashSet<Image>();

    private const int MAX_AVATAR_SIZE = 1024;

    private const string AVATAR_TYPE_KEY = "SelectedAvatarType";
    private const string PRESET_AVATAR_KEY = "SelectedPresetAvatar";
    private const string AVATAR_FILE_NAME = "player_avatar.png";

    private string AvatarFilePath
    {
        get
        {
            return Path.Combine(
                Application.persistentDataPath,
                AVATAR_FILE_NAME
            );
        }
    }

    private void Start()
    {
        if (avatarSelectionPanel != null)
            avatarSelectionPanel.SetActive(false);

        if (usernameInput != null)
            usernameInput.characterLimit = 16;

        RegisterAvatarDisplay(playerAvatarImage);
        RegisterAvatarDisplay(avatarPreviewImage);

        if (additionalAvatarImages != null)
        {
            foreach (Image avatarImage in additionalAvatarImages)
                RegisterAvatarDisplay(avatarImage);
        }

        if (playerNameButton != null)
            playerNameButton.onClick.AddListener(OpenProfilePanel);

        if (avatarButton != null)
            avatarButton.onClick.AddListener(OpenProfilePanel);

        if (saveNameButton != null)
            saveNameButton.onClick.AddListener(SavePlayerName);

        if (avatar1Button != null)
            avatar1Button.onClick.AddListener(SelectAvatar1);

        if (avatar2Button != null)
            avatar2Button.onClick.AddListener(SelectAvatar2);

        if (avatar3Button != null)
            avatar3Button.onClick.AddListener(SelectAvatar3);

        if (avatar4Button != null)
            avatar4Button.onClick.AddListener(SelectAvatar4);

        if (avatar5Button != null)
            avatar5Button.onClick.AddListener(SelectAvatar5);

        if (addAvatarButton != null)
            addAvatarButton.onClick.AddListener(OpenGallery);

        if (closeAvatarButton != null)
            closeAvatarButton.onClick.AddListener(CloseProfilePanel);

        RestoreSavedAvatar();
        UpdateAvatarPreview();

        InitializeProfileUI();
    }

    private async void InitializeProfileUI()
    {
        while (PlayerAuthentication.Instance == null)
        {
            if (this == null || !gameObject.activeInHierarchy)
                return;

            await Task.Yield();
        }

        authentication = PlayerAuthentication.Instance;

        authentication.OnProfileLoaded += UpdatePlayerName;
        isSubscribed = true;

        while (!authentication.IsProfileLoaded)
        {
            if (this == null || !gameObject.activeInHierarchy)
                return;

            await Task.Yield();
        }

        UpdatePlayerName();

        Debug.Log("Oyuncu profil arayüzü hazýr!");
    }

    // --------------------------------------------------
    // PROFILE PANEL
    // --------------------------------------------------

    private void OpenProfilePanel()
    {
        if (avatarSelectionPanel != null)
            avatarSelectionPanel.SetActive(true);

        if (authentication != null &&
            authentication.IsProfileLoaded &&
            usernameInput != null)
        {
            usernameInput.text = authentication.PlayerName;
        }

        ShowStatus("");
        UpdateAvatarPreview();
    }

    private void CloseProfilePanel()
    {
        if (avatarSelectionPanel != null)
            avatarSelectionPanel.SetActive(false);
    }

    // --------------------------------------------------
    // PLAYER NAME
    // --------------------------------------------------

    private async void SavePlayerName()
    {
        if (isSaving)
            return;

        if (authentication == null || !authentication.IsReady)
        {
            ShowStatus("Oyuncu giriþi tamamlanmadý!");
            return;
        }

        if (!authentication.IsProfileLoaded)
        {
            ShowStatus("Profil henüz yüklenmedi!");
            return;
        }

        if (usernameInput == null)
        {
            ShowStatus("Ýsim giriþ alaný bulunamadý!");
            return;
        }

        string newName = usernameInput.text.Trim();

        if (newName.Length < 3)
        {
            ShowStatus("Oyuncu adý en az 3 karakter olmalý!");
            return;
        }

        if (newName.Length > 16)
        {
            ShowStatus("Oyuncu adý en fazla 16 karakter olabilir!");
            return;
        }

        isSaving = true;

        if (saveNameButton != null)
            saveNameButton.interactable = false;

        ShowStatus("Ýsim kontrol ediliyor...");

        try
        {
            await authentication.SaveProfileAsync(
                newName,
                authentication.AvatarUrl
            );

            UpdatePlayerName();

            ShowStatus("Oyuncu adýn baþarýyla deðiþtirildi!");

            Debug.Log(
                "Yeni oyuncu adý: " + authentication.PlayerName
            );

            // Bilerek paneli kapatmýyoruz.
            // Kullanýcý ayný panelden avatarýný da deðiþtirebilir.
        }
        catch (Exception e)
        {
            ShowStatus(e.Message);

            Debug.LogError(
                "Ýsim deðiþtirme hatasý: " + e
            );
        }
        finally
        {
            isSaving = false;

            if (saveNameButton != null)
                saveNameButton.interactable = true;
        }
    }

    private void UpdatePlayerName()
    {
        if (authentication == null)
            return;

        if (playerNameText != null)
        {
            playerNameText.text = authentication.PlayerName;

            CenterPlayerName();
        }

        if (usernameInput != null && !isSaving)
            usernameInput.text = authentication.PlayerName;
    }

    private void CenterPlayerName()
    {
        if (playerNameText == null)
            return;

        RectTransform rect = playerNameText.rectTransform;

        playerNameText.alignment = TextAlignmentOptions.Center;

        Vector2 anchorMin = rect.anchorMin;
        Vector2 anchorMax = rect.anchorMax;
        Vector2 pivot = rect.pivot;

        anchorMin.x = 0.5f;
        anchorMax.x = 0.5f;
        pivot.x = 0.5f;

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;

        playerNameText.ForceMeshUpdate();

        float preferredWidth = playerNameText.preferredWidth;

        rect.sizeDelta = new Vector2(
            Mathf.Max(80f, preferredWidth + playerNameWidthPadding),
            rect.sizeDelta.y
        );

        rect.anchoredPosition = new Vector2(
            0f,
            playerNameY
        );
    }

    private void ShowStatus(string message)
    {
        if (nameStatusText != null)
            nameStatusText.text = message;
    }

    // --------------------------------------------------
    // AVATAR DISPLAY REGISTRATION
    // --------------------------------------------------

    public void RegisterAvatarDisplay(Image avatarImage)
    {
        if (avatarImage == null)
            return;

        avatarDisplays.Add(avatarImage);

        Sprite currentSprite = GetCurrentAvatarSprite();

        if (currentSprite != null)
        {
            avatarImage.sprite = currentSprite;
            avatarImage.color = Color.white;
            avatarImage.preserveAspect = true;
        }
    }

    public void UnregisterAvatarDisplay(Image avatarImage)
    {
        if (avatarImage == null)
            return;

        avatarDisplays.Remove(avatarImage);
    }

    public Sprite GetCurrentAvatarSprite()
    {
        if (playerAvatarImage != null &&
            playerAvatarImage.sprite != null)
        {
            return playerAvatarImage.sprite;
        }

        if (avatarPreviewImage != null &&
            avatarPreviewImage.sprite != null)
        {
            return avatarPreviewImage.sprite;
        }

        return null;
    }

    private void UpdateAllAvatarDisplays(Sprite newSprite)
    {
        if (newSprite == null)
            return;

        List<Image> invalidImages = new List<Image>();

        foreach (Image avatarImage in avatarDisplays)
        {
            if (avatarImage == null)
            {
                invalidImages.Add(avatarImage);
                continue;
            }

            avatarImage.sprite = newSprite;
            avatarImage.color = Color.white;
            avatarImage.preserveAspect = true;
        }

        foreach (Image invalidImage in invalidImages)
            avatarDisplays.Remove(invalidImage);
    }

    private void UpdateAvatarPreview()
    {
        Sprite currentSprite = GetCurrentAvatarSprite();

        if (currentSprite != null)
            UpdateAllAvatarDisplays(currentSprite);
    }

    // --------------------------------------------------
    // PRESET AVATARS
    // --------------------------------------------------

    private void SelectAvatar1()
    {
        SelectPresetAvatar(avatar1Button);
    }

    private void SelectAvatar2()
    {
        SelectPresetAvatar(avatar2Button);
    }

    private void SelectAvatar3()
    {
        SelectPresetAvatar(avatar3Button);
    }

    private void SelectAvatar4()
    {
        SelectPresetAvatar(avatar4Button);
    }

    private void SelectAvatar5()
    {
        SelectPresetAvatar(avatar5Button);
    }

    private void SelectPresetAvatar(Button presetButton)
    {
        if (presetButton == null)
            return;

        Image avatarImage = presetButton.targetGraphic as Image;

        if (avatarImage == null)
            avatarImage = presetButton.GetComponent<Image>();

        if (avatarImage == null)
            avatarImage = presetButton.GetComponentInChildren<Image>(true);

        if (avatarImage == null || avatarImage.sprite == null)
        {
            Debug.LogError(
                presetButton.name +
                " üzerinde kullanýlabilir bir Image veya Sprite bulunamadý!"
            );

            return;
        }

        ApplyAvatar(avatarImage.sprite, null);

        PlayerPrefs.SetString(AVATAR_TYPE_KEY, "Preset");
        PlayerPrefs.SetString(PRESET_AVATAR_KEY, presetButton.name);
        PlayerPrefs.Save();

        Debug.Log(
            "Hazýr avatar seçildi: " + presetButton.name
        );
    }

    // --------------------------------------------------
    // GALLERY
    // --------------------------------------------------

    private void OpenGallery()
    {
#if UNITY_EDITOR

        string path = UnityEditor.EditorUtility.OpenFilePanelWithFilters(
            "Profil fotoðrafý seç",
            "",
            new string[]
            {
                "Resim Dosyalarý",
                "png,jpg,jpeg",
                "Tüm Dosyalar",
                "*"
            }
        );

        if (!string.IsNullOrEmpty(path))
            LoadAvatarFromPath(path);

#else

        NativeGallery.GetImageFromGallery((path) =>
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.Log("Fotoðraf seçimi iptal edildi.");
                return;
            }

            LoadAvatarFromPath(path);

        }, "Profil fotoðrafý seç", "image/*");

#endif
    }

    private void LoadAvatarFromPath(string path)
    {
        try
        {
            byte[] imageBytes = File.ReadAllBytes(path);

            Texture2D texture = CreateSquareAvatarTexture(imageBytes);

            if (texture == null)
            {
                Debug.LogError("Fotoðraf yüklenemedi!");
                return;
            }

            Sprite newSprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f
            );

            ApplyAvatar(newSprite, texture);

            SaveCustomAvatarLocally();

            Debug.Log("Profil fotoðrafý baþarýyla seçildi!");
        }
        catch (Exception e)
        {
            Debug.LogError("Fotoðraf seçme hatasý: " + e);
        }
    }

    // --------------------------------------------------
    // IMAGE PROCESSING
    // --------------------------------------------------

    private Texture2D CreateSquareAvatarTexture(byte[] imageBytes)
    {
        Texture2D original = new Texture2D(
            2,
            2,
            TextureFormat.RGBA32,
            false
        );

        if (!original.LoadImage(imageBytes))
        {
            Destroy(original);
            return null;
        }

        Texture2D resized = ResizeTexture(original);

        if (resized != original)
            Destroy(original);

        int size = Mathf.Min(
            resized.width,
            resized.height
        );

        int startX = (resized.width - size) / 2;
        int startY = (resized.height - size) / 2;

        Color[] pixels = resized.GetPixels(
            startX,
            startY,
            size,
            size
        );

        Texture2D squareTexture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        squareTexture.SetPixels(pixels);
        squareTexture.Apply();

        Destroy(resized);

        return squareTexture;
    }

    private Texture2D ResizeTexture(Texture2D original)
    {
        int largestSide = Mathf.Max(
            original.width,
            original.height
        );

        if (largestSide <= MAX_AVATAR_SIZE)
            return original;

        float scale = (float)MAX_AVATAR_SIZE / largestSide;

        int newWidth = Mathf.Max(
            1,
            Mathf.RoundToInt(original.width * scale)
        );

        int newHeight = Mathf.Max(
            1,
            Mathf.RoundToInt(original.height * scale)
        );

        RenderTexture renderTexture = RenderTexture.GetTemporary(
            newWidth,
            newHeight,
            0,
            RenderTextureFormat.ARGB32
        );

        RenderTexture previous = RenderTexture.active;

        Graphics.Blit(original, renderTexture);

        RenderTexture.active = renderTexture;

        Texture2D resized = new Texture2D(
            newWidth,
            newHeight,
            TextureFormat.RGBA32,
            false
        );

        resized.ReadPixels(
            new Rect(0, 0, newWidth, newHeight),
            0,
            0
        );

        resized.Apply();

        RenderTexture.active = previous;

        RenderTexture.ReleaseTemporary(renderTexture);

        return resized;
    }

    // --------------------------------------------------
    // APPLY AVATAR
    // --------------------------------------------------

    private void ApplyAvatar(Sprite newSprite, Texture2D newTexture)
    {
        if (newSprite == null)
            return;

        if (selectedAvatarSprite != null)
            Destroy(selectedAvatarSprite);

        if (selectedAvatarTexture != null)
            Destroy(selectedAvatarTexture);

        selectedAvatarSprite = newTexture != null ? newSprite : null;
        selectedAvatarTexture = newTexture;

        UpdateAllAvatarDisplays(newSprite);
    }

    // --------------------------------------------------
    // LOCAL AVATAR SAVE
    // --------------------------------------------------

    private void SaveCustomAvatarLocally()
    {
        if (selectedAvatarTexture == null)
            return;

        try
        {
            byte[] imageBytes = selectedAvatarTexture.EncodeToPNG();

            File.WriteAllBytes(
                AvatarFilePath,
                imageBytes
            );

            PlayerPrefs.SetString(AVATAR_TYPE_KEY, "Custom");
            PlayerPrefs.DeleteKey(PRESET_AVATAR_KEY);
            PlayerPrefs.Save();

            Debug.Log("Avatar cihazda kaydedildi.");
        }
        catch (Exception e)
        {
            Debug.LogError("Avatar kaydetme hatasý: " + e);
        }
    }

    private void RestoreSavedAvatar()
    {
        string avatarType = PlayerPrefs.GetString(
            AVATAR_TYPE_KEY,
            ""
        );

        if (avatarType == "Preset")
        {
            string presetName = PlayerPrefs.GetString(
                PRESET_AVATAR_KEY,
                ""
            );

            Button presetButton = GetPresetButton(presetName);

            if (presetButton != null)
                SelectPresetAvatar(presetButton);

            return;
        }

        if (avatarType == "Custom" && File.Exists(AvatarFilePath))
        {
            try
            {
                byte[] imageBytes = File.ReadAllBytes(AvatarFilePath);

                Texture2D texture = CreateSquareAvatarTexture(imageBytes);

                if (texture == null)
                    return;

                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f
                );

                ApplyAvatar(sprite, texture);
            }
            catch (Exception e)
            {
                Debug.LogError(
                    "Kayýtlý avatar yüklenemedi: " + e
                );
            }
        }
    }

    private Button GetPresetButton(string presetName)
    {
        if (avatar1Button != null &&
            avatar1Button.name == presetName)
            return avatar1Button;

        if (avatar2Button != null &&
            avatar2Button.name == presetName)
            return avatar2Button;

        if (avatar3Button != null &&
            avatar3Button.name == presetName)
            return avatar3Button;

        if (avatar4Button != null &&
            avatar4Button.name == presetName)
            return avatar4Button;

        if (avatar5Button != null &&
            avatar5Button.name == presetName)
            return avatar5Button;

        return null;
    }

    // --------------------------------------------------
    // CLEANUP
    // --------------------------------------------------

    private void OnDestroy()
    {
        if (playerNameButton != null)
            playerNameButton.onClick.RemoveListener(OpenProfilePanel);

        if (avatarButton != null)
            avatarButton.onClick.RemoveListener(OpenProfilePanel);

        if (saveNameButton != null)
            saveNameButton.onClick.RemoveListener(SavePlayerName);

        if (avatar1Button != null)
            avatar1Button.onClick.RemoveListener(SelectAvatar1);

        if (avatar2Button != null)
            avatar2Button.onClick.RemoveListener(SelectAvatar2);

        if (avatar3Button != null)
            avatar3Button.onClick.RemoveListener(SelectAvatar3);

        if (avatar4Button != null)
            avatar4Button.onClick.RemoveListener(SelectAvatar4);

        if (avatar5Button != null)
            avatar5Button.onClick.RemoveListener(SelectAvatar5);

        if (addAvatarButton != null)
            addAvatarButton.onClick.RemoveListener(OpenGallery);

        if (closeAvatarButton != null)
            closeAvatarButton.onClick.RemoveListener(CloseProfilePanel);

        if (authentication != null && isSubscribed)
            authentication.OnProfileLoaded -= UpdatePlayerName;

        if (selectedAvatarSprite != null)
            Destroy(selectedAvatarSprite);

        if (selectedAvatarTexture != null)
            Destroy(selectedAvatarTexture);

        avatarDisplays.Clear();
    }
}
