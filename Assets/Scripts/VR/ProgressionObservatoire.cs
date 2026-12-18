using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public sealed class ProgressionObservatoire : MonoBehaviour
{
    [Header("Constellation")]
    [SerializeField] private TracePuppisVR constellation;

    [Header("Miroirs")]
    [SerializeField] private RecepteurRayon recepteurSalleA;
    [SerializeField] private RecepteurRayon recepteurSalleB;

    [Header("Voyants constellation : A puis B")]
    [SerializeField]
    private VoyantPorteVR[] voyantsConstellations =
        new VoyantPorteVR[2];

    [Header("Voyants miroirs : A puis B")]
    [SerializeField]
    private VoyantPorteVR[] voyantsMiroirs =
        new VoyantPorteVR[2];

    [Header("Portes : A puis B")]
    [SerializeField]
    private PorteCoulissanteVR[] portes =
        new PorteCoulissanteVR[2];

    private bool configurationValide;

    public bool ConstellationsReussies { get; private set; }
    public bool MiroirsReussis { get; private set; }
    public bool PortesDeverrouillees { get; private set; }

    private void Start()
    {
        if (constellation == null ||
            recepteurSalleA == null ||
            recepteurSalleB == null ||
            recepteurSalleA == recepteurSalleB)
        {
            SignalerErreur(
                "Assigner Puppis et les deux récepteurs distincts."
            );
            return;
        }

        if (!VerifierVoyants())
        {
            SignalerErreur(
                "Assigner quatre voyants distincts "
                + "et configurer leurs matériaux."
            );
            return;
        }

        if (portes == null ||
            portes.Length != 2 ||
            portes[0] == null ||
            portes[1] == null ||
            portes[0] == portes[1] ||
            !portes[0].isActiveAndEnabled ||
            !portes[1].isActiveAndEnabled)
        {
            SignalerErreur(
                "Assigner deux contrôleurs de porte distincts et actifs."
            );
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

        if (!ConstellationsReussies &&
            constellation.EstReussie)
        {
            ConstellationsReussies = true;

            DefinirVoyants(voyantsConstellations, true);

            Debug.Log("Progression : Puppis validée.", this);
        }

        if (!MiroirsReussis &&
            recepteurSalleA.EstActif &&
            recepteurSalleB.EstActif)
        {
            MiroirsReussis = true;

            DefinirVoyants(voyantsMiroirs, true);

            Debug.Log("Progression : miroirs validés.", this);
        }

        if (!ConstellationsReussies || !MiroirsReussis)
            return;

        PortesDeverrouillees = true;

        foreach (PorteCoulissanteVR porte in portes)
            porte.Ouvrir();

        Debug.Log("Progression : ouverture des portes.", this);
    }

    private bool VerifierVoyants()
    {
        if (voyantsConstellations == null ||
            voyantsConstellations.Length != 2 ||
            voyantsMiroirs == null ||
            voyantsMiroirs.Length != 2)
        {
            return false;
        }

        var uniques = new HashSet<VoyantPorteVR>();

        VoyantPorteVR[] tous =
        {
            voyantsConstellations[0],
            voyantsConstellations[1],
            voyantsMiroirs[0],
            voyantsMiroirs[1]
        };

        foreach (VoyantPorteVR voyant in tous)
        {
            if (voyant == null ||
                !voyant.EstConfigure ||
                !uniques.Add(voyant))
            {
                return false;
            }
        }

        return true;
    }

    private static void DefinirVoyants(
        VoyantPorteVR[] voyants,
        bool reussi)
    {
        foreach (VoyantPorteVR voyant in voyants)
            voyant.DefinirEtat(reussi);
    }

    private void SignalerErreur(string message)
    {
        Debug.LogError(
            "ProgressionObservatoire : " + message,
            this
        );

        enabled = false;
    }
}