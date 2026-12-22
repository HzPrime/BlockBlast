
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Master Volume")]
    [Range(0f, 1f)]
    public float masterVolume = 1f;

    [Header("Background Music")]
    public AudioClip backgroundMusic;

    [Range(0f, 1f)]
    public float musicVolume = 0.5f;

    [Header("Sound Effects")]
    public AudioClip blockPickup;
    public AudioClip blockPlace;
    public AudioClip invalidPlace;
    public AudioClip lineClear;
    public AudioClip multiLineClear;
    public AudioClip combo;
    public AudioClip scoreTick;
    public AudioClip gameOver;
    public AudioClip buttonClick;

    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    [Header("Individual Sound Volumes")]
    [Range(0f, 1f)]
    public float blockPickupVolume = 0.65f;

    [Range(0f, 1f)]
    public float blockPlaceVolume = 0.8f;

    [Range(0f, 1f)]
    public float invalidPlaceVolume = 0.55f;

    [Range(0f, 1f)]
    public float lineClearVolume = 0.85f;

    [Range(0f, 1f)]
    public float multiLineClearVolume = 1f;

    [Range(0f, 1f)]
    public float comboVolume = 0.9f;

    [Range(0f, 1f)]
    public float scoreTickVolume = 0.45f;

    [Range(0f, 1f)]
    public float gameOverVolume = 0.9f;

    [Range(0f, 1f)]
    public float buttonClickVolume = 0.7f;

    private AudioSource sfxSource;
    private AudioSource musicSource;

    private const string MASTER_VOLUME_KEY = "BC_MasterVolume";
    private const string MUSIC_VOLUME_KEY = "BC_MusicVolume";
    private const string SFX_VOLUME_KEY = "BC_SfxVolume";
    private const string MUSIC_ENABLED_KEY = "BC_MusicEnabled";
    private const string SFX_ENABLED_KEY = "BC_SfxEnabled";

    public bool MusicEnabled { get; private set; } = true;
    public bool SfxEnabled { get; private set; } = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        AudioSource[] sources = GetComponents<AudioSource>();

        if (sources.Length > 0)
            sfxSource = sources[0];
        else
            sfxSource = gameObject.AddComponent<AudioSource>();

        if (sources.Length > 1)
            musicSource = sources[1];
        else
            musicSource = gameObject.AddComponent<AudioSource>();

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;

        masterVolume = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
        musicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 0.5f);
        sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);

        MusicEnabled = PlayerPrefs.GetInt(MUSIC_ENABLED_KEY, 1) == 1;
        SfxEnabled = PlayerPrefs.GetInt(SFX_ENABLED_KEY, 1) == 1;

        ApplySfxSettings();
        ApplyMusicSettings();
    }

    private void Start()
    {
        if (backgroundMusic != null && MusicEnabled)
        {
            musicSource.clip = backgroundMusic;
            ApplyMusicSettings();
        }
    }

    // MASTER VOLUME

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);

        PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, masterVolume);
        PlayerPrefs.Save();

        ApplyMusicSettings();
        ApplySfxSettings();
    }

    public float GetMasterVolume()
    {
        return masterVolume;
    }

    // MUSIC SETTINGS

    public void SetMusicEnabled(bool enabled)
    {
        MusicEnabled = enabled;

        PlayerPrefs.SetInt(MUSIC_ENABLED_KEY, enabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplyMusicSettings();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);

        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, musicVolume);
        PlayerPrefs.Save();

        ApplyMusicSettings();
    }

    public float GetMusicVolume()
    {
        return musicVolume;
    }

    private void ApplyMusicSettings()
    {
        if (musicSource == null)
            return;

        musicSource.volume = masterVolume * musicVolume;
        musicSource.mute = !MusicEnabled;

        if (backgroundMusic != null && musicSource.clip != backgroundMusic)
            musicSource.clip = backgroundMusic;

        if (MusicEnabled && backgroundMusic != null)
        {
            if (!musicSource.isPlaying)
                musicSource.Play();
        }
        else
        {
            if (musicSource.isPlaying)
                musicSource.Pause();
        }
    }

    // SOUND EFFECT SETTINGS

    public void SetSfxEnabled(bool enabled)
    {
        SfxEnabled = enabled;

        PlayerPrefs.SetInt(SFX_ENABLED_KEY, enabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplySfxSettings();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);

        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, sfxVolume);
        PlayerPrefs.Save();

        ApplySfxSettings();
    }

    public float GetSfxVolume()
    {
        return sfxVolume;
    }

    private void ApplySfxSettings()
    {
        if (sfxSource == null)
            return;

        sfxSource.volume = masterVolume;
        sfxSource.mute = !SfxEnabled;
    }

    // SOUND EFFECT PLAY METHODS

    public void PlayBlockPickup()
    {
        Play(blockPickup, blockPickupVolume);
    }

    public void PlayBlockPlace()
    {
        Play(blockPlace, blockPlaceVolume);
    }

    public void PlayInvalidPlace()
    {
        Play(invalidPlace, invalidPlaceVolume);
    }

    public void PlayLineClear()
    {
        Play(lineClear, lineClearVolume);
    }

    public void PlayMultiLineClear()
    {
        Play(multiLineClear, multiLineClearVolume);
    }

    public void PlayCombo()
    {
        Play(combo, comboVolume);
    }

    public void PlayScoreTick()
    {
        Play(scoreTick, scoreTickVolume);
    }

    public void PlayGameOver()
    {
        Play(gameOver, gameOverVolume);
    }

    public void PlayButtonClick()
    {
        Play(buttonClick, buttonClickVolume);
    }

    private void Play(AudioClip clip, float volume)
    {
        if (!SfxEnabled || clip == null || sfxSource == null)
            return;

        sfxSource.PlayOneShot(
            clip,
            Mathf.Clamp01(volume * sfxVolume)
        );
    }
}
