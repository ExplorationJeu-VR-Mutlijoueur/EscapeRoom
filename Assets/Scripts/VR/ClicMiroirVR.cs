using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class ClicMiroirVR : MonoBehaviour
{
    [SerializeField] private ObservationCielVR observation;
    [SerializeField] private bool afficherDiagnostic = true;

    private XRSimpleInteractable interactable;
    private RotationMiroir rotation;

    private InputAction clicGauche;
    private InputAction clicDroit;

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        rotation = GetComponent<RotationMiroir>();

        if (interactable == null || rotation == null)
        {
            Debug.LogError(
                "ClicMiroirVR : placer ce script sur le meme objet " +
                "que XR Simple Interactable et RotationMiroir.",
                this
            );

            enabled = false;
            return;
        }

        clicGauche = new InputAction(
            "ClicMiroirGauche",
            InputActionType.Button,
            "<XRController>{LeftHand}/trigger"
        );

        clicDroit = new InputAction(
            "ClicMiroirDroit",
            InputActionType.Button,
            "<XRController>{RightHand}/trigger"
        );
    }

    private void OnEnable()
    {
        clicGauche?.Enable();
        clicDroit?.Enable();
    }

    private void OnDisable()
    {
        clicGauche?.Disable();
        clicDroit?.Disable();
    }

    private void OnDestroy()
    {
        clicGauche?.Dispose();
        clicDroit?.Dispose();
    }

    private void LateUpdate()
    {
        if (interactable == null ||
            rotation == null ||
            !interactable.isActiveAndEnabled ||
            !rotation.isActiveAndEnabled)
        {
            return;
        }

        // Eviter de tourner un miroir pendant le trace des etoiles.
        if (observation != null && observation.EstEnObservation)
            return;

        bool pressionGauche = clicGauche.WasPressedThisFrame();
        bool pressionDroite = clicDroit.WasPressedThisFrame();

        if (!pressionGauche && !pressionDroite)
            return;

        bool survolGauche = false;
        bool survolDroit = false;

        var survols = interactable.interactorsHovering;

        foreach (var interactor in survols)
        {
            if (interactor.handedness == InteractorHandedness.Left)
                survolGauche = true;

            if (interactor.handedness == InteractorHandedness.Right)
                survolDroit = true;
        }

        if (afficherDiagnostic)
        {
            Debug.Log(
                "[Miroir] Gachette : G=" + pressionGauche +
                " D=" + pressionDroite +
                " | Survols=" + survols.Count +
                " | Main sur miroir : G=" + survolGauche +
                " D=" + survolDroit,
                this
            );
        }

        bool clicValide =
            (pressionGauche && survolGauche) ||
            (pressionDroite && survolDroit);

        if (!clicValide)
            return;

        rotation.TournerDroite();

        if (afficherDiagnostic)
        {
            Debug.Log(
                "[Miroir] Rotation confirmee : " + name +
                " | Position : " + rotation.PositionActuelle,
                this
            );
        }
    }
}