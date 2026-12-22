
using System;
using System.Collections;
using UnityEngine;

public class AvatarCloudSync : MonoBehaviour
{
    [Header("Profile UI")]
    public PlayerProfileUI profileUI;

    [Header("Image Settings")]
    [Range(64, 256)]
    public int imageSize = 128;

    [Range(30, 90)]
    public int jpegQuality = 55;

    [Header("Sync Settings")]
    public float checkInterval = 1f;

    private int lastSpriteId = -1;
    private bool isUploading;
    private Coroutine watchCoroutine;

    private void OnEnable()
    {
        watchCoroutine = StartCoroutine(WatchAvatar());
    }

    private IEnumerator WatchAvatar()
    {
        while (true)
        {
            PlayerAuthentication auth = PlayerAuthentication.Instance;

            if (
                !isUploading &&
                auth != null &&
                auth.IsReady &&
                auth.IsProfileLoaded &&
                profileUI != null
            )
            {
                Sprite currentSprite = profileUI.GetCurrentAvatarSprite();

                if (currentSprite != null)
                {
                    int spriteId = currentSprite.GetInstanceID();

                    if (spriteId != lastSpriteId)
                    {
                        lastSpriteId = spriteId;
                        yield return UploadSprite(currentSprite);
                    }
                }
            }

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.25f, checkInterval)
            );
        }
    }

    private IEnumerator UploadSprite(Sprite sprite)
    {
        if (sprite == null)
            yield break;

        isUploading = true;

        Texture2D readableTexture = null;
        RenderTexture renderTexture = null;
        RenderTexture previous = RenderTexture.active;

        try
        {
            Texture source = sprite.texture;

            if (source == null)
                yield break;

            int sourceSize = Mathf.Max(source.width, source.height);

            renderTexture = RenderTexture.GetTemporary(
                sourceSize,
                sourceSize,
                0,
                RenderTextureFormat.ARGB32
            );

            Graphics.Blit(source, renderTexture);
            RenderTexture.active = renderTexture;

            readableTexture = new Texture2D(
                sourceSize,
                sourceSize,
                TextureFormat.RGB24,
                false
            );

            readableTexture.ReadPixels(
                new Rect(0, 0, sourceSize, sourceSize),
                0,
                0
            );

            readableTexture.Apply();

            Texture2D resized = ResizeCenterSquare(
                readableTexture,
                imageSize
            );

            byte[] jpg = resized.EncodeToJPG(jpegQuality);
            Destroy(resized);

            string base64 = Convert.ToBase64String(jpg);

            if (base64.Length > 120000)
            {
                Texture2D smaller = ResizeCenterSquare(
                    readableTexture,
                    96
                );

                jpg = smaller.EncodeToJPG(40);
                Destroy(smaller);
                base64 = Convert.ToBase64String(jpg);
            }

            if (base64.Length > 120000)
            {
                Debug.LogWarning("Avatar hâlâ çok büyük; buluta gönderilmedi.");
                yield break;
            }

            PlayerAuthentication auth = PlayerAuthentication.Instance;

            if (auth != null && auth.IsReady && auth.IsProfileLoaded)
            {
                var task = auth.SaveAvatarDataAsync(base64);

                while (!task.IsCompleted)
                    yield return null;

                if (task.IsFaulted)
                {
                    Debug.LogError(
                        "Avatar senkronizasyon hatasý: " +
                        task.Exception
                    );
                }
                else
                {
                    Debug.Log("Avatar baþarýyla buluta aktarýldý.");
                }
            }
        }
        finally
        {
            RenderTexture.active = previous;

            if (renderTexture != null)
                RenderTexture.ReleaseTemporary(renderTexture);

            if (readableTexture != null)
                Destroy(readableTexture);

            isUploading = false;
        }
    }

    private Texture2D ResizeCenterSquare(Texture2D source, int targetSize)
    {
        int cropSize = Mathf.Min(source.width, source.height);

        int startX = (source.width - cropSize) / 2;
        int startY = (source.height - cropSize) / 2;

        Texture2D result = new Texture2D(
            targetSize,
            targetSize,
            TextureFormat.RGB24,
            false
        );

        for (int y = 0; y < targetSize; y++)
        {
            for (int x = 0; x < targetSize; x++)
            {
                float u = (x + 0.5f) / targetSize;
                float v = (y + 0.5f) / targetSize;

                float sourceX = startX + u * cropSize;
                float sourceY = startY + v * cropSize;

                result.SetPixel(
                    x,
                    y,
                    source.GetPixelBilinear(
                        sourceX / source.width,
                        sourceY / source.height
                    )
                );
            }
        }

        result.Apply();
        return result;
    }

    private void OnDisable()
    {
        if (watchCoroutine != null)
        {
            StopCoroutine(watchCoroutine);
            watchCoroutine = null;
        }
    }
}
