using UnityEngine;
using UnityEngine.Audio;
using Game.Gameplay;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using System.Collections;
#endif

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    [SerializeField] private AudioMixer mainMixer;

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Clips")]
    [SerializeField] private AudioClip musicClip;
    [SerializeField] private AudioClip coinClip;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip uiClickClip;

    [Header("Volumes")]
    [Range(0f, 1f)] [SerializeField] private float coinVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float hitVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float uiClickVolume = 0.9f;
    [Range(0f, 1f)] [SerializeField] private float hitDuckLevel = 0.2f;
    [SerializeField] private float hitDuckHold = 0.45f;
    [SerializeField] private float hitDuckRestore = 0.6f;

    private float baseMusicVolume = 1f;
    private Coroutine duckCoroutine;

    private bool audioUnlocked;

    private const string MasterParam = "MasterVolume";
    private const string MusicParam = "MusicVolume";
    private const string SfxParam = "SFXVolume";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource != null)
        {
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.clip = musicClip;
            baseMusicVolume = musicSource.volume;
        }

        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
        }
    }

    private void OnEnable()
    {
        if (Instance == this)
        {
            Coin.Collected += HandleCoinCollected;
            ObstacleHit.Hit += HandleObstacleHit;
        }
    }

    private void OnDisable()
    {
        Coin.Collected -= HandleCoinCollected;
        ObstacleHit.Hit -= HandleObstacleHit;
    }

    private void HandleCoinCollected(Vector3 _) => PlayCoin();
    private void HandleObstacleHit(Vector3 _) => PlayHit();

    private void Update()
    {
        if (audioUnlocked) return;

        if (HasUserGestureThisFrame())
        {
            UnlockAudioAndStartMusic();
        }
    }

    private bool HasUserGestureThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        bool keyPressed = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool pointerPressed = Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        return keyPressed || pointerPressed;
#else
        return Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0;
#endif
    }

    public void UnlockAudioAndStartMusic()
    {
        if (audioUnlocked) return;
        audioUnlocked = true;

        if (musicSource != null && musicClip != null && !musicSource.isPlaying)
        {
            musicSource.Play();
        }
    }

    public void PlayCoin()
    {
        UnlockAudioAndStartMusic();
        if (sfxSource != null && coinClip != null)
        {
            sfxSource.PlayOneShot(coinClip, coinVolume);
        }
    }

    public void PlayHit()
    {
        UnlockAudioAndStartMusic();
        if (sfxSource != null && hitClip != null)
        {
            sfxSource.PlayOneShot(hitClip, hitVolume);
        }

        if (musicSource != null && musicSource.isPlaying)
        {
            if (duckCoroutine != null) StopCoroutine(duckCoroutine);
            duckCoroutine = StartCoroutine(DuckMusicRoutine());
        }
    }

    private IEnumerator DuckMusicRoutine()
    {
        musicSource.volume = baseMusicVolume * hitDuckLevel;
        yield return new WaitForSecondsRealtime(hitDuckHold);

        float elapsed = 0f;
        float startVol = musicSource.volume;
        while (elapsed < hitDuckRestore)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / hitDuckRestore);
            musicSource.volume = Mathf.Lerp(startVol, baseMusicVolume, t);
            yield return null;
        }

        musicSource.volume = baseMusicVolume;
        duckCoroutine = null;
    }

    public void PlayUIClick()
    {
        UnlockAudioAndStartMusic();
        if (sfxSource != null && uiClickClip != null)
        {
            sfxSource.PlayOneShot(uiClickClip, uiClickVolume);
        }
    }

    public void SetMasterVolume(float linear) => SetMixerVolume(MasterParam, linear);
    public void SetMusicVolume(float linear) => SetMixerVolume(MusicParam, linear);
    public void SetSFXVolume(float linear) => SetMixerVolume(SfxParam, linear);

    private void SetMixerVolume(string paramName, float linear)
    {
        if (mainMixer == null) return;
        float clamped = Mathf.Clamp(linear, 0.0001f, 1f);
        mainMixer.SetFloat(paramName, Mathf.Log10(clamped) * 20f);
    }
}