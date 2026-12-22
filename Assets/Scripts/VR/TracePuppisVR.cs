
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class TracePuppisVR : NetworkBehaviour
{
    [SerializeField] private SelectionEtoilesVR selection;
    [SerializeField] private LineRenderer trace;

    [SerializeField]
    private UnityEvent quandEpreuveReussie = new UnityEvent();

    // Indices dans la liste de SelectionEtoilesVR.
    // A, B, C, D, E, F, G, H, I, E.
    private readonly int[] ordreAttendu =
    {
        0, 1, 2, 3, 4, 5, 6, 7, 8, 4
    };

    private readonly List<int> parcours = new List<int>();

    private MaterialPropertyBlock proprietes;
    private float effacerA = -1f;

    public bool EstReussie { get; private set; }

    // VARIABLES RESEAU

    private NetworkList<int> parcoursReseau;

    private NetworkVariable<bool> reussiteReseau =
        new NetworkVariable<bool>(false);

    private NetworkVariable<bool> erreurReseau =
        new NetworkVariable<bool>(false);

    private void Awake()
    {
        parcoursReseau = new NetworkList<int>();

        if (selection == null ||
            trace == null ||
            selection.Etoiles == null ||
            selection.Etoiles.Length < 9)
        {
            Debug.LogError(
                "TracePuppisVR : references manquantes.",
                this
            );

            enabled = false;
            return;
        }

        proprietes = new MaterialPropertyBlock();

        trace.useWorldSpace = false;
        trace.loop = false;
        trace.startColor = Color.white;
        trace.endColor = Color.white;

        RecommencerLocal();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        parcoursReseau.OnListChanged += ParcoursChange;
        reussiteReseau.OnValueChanged += ReussiteChangee;
        erreurReseau.OnValueChanged += ErreurChangee;

        ActualiserTraceReseau();

        if (reussiteReseau.Value)
            ValiderEpreuve();
        else if (erreurReseau.Value)
            ChangerCouleur(Color.red);
    }

    private void Update()
    {
        // MODE MULTIJOUEUR
        if (IsSpawned)
        {
            if (!IsServer)
                return;

            if (effacerA >= 0f &&
                Time.unscaledTime >= effacerA)
            {
                RecommencerReseau();
            }

            return;
        }

        // MODE HORS LIGNE
        if (effacerA >= 0f &&
            Time.unscaledTime >= effacerA)
        {
            RecommencerLocal();
        }
    }

    public void AjouterEtoile(int index)
    {
        Debug.Log("[Trace] Etoile recue : " + index, this);

        if (!isActiveAndEnabled || EstReussie)
            return;

        // MODE MULTIJOUEUR
        if (IsSpawned)
        {
            AjouterEtoileRpc(index);
            return;
        }

        // ATTENDRE LE SPAWN RESEAU
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            return;
        }

        // MODE HORS LIGNE
        AjouterEtoileLocale(index);
    }

    // DEMANDE D'AJOUT D'UNE ETOILE AU SERVEUR

    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void AjouterEtoileRpc(int index)
    {
        if (!isActiveAndEnabled ||
            reussiteReseau.Value ||
            erreurReseau.Value)
        {
            return;
        }

        if (!IndexValide(index))
            return;

        // Ignore un second clic consecutif sur le meme point.
        if (parcoursReseau.Count > 0 &&
            parcoursReseau[parcoursReseau.Count - 1] == index)
        {
            return;
        }

        if (parcoursReseau.Count >= ordreAttendu.Length)
            return;

        parcoursReseau.Add(index);

        if (parcoursReseau.Count < ordreAttendu.Length)
            return;

        bool correct = true;

        for (int i = 0; i < ordreAttendu.Length; i++)
        {
            if (parcoursReseau[i] != ordreAttendu[i])
            {
                correct = false;
                break;
            }
        }

        if (correct)
        {
            reussiteReseau.Value = true;
        }
        else
        {
            erreurReseau.Value = true;
            effacerA = Time.unscaledTime + 1.2f;
        }
    }

    // SYNCHRONISATION DU TRACE

    private void ParcoursChange(
        NetworkListEvent<int> changement)
    {
        ActualiserTraceReseau();
    }

    private void ActualiserTraceReseau()
    {
        if (trace == null || selection == null)
            return;

        Transform[] etoiles = selection.Etoiles;

        trace.positionCount = parcoursReseau.Count;

        for (int i = 0; i < parcoursReseau.Count; i++)
        {
            int index = parcoursReseau[i];

            if (!IndexValide(index))
                continue;

            Vector3 pointLocal =
                trace.transform.InverseTransformPoint(
                    etoiles[index].position
                );

            trace.SetPosition(i, pointLocal);
        }
    }

    // SYNCHRONISATION DE LA REUSSITE

    private void ReussiteChangee(
        bool ancienEtat,
        bool nouvelEtat)
    {
        if (nouvelEtat)
            ValiderEpreuve();
    }

    private void ValiderEpreuve()
    {
        if (EstReussie)
            return;

        EstReussie = true;

        ChangerCouleur(new Color(0.35f, 0.95f, 0.65f));

        Debug.Log("Epreuve 1 : Puppis reussie !", this);

        quandEpreuveReussie.Invoke();
    }

    // SYNCHRONISATION DES ERREURS

    private void ErreurChangee(
        bool ancienEtat,
        bool nouvelEtat)
    {
        if (nouvelEtat)
        {
            ChangerCouleur(Color.red);

            Debug.Log("Trace incorrect : recommence.", this);
        }
        else if (!EstReussie)
        {
            ChangerCouleur(new Color(0.85f, 0.68f, 0.32f));
        }
    }

    // REINITIALISATION

    public void Recommencer()
    {
        if (!isActiveAndEnabled || EstReussie)
            return;

        if (IsSpawned)
        {
            RecommencerRpc();
        }
        else
        {
            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsListening)
            {
                return;
            }

            RecommencerLocal();
        }
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void RecommencerRpc()
    {
        RecommencerReseau();
    }

    private void RecommencerReseau()
    {
        if (!IsServer || reussiteReseau.Value)
            return;

        parcoursReseau.Clear();
        erreurReseau.Value = false;
        effacerA = -1f;
    }

    // FONCTIONNEMENT HORS LIGNE

    private void AjouterEtoileLocale(int index)
    {
        if (effacerA >= 0f || !IndexValide(index))
            return;

        Transform[] etoiles = selection.Etoiles;

        // Ignore un second clic consecutif sur le meme point.
        if (parcours.Count > 0 &&
            parcours[parcours.Count - 1] == index)
        {
            return;
        }

        parcours.Add(index);

        trace.positionCount = parcours.Count;

        Vector3 pointLocal =
            trace.transform.InverseTransformPoint(
                etoiles[index].position
            );

        trace.SetPosition(parcours.Count - 1, pointLocal);

        if (parcours.Count < ordreAttendu.Length)
            return;

        bool correct = true;

        for (int i = 0; i < ordreAttendu.Length; i++)
        {
            if (parcours[i] != ordreAttendu[i])
            {
                correct = false;
                break;
            }
        }

        if (correct)
        {
            ValiderEpreuve();
        }
        else
        {
            ChangerCouleur(Color.red);

            Debug.Log("Trace incorrect : recommence.", this);

            effacerA = Time.unscaledTime + 1.2f;
        }
    }

    private void RecommencerLocal()
    {
        if (!isActiveAndEnabled ||
            EstReussie ||
            trace == null)
        {
            return;
        }

        parcours.Clear();
        trace.positionCount = 0;
        effacerA = -1f;

        ChangerCouleur(new Color(0.85f, 0.68f, 0.32f));
    }

    private bool IndexValide(int index)
    {
        if (selection == null || selection.Etoiles == null)
            return false;

        Transform[] etoiles = selection.Etoiles;

        return index >= 0 &&
               index < etoiles.Length &&
               etoiles[index] != null;
    }

    private void ChangerCouleur(Color couleur)
    {
        if (trace == null || proprietes == null)
            return;

        trace.GetPropertyBlock(proprietes);
        proprietes.SetColor("_BaseColor", couleur);
        trace.SetPropertyBlock(proprietes);
    }

    // NETTOYAGE RESEAU

    public override void OnNetworkDespawn()
    {
        parcoursReseau.OnListChanged -= ParcoursChange;
        reussiteReseau.OnValueChanged -= ReussiteChangee;
        erreurReseau.OnValueChanged -= ErreurChangee;

        base.OnNetworkDespawn();
    }
}
