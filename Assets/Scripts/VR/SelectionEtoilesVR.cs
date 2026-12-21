
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class SelectionEtoilesVR : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private ObservationCielVR observation;

    [Tooltip("Ordre des références : A, B, C, D, E, F, G, H, I.")]
    [SerializeField] private Transform[] etoiles = new Transform[9];

    [SerializeField] private Renderer reticule;

    [Header("Tolérance de visée en degrés")]
    [SerializeField, Range(0.2f, 5f)]
    private float angleVisee = 1.2f;

    [Header("Événement pour le futur tracé")]
    [SerializeField]
    private UnityEvent<int> quandEtoileSelectionnee =
        new UnityEvent<int>();

    private InputAction actionValider;
    private bool etaitEnObservation;
    private bool attendreRelachement;

    private MaterialPropertyBlock blocCouleur;

    private static readonly int CouleurBase =
        Shader.PropertyToID("_BaseColor");

    public Transform[] Etoiles => etoiles;

    private void Awake()
    {
        if (observation == null ||
            observation.RepereCiel == null ||
            reticule == null ||
            etoiles == null ||
            etoiles.Length < 9)
        {
            Debug.LogError(
                "SelectionEtoilesVR : assigner l'observation, " +
                "le réticule et les neuf étoiles.",
                this
            );

            enabled = false;
            return;
        }

        var uniques = new HashSet<Transform>();

        foreach (Transform etoile in etoiles)
        {
            if (etoile == null ||
                !uniques.Add(etoile) ||
                !etoile.IsChildOf(observation.RepereCiel))
            {
                Debug.LogError(
                    "SelectionEtoilesVR : assigner neuf étoiles " +
                    "distinctes appartenant à Ciel_Telescope.",
                    this
                );

                enabled = false;
                return;
            }
        }

        actionValider = new InputAction(
            "ChoisirEtoile",
            InputActionType.Button
        );

        actionValider.AddBinding(
            "<XRController>{RightHand}/trigger"
        );

        actionValider.AddBinding(
            "<XRController>{LeftHand}/trigger"
        );

        reticule.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (actionValider != null)
        {
            actionValider.Enable();

            Debug.Log(
                "[Étoiles] Sélection active.",
                this
            );
        }
    }

    private void OnDisable()
    {
        actionValider?.Disable();
        etaitEnObservation = false;

        if (reticule != null)
            reticule.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        actionValider?.Dispose();
    }

    private void LateUpdate()
    {
        // ATTENDRE LA CAMERA DU JOUEUR LOCAL
        if (observation == null ||
            observation.CameraJoueur == null ||
            actionValider == null)
        {
            return;
        }

        bool actif = observation.EstEnObservation;

        if (actionValider.WasPressedThisFrame())
        {
            int cible = actif ? TrouverEtoileVisee() : -1;

            string nomEtoile = cible >= 0
                ? etoiles[cible].name
                : "aucune";

            Debug.Log(
                "[Étoiles] Gâchette reçue" +
                " | Observation : " + actif +
                " | Étoile visée : " + nomEtoile +
                " | Attend relâchement : " + attendreRelachement,
                this
            );
        }

        if (reticule.gameObject.activeSelf != actif)
            reticule.gameObject.SetActive(actif);

        if (!actif)
        {
            etaitEnObservation = false;
            return;
        }

        // Éviter une sélection involontaire à l'entrée.
        if (!etaitEnObservation)
        {
            etaitEnObservation = true;
            attendreRelachement = actionValider.IsPressed();
            return;
        }

        int etoileVisee = TrouverEtoileVisee();

        Color couleur = etoileVisee >= 0
            ? new Color32(255, 200, 87, 255)
            : Color.white;

        // Créer le bloc avant de l'utiliser.
        if (blocCouleur == null)
        {
            blocCouleur = new MaterialPropertyBlock();
        }

        reticule.GetPropertyBlock(blocCouleur);
        blocCouleur.SetColor(CouleurBase, couleur);
        reticule.SetPropertyBlock(blocCouleur);

        if (attendreRelachement)
        {
            attendreRelachement = actionValider.IsPressed();
            return;
        }

        if (etoileVisee >= 0 &&
            actionValider.WasPressedThisFrame())
        {
            Debug.Log(
                "Étoile sélectionnée : " +
                etoiles[etoileVisee].name,
                this
            );

            TracePuppisVR trace = GetComponent<TracePuppisVR>();

            if (trace == null)
            {
                Debug.LogError(
                    "TracePuppisVR est absent de l'objet " +
                    gameObject.name,
                    this
                );

                return;
            }

            // ENVOI DE L'ETOILE AU SYSTEME DE TRACE RESEAU
            trace.AjouterEtoile(etoileVisee);
        }
    }

    private int TrouverEtoileVisee()
    {
        Transform tete = observation.CameraJoueur.transform;

        int meilleureEtoile = -1;
        float meilleurAngle = angleVisee;

        for (int i = 0; i < etoiles.Length; i++)
        {
            if (!etoiles[i].gameObject.activeInHierarchy)
                continue;

            Vector3 direction =
                etoiles[i].position - tete.position;

            if (direction.sqrMagnitude < 0.0001f)
                continue;

            float angle = Vector3.Angle(
                tete.forward,
                direction
            );

            if (angle < meilleurAngle)
            {
                meilleurAngle = angle;
                meilleureEtoile = i;
            }
        }

        return meilleureEtoile;
    }
}
