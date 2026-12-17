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

    [Tooltip("Ordre des références : A, B, C, D, E.")]
    [SerializeField] private Transform[] etoiles = new Transform[5];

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

    private readonly MaterialPropertyBlock blocCouleur =
        new MaterialPropertyBlock();

    private static readonly int CouleurBase =
        Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        if (observation == null ||
            observation.CameraJoueur == null ||
            observation.RepereCiel == null ||
            reticule == null ||
            etoiles == null ||
            etoiles.Length < 2)
        {
            Debug.LogError(
                "SelectionEtoilesVR : assigner l'observation, " +
                "le réticule et les cinq étoiles.",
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
                    "SelectionEtoilesVR : assigner cinq étoiles " +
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
        actionValider?.Enable();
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
        bool actif = observation.EstEnObservation;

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
                "Étoile sélectionnée : " + etoiles[etoileVisee].name,
                this
            );

            quandEtoileSelectionnee.Invoke(etoileVisee);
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

            Vector3 direction = etoiles[i].position - tete.position;

            if (direction.sqrMagnitude < 0.0001f)
                continue;

            float angle = Vector3.Angle(tete.forward, direction);

            if (angle < meilleurAngle)
            {
                meilleurAngle = angle;
                meilleureEtoile = i;
            }
        }

        return meilleureEtoile;
    }
}