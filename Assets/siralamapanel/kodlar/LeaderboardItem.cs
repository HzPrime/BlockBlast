
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Networking;

public class LeaderboardItem : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text RankText;
    public Image AvatarImage;
    public TMP_Text PlayerNameText;
    public TMP_Text ScoreText;

    private Coroutine avatarCoroutine;
    private Sprite currentFallbackAvatar;
    private Sprite downloadedAvatar;
    private Texture2D downloadedTexture;
    private int avatarRequestVersion;

    public void SetData(
        int rank,
        string playerName,
        int score,
        string avatarUrl,
        string avatarDataBase64,
        Sprite fallbackAvatar
    )
    {
        avatarRequestVersion++;
        StopAvatarLoading();
        ClearDownloadedAvatar();

        currentFallbackAvatar = fallbackAvatar;

        if (RankText != null)
            RankText.text = rank > 0 ? rank.ToString() : "-";

        if (PlayerNameText != null)
        {
            PlayerNameText.text =
                string.IsNullOrWhiteSpace(playerName) ? "-" : playerName;
        }

        if (ScoreText != null)
            ScoreText.text = score.ToString();

        if (AvatarImage == null)
            return;

        AvatarImage.sprite = currentFallbackAvatar;

        int version = avatarRequestVersion;

        if (!string.IsNullOrWhiteSpace(avatarDataBase64))
        {
            avatarCoroutine = StartCoroutine(
                LoadBase64Avatar(avatarDataBase64, version)
            );
        }
        else if (!string.IsNullOrWhiteSpace(avatarUrl))
        {
            avatarCoroutine = StartCoroutine(
                LoadUrlAvatar(avatarUrl, version)
            );
        }
    }

    private IEnumerator LoadBase64Avatar(string base64, int version)
    {
        byte[] imageBytes;

        try
        {
            imageBytes = Convert.FromBase64String(base64);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Avatar Base64 çözülemedi: " + e.Message);
            avatarCoroutine = null;
            yield break;
        }

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGB24, false);

        if (!texture.LoadImage(imageBytes))
        {
            Destroy(texture);
            avatarCoroutine = null;
            yield break;
        }

        if (
            version != avatarRequestVersion ||
            AvatarImage == null ||
            !gameObject.activeInHierarchy
        )
        {
            Destroy(texture);
            avatarCoroutine = null;
            yield break;
        }

        downloadedTexture = texture;

        downloadedAvatar = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );

        AvatarImage.sprite = downloadedAvatar;
        avatarCoroutine = null;
    }

    private IEnumerator LoadUrlAvatar(string url, int version)
    {
        if (
            !url.StartsWith("https://") &&
            !url.StartsWith("http://")
        )
        {
            avatarCoroutine = null;
            yield break;
        }

        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            request.timeout = 15;
            yield return request.SendWebRequest();

            if (version != avatarRequestVersion)
                yield break;

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    "Profil fotoðrafý yüklenemedi: " + request.error
                );

                avatarCoroutine = null;
                yield break;
            }

            Texture2D texture = DownloadHandlerTexture.GetContent(request);

            if (texture == null || AvatarImage == null)
            {
                avatarCoroutine = null;
                yield break;
            }

            downloadedTexture = texture;

            downloadedAvatar = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );

            AvatarImage.sprite = downloadedAvatar;
            avatarCoroutine = null;
        }
    }

    private void StopAvatarLoading()
    {
        if (avatarCoroutine != null)
        {
            StopCoroutine(avatarCoroutine);
            avatarCoroutine = null;
        }
    }

    private void ClearDownloadedAvatar()
    {
        if (AvatarImage != null && AvatarImage.sprite == downloadedAvatar)
            AvatarImage.sprite = currentFallbackAvatar;

        if (downloadedAvatar != null)
        {
            Destroy(downloadedAvatar);
            downloadedAvatar = null;
        }

        if (downloadedTexture != null)
        {
            Destroy(downloadedTexture);
            downloadedTexture = null;
        }
    }

    private void OnDisable()
    {
        avatarRequestVersion++;
        StopAvatarLoading();
        ClearDownloadedAvatar();

        if (AvatarImage != null)
            AvatarImage.sprite = currentFallbackAvatar;
    }

    private void OnDestroy()
    {
        avatarRequestVersion++;
        StopAvatarLoading();
        ClearDownloadedAvatar();
    }
}
