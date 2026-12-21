
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
public sealed class ProgressionObservatoire : NetworkBehaviour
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

    // VARIABLES RESEAU

    private NetworkVariable<bool> constellationsReseau =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private NetworkVariable<bool> miroirsReseau =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private NetworkVariable<bool> portesReseau =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private void Start()
    {
        if (constellation == null ||
            recepteurSalleA == null ||
            recepteurSalleB == null ||
            recepteurSalleA == recepteurSalleB)
        {
            SignalerErreur(
                "Assigner Puppis et les deux recepteurs distincts."
            );
            return;
        }

        if (!VerifierVoyants())
        {
            SignalerErreur(
                "Assigner quatre voyants distincts "
                + "et configurer leurs materiaux."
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
                "Assigner deux controleurs de porte distincts et actifs."
            );
            return;
        }

        DefinirVoyants(voyantsConstellations, false);
        DefinirVoyants(voyantsMiroirs, false);

        configurationValide = true;

        // RECUPERATION DE L'ETAT RESEAU INITIAL
        if (IsSpawned)
            AppliquerEtatReseau();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        constellationsReseau.OnValueChanged += EtatReseauChange;
        miroirsReseau.OnValueChanged += EtatReseauChange;
        portesReseau.OnValueChanged += EtatReseauChange;

        AppliquerEtatReseau();
    }

    private void LateUpdate()
    {
        if (!configurationValide || PortesDeverrouillees)
            return;

        // MODE MULTIJOUEUR
        if (IsSpawned)
        {
            // SEUL LE SERVEUR VALIDE LES ENIGMES
            if (!IsServer)
                return;

            VerifierProgressionReseau();
        }
        else
        {
            // ATTENDRE LE SPAWN EN SESSION MULTIJOUEUR
            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsListening)
            {
                return;
            }

            // MODE HORS LIGNE
            VerifierProgressionLocale();
        }
    }

    // VALIDATION MULTIJOUEUR

    private void VerifierProgressionReseau()
    {
        if (!constellationsReseau.Value &&
            constellation.EstReussie)
        {
            constellationsReseau.Value = true;
        }

        if (!miroirsReseau.Value &&
            recepteurSalleA.EstActif &&
            recepteurSalleB.EstActif)
        {
            miroirsReseau.Value = true;
        }

        if (constellationsReseau.Value &&
            miroirsReseau.Value &&
            !portesReseau.Value)
        {
            portesReseau.Value = true;
        }
    }

    // VALIDATION HORS LIGNE

    private void VerifierProgressionLocale()
    {
        if (!ConstellationsReussies &&
            constellation.EstReussie)
        {
            ValiderConstellations();
        }

        if (!MiroirsReussis &&
            recepteurSalleA.EstActif &&
            recepteurSalleB.EstActif)
        {
            ValiderMiroirs();
        }

        if (ConstellationsReussies &&
            MiroirsReussis)
        {
            OuvrirPortes();
        }
    }

    // RECEPTION DES CHANGEMENTS RESEAU

    private void EtatReseauChange(
        bool ancienEtat,
        bool nouvelEtat)
    {
        AppliquerEtatReseau();
    }

    private void AppliquerEtatReseau()
    {
        if (!configurationValide)
            return;

        if (constellationsReseau.Value)
            ValiderConstellations();

        if (miroirsReseau.Value)
            ValiderMiroirs();

        if (portesReseau.Value)
            OuvrirPortes();
    }

    // VALIDATION CONSTELLATION

    private void ValiderConstellations()
    {
        if (ConstellationsReussies)
            return;

        ConstellationsReussies = true;

        DefinirVoyants(voyantsConstellations, true);

        Debug.Log("Progression : Puppis validee.", this);
    }

    // VALIDATION MIROIRS

    private void ValiderMiroirs()
    {
        if (MiroirsReussis)
            return;

        MiroirsReussis = true;

        DefinirVoyants(voyantsMiroirs, true);

        Debug.Log("Progression : miroirs valides.", this);
    }

    // OUVERTURE DES PORTES

    private void OuvrirPortes()
    {
        if (PortesDeverrouillees)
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

    // NETTOYAGE RESEAU

    public override void OnNetworkDespawn()
    {
        constellationsReseau.OnValueChanged -= EtatReseauChange;
        miroirsReseau.OnValueChanged -= EtatReseauChange;
        portesReseau.OnValueChanged -= EtatReseauChange;

        base.OnNetworkDespawn();
    }
}
