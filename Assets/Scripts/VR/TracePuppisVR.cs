using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class TracePuppisVR : MonoBehaviour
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

    private void Awake()
    {
        if (selection == null ||
            trace == null ||
            selection.Etoiles == null ||
            selection.Etoiles.Length < 9)
        {
            Debug.LogError(
                "TracePuppisVR : références manquantes.",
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

        Recommencer();
    }

    private void Update()
    {
        if (effacerA >= 0f &&
            Time.unscaledTime >= effacerA)
        {
            Recommencer();
        }
    }

    public void AjouterEtoile(int index)
    {
        Debug.Log("[Tracé] Étoile reçue : " + index, this);

        if (!isActiveAndEnabled ||
            EstReussie ||
            effacerA >= 0f)
        {
            return;
        }

        Transform[] etoiles = selection.Etoiles;

        if (index < 0 ||
            index >= etoiles.Length ||
            etoiles[index] == null)
        {
            return;
        }

        // Ignore un second clic consécutif sur le même point.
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
            EstReussie = true;

            ChangerCouleur(new Color(0.35f, 0.95f, 0.65f));

            Debug.Log("Épreuve 1 : Puppis réussie !", this);

            quandEpreuveReussie.Invoke();
        }
        else
        {
            ChangerCouleur(Color.red);

            Debug.Log("Tracé incorrect : recommence.", this);

            effacerA = Time.unscaledTime + 1.2f;
        }
    }

    public void Recommencer()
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

    private void ChangerCouleur(Color couleur)
    {
        trace.GetPropertyBlock(proprietes);
        proprietes.SetColor("_BaseColor", couleur);
        trace.SetPropertyBlock(proprietes);
    }
}