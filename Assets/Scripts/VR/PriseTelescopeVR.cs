using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Poignee fixe : prise de proximite pour ouvrir la vue, puis B/Y pour sortir.
/// Les filtres verifient la distance reelle de l'interactor, pas son point d'attache a distance.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(XRSimpleInteractable), typeof(BoxCollider))]
public sealed class PriseTelescopeVR : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    [SerializeField] private ObservationTelescopeVR observation;
    [SerializeField] private XRSimpleInteractable poignee;
    [SerializeField, Min(0.01f)] private float porteeMain = 0.20f;
    [Header("Indication de proximite facultative")]
    [SerializeField] private Renderer[] rendusASurligner = new Renderer[0];
    [SerializeField] private Color couleurSurvol = new Color(1f, 0.78f, 0.34f, 1f);
    [SerializeField] private GameObject indicationProximite;

    private InputAction quitter;
    private IXRSelectInteractor derniereMain;
    private bool attendreRelachement;
    private bool aOuvertObservation;
    private bool surligne;
    private int frameEntree;
    private readonly List<EtatMateriau> etats = new List<EtatMateriau>();
    private static readonly int CouleurBase = Shader.PropertyToID("_BaseColor");

    private struct EtatMateriau
    {
        public Renderer rendu;
        public int index;
        public MaterialPropertyBlock avant;
    }

    public bool canProcess => isActiveAndEnabled;

    private void Reset() => poignee = GetComponent<XRSimpleInteractable>();

    private void Awake()
    {
        if (poignee == null) poignee = GetComponent<XRSimpleInteractable>();
        if (observation == null || poignee == null ||
            (indicationProximite != null && transform.IsChildOf(indicationProximite.transform)))
        {
            Debug.LogError("PriseTelescopeVR : assigner Observation, la poignee et un indicateur qui ne soit pas un parent de la poignee.", this);
            enabled = false;
            return;
        }
        observation.ConfigurerEntreeParPrise();
        quitter = new InputAction("QuitterTelescope", InputActionType.Button);
        quitter.AddBinding("<XRController>{RightHand}/secondaryButton");
        quitter.AddBinding("<XRController>{LeftHand}/secondaryButton");
        if (indicationProximite != null) indicationProximite.SetActive(false);
    }

    private void OnEnable()
    {
        if (poignee == null) poignee = GetComponent<XRSimpleInteractable>();
        if (poignee == null) return;
        poignee.hoverFilters.Add(this);
        poignee.selectFilters.Add(this);
        poignee.hoverEntered.AddListener(SurvolCommence);
        poignee.hoverExited.AddListener(SurvolTermine);
        poignee.selectEntered.AddListener(PriseCommence);
        if (quitter != null) quitter.Enable();
    }

    private void OnDisable()
    {
        if (poignee != null)
        {
            poignee.hoverFilters.Remove(this);
            poignee.selectFilters.Remove(this);
            poignee.hoverEntered.RemoveListener(SurvolCommence);
            poignee.hoverExited.RemoveListener(SurvolTermine);
            poignee.selectEntered.RemoveListener(PriseCommence);
        }
        if (quitter != null) quitter.Disable();
        MettreEnEvidence(false);
        if (aOuvertObservation && observation != null) observation.QuitterObservation();
        aOuvertObservation = false;
        if (indicationProximite != null) indicationProximite.SetActive(false);
    }

    private void OnDestroy()
    {
        if (quitter != null) quitter.Dispose();
    }

    private void Update()
    {
        if (attendreRelachement && (derniereMain == null || !derniereMain.isSelectActive))
            attendreRelachement = false;
        if (observation == null) return;
        if (aOuvertObservation && !observation.EstEnObservation) aOuvertObservation = false;
        if (observation.EstEnObservation && Time.frameCount > frameEntree && quitter != null &&
            quitter.enabled && quitter.WasPressedThisFrame())
        {
            observation.QuitterObservation();
            aOuvertObservation = false;
        }
        bool disponible = !observation.EstEnObservation && poignee != null && poignee.isHovered;
        MettreEnEvidence(disponible);
        if (indicationProximite != null && indicationProximite.activeSelf != disponible)
            indicationProximite.SetActive(disponible);
    }

    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
    {
        return observation != null && !observation.EstEnObservation && interactor != null &&
               !(interactor is XRSocketInteractor) &&
               EstAssezProche(interactor.transform.position);
    }

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
    {
        return observation != null && observation.isActiveAndEnabled && !observation.EstEnObservation &&
               interactor != null && !(interactor is XRSocketInteractor) &&
               !(attendreRelachement && interactor == derniereMain && interactor.isSelectActive) &&
               EstAssezProche(interactor.transform.position);
    }

    private bool EstAssezProche(Vector3 positionMain)
    {
        if (poignee == null || poignee.colliders.Count == 0) return false;
        float limite = porteeMain * porteeMain;
        foreach (Collider col in poignee.colliders)
            if (col != null && col.enabled && col.gameObject.activeInHierarchy &&
                (col.ClosestPoint(positionMain) - positionMain).sqrMagnitude <= limite)
                return true;
        return false;
    }

    private void PriseCommence(SelectEnterEventArgs args)
    {
        if (observation == null || observation.EstEnObservation) return;
        derniereMain = args.interactorObject;
        attendreRelachement = true;
        observation.EntrerObservation();
        aOuvertObservation = observation.EstEnObservation;
        frameEntree = Time.frameCount;
        MettreEnEvidence(false);
        if (indicationProximite != null) indicationProximite.SetActive(false);
        // Relacher la prise ne ferme pas l'observation : aucune sortie n'est liee a selectExited.
    }

    private void SurvolCommence(HoverEnterEventArgs args) => MettreEnEvidence(true);
    private void SurvolTermine(HoverExitEventArgs args) => MettreEnEvidence(poignee != null && poignee.isHovered);

    private void MettreEnEvidence(bool actif)
    {
        if (surligne == actif) return;
        surligne = actif;
        if (actif)
        {
            var uniques = new HashSet<Renderer>();
            foreach (Renderer rendu in rendusASurligner)
            {
                if (rendu == null || !uniques.Add(rendu)) continue;
                Material[] materiaux = rendu.sharedMaterials;
                for (int i = 0; i < materiaux.Length; i++)
                {
                    if (materiaux[i] == null || !materiaux[i].HasProperty(CouleurBase)) continue;
                    var avant = new MaterialPropertyBlock();
                    var survol = new MaterialPropertyBlock();
                    rendu.GetPropertyBlock(avant, i);
                    rendu.GetPropertyBlock(survol, i);
                    survol.SetColor(CouleurBase, couleurSurvol);
                    etats.Add(new EtatMateriau { rendu = rendu, index = i, avant = avant });
                    rendu.SetPropertyBlock(survol, i);
                }
            }
        }
        else
        {
            foreach (EtatMateriau etat in etats)
                if (etat.rendu != null && etat.index < etat.rendu.sharedMaterials.Length)
                    etat.rendu.SetPropertyBlock(etat.avant.isEmpty ? null : etat.avant, etat.index);
            etats.Clear();
        }
    }
}
