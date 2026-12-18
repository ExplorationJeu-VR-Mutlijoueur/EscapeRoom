using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[DisallowMultipleComponent]
[RequireComponent(typeof(XRSimpleInteractable), typeof(BoxCollider))]
public sealed class PriseTelescopeVR :
    MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    [Header("Distance maximale entre la main et la poignée")]
    [SerializeField, Min(0.01f)]
    private float porteeMain = 0.20f;

    [Header("Événements de la vue immersive")]
    [SerializeField]
    private UnityEvent quandObservationCommence = new UnityEvent();

    [SerializeField]
    private UnityEvent quandObservationTermine = new UnityEvent();

    private XRSimpleInteractable poignee;
    private BoxCollider zonePrise;
    private InputAction actionQuitter;
    private AudioClip sonToucher;

    private IXRSelectInteractor derniereMain;
    private bool attendreRelachement;
    private bool enObservation;
    private int frameEntree;

    public bool EstEnObservation => enObservation;
    public bool canProcess => isActiveAndEnabled;

    private void Awake()
    {
        poignee = GetComponent<XRSimpleInteractable>();
        zonePrise = GetComponent<BoxCollider>();
        sonToucher = Resources.Load<AudioClip>("Toucher_Telescope");

        actionQuitter = new InputAction(
            "QuitterTelescope",
            InputActionType.Button
        );

        actionQuitter.AddBinding(
            "<XRController>{RightHand}/secondaryButton"
        );

        actionQuitter.AddBinding(
            "<XRController>{LeftHand}/secondaryButton"
        );
    }

    private void OnEnable()
    {
        poignee.hoverFilters.Add(this);
        poignee.selectFilters.Add(this);
        poignee.selectEntered.AddListener(CommencerObservation);

        actionQuitter.Enable();
    }

    private void OnDisable()
    {
        poignee.hoverFilters.Remove(this);
        poignee.selectFilters.Remove(this);
        poignee.selectEntered.RemoveListener(CommencerObservation);

        actionQuitter.Disable();
        QuitterObservation();
    }

    private void OnDestroy()
    {
        actionQuitter?.Dispose();
    }

    private void Update()
    {
        if (attendreRelachement &&
            (derniereMain == null || !derniereMain.isSelectActive))
        {
            attendreRelachement = false;
        }

        if (!enObservation || Time.frameCount <= frameEntree)
            return;

        bool boutonQuitter = actionQuitter.WasPressedThisFrame();

        bool toucheEchap = Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame;

        if (boutonQuitter || toucheEchap)
            QuitterObservation();
    }

    public bool Process(
        IXRHoverInteractor interactor,
        IXRHoverInteractable interactable)
    {
        return !enObservation &&
            interactor != null &&
            !(interactor is XRSocketInteractor) &&
            EstAssezProche(interactor.transform.position);
    }

    public bool Process(
        IXRSelectInteractor interactor,
        IXRSelectInteractable interactable)
    {
        if (enObservation || interactor == null ||
            interactor is XRSocketInteractor)
        {
            return false;
        }

        if (attendreRelachement &&
            interactor == derniereMain &&
            interactor.isSelectActive)
        {
            return false;
        }

        return EstAssezProche(interactor.transform.position);
    }

    private bool EstAssezProche(Vector3 positionMain)
    {
        if (!zonePrise.enabled ||
            !zonePrise.gameObject.activeInHierarchy)
        {
            return false;
        }

        Vector3 pointProche = zonePrise.ClosestPoint(positionMain);

        return (positionMain - pointProche).sqrMagnitude
            <= porteeMain * porteeMain;
    }

    private void CommencerObservation(SelectEnterEventArgs args)
    {
        if (enObservation)
            return;

        derniereMain = args.interactorObject;
        attendreRelachement = true;
        enObservation = true;
        frameEntree = Time.frameCount;

        Debug.Log("Télescope : observation activée.", this);
        if (sonToucher != null)
            AudioSource.PlayClipAtPoint(sonToucher, zonePrise.bounds.center, 0.25f);

        quandObservationCommence.Invoke();
    }

    public void QuitterObservation()
    {
        if (!enObservation)
            return;

        enObservation = false;

        Debug.Log("Télescope : observation terminée.", this);
        quandObservationTermine.Invoke();
    }
}