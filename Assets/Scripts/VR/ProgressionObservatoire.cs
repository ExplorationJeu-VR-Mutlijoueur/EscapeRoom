using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Prototype local : deux epreuves avant l'acces a la salle commune.
/// RayonLumineux calcule les impacts dans LateUpdate, avec l'ordre par defaut 0.
/// Ce gestionnaire lit les deux recepteurs ensuite, sans ecouter leurs transitions
/// intermediaires pendant le calcul des differents rayons de la meme image.
/// </summary>
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public sealed class ProgressionObservatoire : MonoBehaviour
{
    [Header("Epreuve 1 - constellations")]
    [SerializeField] private ConstellationVR constellation;

    [Header("Epreuve 2 - miroirs")]
    [SerializeField] private RecepteurRayon recepteurSalleA;
    [SerializeField] private RecepteurRayon recepteurSalleB;

    [Header("Voyants des portes - objets visuels uniquement")]
    [SerializeField] private GameObject[] voyantsConstellations = new GameObject[2];
    [SerializeField] private GameObject[] voyantsMiroirs = new GameObject[2];

    [Header("Acces a la salle commune")]
    [SerializeField] private PorteCoulissanteVR[] portes = new PorteCoulissanteVR[2];

    [Header("Evenements")]
    [SerializeField] private UnityEvent quandConstellationsReussies = new UnityEvent();
    [SerializeField] private UnityEvent quandMiroirsReussis = new UnityEvent();
    [SerializeField] private UnityEvent quandPortesDeverrouillees = new UnityEvent();

    private bool configurationValide;

    public bool ConstellationsReussies { get; private set; }
    public bool MiroirsReussis { get; private set; }
    public bool PortesDeverrouillees { get; private set; }

    private void Awake()
    {
        if (constellation == null || recepteurSalleA == null || recepteurSalleB == null)
        {
            SignalerConfiguration("Assigner la constellation et les deux recepteurs.");
            return;
        }

        if (recepteurSalleA == recepteurSalleB)
        {
            SignalerConfiguration("Les recepteurs A et B doivent etre deux composants distincts.");
            return;
        }

        if (portes == null || portes.Length != 2 || portes[0] == null ||
            portes[1] == null || portes[0] == portes[1])
        {
            SignalerConfiguration("Assigner exactement deux portes distinctes.");
            return;
        }

        DefinirVoyants(voyantsConstellations, false);
        DefinirVoyants(voyantsMiroirs, false);
        configurationValide = true;
    }

    private void LateUpdate()
    {
        if (!configurationValide || PortesDeverrouillees)
            return;

        if (!ConstellationsReussies && constellation.EstReussie)
        {
            ConstellationsReussies = true;
            DefinirVoyants(voyantsConstellations, true);
            quandConstellationsReussies.Invoke();
        }

        if (!MiroirsReussis && recepteurSalleA.EstActif && recepteurSalleB.EstActif)
        {
            MiroirsReussis = true;
            DefinirVoyants(voyantsMiroirs, true);
            quandMiroirsReussis.Invoke();
        }

        if (!ConstellationsReussies || !MiroirsReussis)
            return;

        PortesDeverrouillees = true;
        foreach (PorteCoulissanteVR porte in portes)
            porte.Ouvrir();
        quandPortesDeverrouillees.Invoke();
    }

    private static void DefinirVoyants(GameObject[] voyants, bool actif)
    {
        if (voyants == null)
            return;

        foreach (GameObject voyant in voyants)
        {
            if (voyant != null)
                voyant.SetActive(actif);
        }
    }

    private void SignalerConfiguration(string detail)
    {
        Debug.LogError("ProgressionObservatoire : " + detail, this);
        enabled = false;
    }
}
