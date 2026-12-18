using UnityEngine;

/**
 * Script qui gère la musique d'ambiance sans etre arreter
 * 
 */
[DisallowMultipleComponent]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; } // Singleton pour le soundmanager
    [Header("Ambience")]
    [SerializeField] private AudioClip ambianceSound;
    [SerializeField, Range(0f, 1f)] private float ambianceVolume = 0.3f;
    [SerializeField] private bool playAmbianceOnAwake = true;

    private AudioSource ambianceSource;
    private AudioSource effectsSource;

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
        ambianceSource = sources.Length > 0 ? sources[0] : gameObject.AddComponent<AudioSource>();
        effectsSource = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();

        ambianceSource.playOnAwake = false;
        ambianceSource.loop = true;
        ambianceSource.spatialBlend = 0f;
        ambianceSource.volume = ambianceVolume;
        ambianceSource.clip = ambianceSound;

        effectsSource.playOnAwake = false;
        effectsSource.loop = false;
        effectsSource.spatialBlend = 0f;

        if (playAmbianceOnAwake && ambianceSound != null)
        {
            ambianceSource.Play();
        }
    }

    public void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (clip != null)
        {
            effectsSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }
    }

    public void StopAmbiance()
    {
        if (ambianceSource != null)
        {
            ambianceSource.Stop();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
