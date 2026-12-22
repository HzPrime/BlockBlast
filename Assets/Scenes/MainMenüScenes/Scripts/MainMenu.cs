
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Settings Panel")]
    public GameObject settingsPanel;

    [Header("Player Panel")]
    public GameObject playerPanel;

    [Header("Leaderboard Panel")]
    public GameObject leaderboardPanel;

    [Header("Slider Objects")]
    public GameObject masterVolumeSliderObject;
    public GameObject musicVolumeSliderObject;
    public GameObject sfxVolumeSliderObject;

    private Slider masterVolumeSlider;
    private Slider musicVolumeSlider;
    private Slider sfxVolumeSlider;

    private AudioManager audioManager;

    private bool gameplayBlocksHidden;

    private readonly Dictionary<Renderer, bool> rendererStates =
        new Dictionary<Renderer, bool>();

    private readonly Dictionary<Collider, bool> colliderStates =
        new Dictionary<Collider, bool>();

    private readonly Dictionary<Collider2D, bool> collider2DStates =
        new Dictionary<Collider2D, bool>();

    private readonly Dictionary<Block, bool> blockStates =
        new Dictionary<Block, bool>();

    private void Start()
    {
        audioManager = AudioManager.Instance;

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (playerPanel != null)
            playerPanel.SetActive(false);

        if (leaderboardPanel != null)
            leaderboardPanel.SetActive(false);

        FindSliders();
        SetupSliders();
    }

    private void FindSliders()
    {
        if (masterVolumeSliderObject != null)
            masterVolumeSlider = masterVolumeSliderObject.GetComponent<Slider>();

        if (musicVolumeSliderObject != null)
            musicVolumeSlider = musicVolumeSliderObject.GetComponent<Slider>();

        if (sfxVolumeSliderObject != null)
            sfxVolumeSlider = sfxVolumeSliderObject.GetComponent<Slider>();

        if (masterVolumeSlider == null)
            Debug.LogError("Master Volume Slider bileþeni bulunamadý!");

        if (musicVolumeSlider == null)
            Debug.LogError("Music Volume Slider bileþeni bulunamadý!");

        if (sfxVolumeSlider == null)
            Debug.LogError("SFX Volume Slider bileþeni bulunamadý!");
    }

    private void SetupSliders()
    {
        if (audioManager == null)
            audioManager = AudioManager.Instance;

        if (audioManager == null)
        {
            Debug.LogError("AudioManager bulunamadý!");
            return;
        }

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.SetValueWithoutNotify(audioManager.GetMasterVolume());
            masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.minValue = 0f;
            musicVolumeSlider.maxValue = 1f;
            musicVolumeSlider.SetValueWithoutNotify(audioManager.GetMusicVolume());
            musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.minValue = 0f;
            sfxVolumeSlider.maxValue = 1f;
            sfxVolumeSlider.SetValueWithoutNotify(audioManager.GetSfxVolume());
            sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
            sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
        }
    }

    // SETTINGS PANEL

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            SetGameplayBlocksHidden(true);
        }

        PlayClickSound();
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        SetGameplayBlocksHidden(false);

        PlayClickSound();
    }

    public void ToggleSettings()
    {
        if (settingsPanel == null)
            return;

        bool opening = !settingsPanel.activeSelf;

        settingsPanel.SetActive(opening);
        SetGameplayBlocksHidden(opening);

        PlayClickSound();
    }

    // GAMEPLAY VISIBILITY

    private void SetGameplayBlocksHidden(bool hidden)
    {
        if (gameplayBlocksHidden == hidden)
            return;

        gameplayBlocksHidden = hidden;

        if (hidden)
        {
            rendererStates.Clear();
            colliderStates.Clear();
            collider2DStates.Clear();
            blockStates.Clear();

            // 1. Spawn olan ve sahnedeki diðer Block nesneleri.
            Block[] blocks = FindObjectsByType<Block>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < blocks.Length; i++)
            {
                Block block = blocks[i];

                if (block == null)
                    continue;

                if (!blockStates.ContainsKey(block))
                    blockStates.Add(block, block.enabled);

                block.enabled = false;

                HideObject(block.gameObject);
            }

            // 2. Board üzerindeki 64 hücre.
            Board[] boards = FindObjectsByType<Board>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < boards.Length; i++)
            {
                Board board = boards[i];

                if (board == null)
                    continue;

                Transform[] children =
                    board.GetComponentsInChildren<Transform>(true);

                for (int j = 0; j < children.Length; j++)
                {
                    Transform child = children[j];

                    if (child == board.transform)
                        continue;

                    if (child.name.StartsWith("Cell_"))
                        HideObject(child.gameObject);
                }
            }

            Debug.Log("Ayarlar açýldý: Bloklar ve 64 board hücresi gizlendi.");
        }
        else
        {
            // Önceki Renderer durumlarýný geri yükle.
            foreach (KeyValuePair<Renderer, bool> item in rendererStates)
            {
                if (item.Key != null)
                    item.Key.enabled = item.Value;
            }

            // Önceki Collider durumlarýný geri yükle.
            foreach (KeyValuePair<Collider, bool> item in colliderStates)
            {
                if (item.Key != null)
                    item.Key.enabled = item.Value;
            }

            foreach (KeyValuePair<Collider2D, bool> item in collider2DStates)
            {
                if (item.Key != null)
                    item.Key.enabled = item.Value;
            }

            // Block scriptlerini eski durumuna getir.
            foreach (KeyValuePair<Block, bool> item in blockStates)
            {
                if (item.Key != null)
                    item.Key.enabled = item.Value;
            }

            rendererStates.Clear();
            colliderStates.Clear();
            collider2DStates.Clear();
            blockStates.Clear();

            Debug.Log("Ayarlar kapatýldý: Bloklar ve board hücreleri geri getirildi.");
        }
    }

    private void HideObject(GameObject target)
    {
        if (target == null)
            return;

        Renderer[] renderers =
            target.GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];

            if (renderer == null)
                continue;

            if (!rendererStates.ContainsKey(renderer))
                rendererStates.Add(renderer, renderer.enabled);

            renderer.enabled = false;
        }

        Collider[] colliders =
            target.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider collider = colliders[i];

            if (collider == null)
                continue;

            if (!colliderStates.ContainsKey(collider))
                colliderStates.Add(collider, collider.enabled);

            collider.enabled = false;
        }

        Collider2D[] colliders2D =
            target.GetComponentsInChildren<Collider2D>(true);

        for (int i = 0; i < colliders2D.Length; i++)
        {
            Collider2D collider = colliders2D[i];

            if (collider == null)
                continue;

            if (!collider2DStates.ContainsKey(collider))
                collider2DStates.Add(collider, collider.enabled);

            collider.enabled = false;
        }
    }

    // PLAYER PANEL

    public void OpenPlayerPanel()
    {
        if (playerPanel != null)
        {
            playerPanel.SetActive(true);
            PlayClickSound();
        }
        else
        {
            Debug.LogError("PlayerPanel atanmamýþ!");
        }
    }

    public void ClosePlayerPanel()
    {
        if (playerPanel != null)
        {
            playerPanel.SetActive(false);
            PlayClickSound();
        }
    }

    // LEADERBOARD PANEL

    public void OpenLeaderboard()
    {
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(true);
            PlayClickSound();
        }
        else
        {
            Debug.LogError("LeaderboardPanel atanmamýþ!");
        }
    }

    public void CloseLeaderboard()
    {
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(false);
            PlayClickSound();
        }
    }

    public void ToggleLeaderboard()
    {
        if (leaderboardPanel == null)
            return;

        leaderboardPanel.SetActive(!leaderboardPanel.activeSelf);
        PlayClickSound();
    }

    // VOLUME CONTROLS

    public void OnMasterVolumeChanged(float value)
    {
        if (audioManager == null)
            audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.SetMasterVolume(value);
    }

    public void OnMusicVolumeChanged(float value)
    {
        if (audioManager == null)
            audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.SetMusicVolume(value);
    }

    public void OnSfxVolumeChanged(float value)
    {
        if (audioManager == null)
            audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.SetSfxVolume(value);
    }

    // BUTTON SOUND

    public void PlayClickSound()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();
    }

    // SCENE CONTROLS

    public void PlayGame()
    {
        SceneManager.LoadScene("SampleScene");
    }

    public void ReturnToMainMenu()
    {
        SetGameplayBlocksHidden(false);

        PlayClickSound();
        SceneManager.LoadScene("MainMenu");
    }

    private void OnDestroy()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
    }
}
