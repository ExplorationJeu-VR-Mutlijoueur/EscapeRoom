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

        AudioSource[] sources = GetComponents<AudioSource>();
       

        ambianceSource.loop = true;
        ambianceSource.spatialBlend = 0f;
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
