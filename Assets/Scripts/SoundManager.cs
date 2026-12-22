using UnityEngine;

/**
 * Script qui gère la musique d'ambiance sans etre arreter
 * 
 */
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; } // Singleton pour le soundmanager
    [Header("Ambience")]
    [SerializeField] private AudioClip ambianceSound;
    [SerializeField, Range(0f, 1f)] private float ambianceVolume = 0.91f;
    [SerializeField] private bool playAmbianceOnAwake = true;

    private AudioSource ambianceSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        ambianceSource = GetComponent<AudioSource>();
        ambianceSource.loop = true;
        ambianceSource.spatialBlend = 0f;
        ambianceSource.volume = ambianceVolume;
        ambianceSource.clip = ambianceSound;


        if (playAmbianceOnAwake && ambianceSound != null)
        {
            ambianceSource.Play();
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
