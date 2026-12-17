using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public sealed class ObservationCielVR : MonoBehaviour
{
    [Header("Fond panoramique")]
    [SerializeField] private Material cielHDRI;

    private Skybox skyboxCamera;
    private Material skyboxAvant;
    private bool skyboxActiveAvant;

    [Header("Références")]
    [SerializeField] private Camera cameraJoueur;
    [SerializeField] private GameObject cielTelescope;

    [Header("Apparence")]
    [SerializeField]
    private Color couleurCiel =
        new Color32(8, 15, 36, 255);

    [Header("Déplacements et menus à suspendre")]
    [SerializeField]
    private GameObject[] objetsASuspendre = new GameObject[0];

    private readonly List<GameObject> objetsSuspendus =
        new List<GameObject>();

    private UniversalAdditionalCameraData donneesCamera;

    private int coucheCiel;
    private bool pret;
    private bool enObservation;

    private int masqueAvant;
    private CameraClearFlags fondAvant;
    private Color couleurAvant;
    private float distanceAvant;
    private bool occlusionAvant;
    private bool postProcessingAvant;

    private LayerMask masqueVolumesAvant;

    public bool EstEnObservation => enObservation;
    public Camera CameraJoueur => cameraJoueur;

    public Transform RepereCiel =>
        cielTelescope != null ? cielTelescope.transform : null;

    private void Awake()
    {
        coucheCiel = LayerMask.NameToLayer("ObservationImmersive");

        if (cameraJoueur == null ||
            cielTelescope == null ||
            coucheCiel < 0)
        {
            Debug.LogError(
                "ObservationCielVR : assigner la caméra du casque, " +
                "Ciel_Telescope et créer la couche ObservationImmersive.",
                this
            );

            enabled = false;
            return;
        }

        if (transform.IsChildOf(cielTelescope.transform) ||
            cameraJoueur.transform.IsChildOf(cielTelescope.transform))
        {
            Debug.LogError(
                "ObservationCielVR : le script et la caméra " +
                "doivent rester en dehors de Ciel_Telescope.",
                this
            );

            enabled = false;
            return;
        }

        // Appliquer la bonne couche au ciel et à toutes ses étoiles.
        foreach (Transform enfant in
            cielTelescope.GetComponentsInChildren<Transform>(true))
        {
            enfant.gameObject.layer = coucheCiel;
        }

        donneesCamera =
            cameraJoueur.GetComponent<UniversalAdditionalCameraData>();

        skyboxCamera = cameraJoueur.GetComponent<Skybox>();

        if (skyboxCamera == null)
        {
            skyboxCamera = cameraJoueur.gameObject.AddComponent<Skybox>();
            skyboxCamera.enabled = false;
        }

        cielTelescope.SetActive(false);
        pret = true;
    }

    public void EntrerObservation()
    {
        if (!Application.isPlaying || !pret ||
            !isActiveAndEnabled || enObservation)
        {
            return;
        }

        Transform parentCiel = cielTelescope.transform.parent;

        if (parentCiel != null &&
            !parentCiel.gameObject.activeInHierarchy)
        {
            Debug.LogError(
                "ObservationCielVR : le parent de Ciel_Telescope " +
                "doit rester actif.",
                this
            );

            return;
        }

        // Mémoriser les réglages de la salle.
        masqueAvant = cameraJoueur.cullingMask;
        fondAvant = cameraJoueur.clearFlags;
        couleurAvant = cameraJoueur.backgroundColor;
        distanceAvant = cameraJoueur.farClipPlane;
        occlusionAvant = cameraJoueur.useOcclusionCulling;

        if (donneesCamera != null)
        {
            postProcessingAvant = donneesCamera.renderPostProcessing;
            masqueVolumesAvant = donneesCamera.volumeLayerMask;

            donneesCamera.volumeLayerMask = 1 << coucheCiel;
            donneesCamera.renderPostProcessing = true;
        }

        // Le ciel prend son orientation une seule fois à l'entrée.
        cielTelescope.transform.SetPositionAndRotation(
            cameraJoueur.transform.position,
            cameraJoueur.transform.rotation
        );

        cielTelescope.SetActive(true);

        cameraJoueur.cullingMask = 1 << coucheCiel;
        skyboxAvant = skyboxCamera.material;
        skyboxActiveAvant = skyboxCamera.enabled;

        if (cielHDRI != null)
        {
            skyboxCamera.material = cielHDRI;
            skyboxCamera.enabled = true;
            cameraJoueur.clearFlags = CameraClearFlags.Skybox;
        }
        else
        {
            cameraJoueur.clearFlags = CameraClearFlags.SolidColor;
        }
        cameraJoueur.backgroundColor = couleurCiel;
        cameraJoueur.farClipPlane = Mathf.Max(distanceAvant, 50f);
        cameraJoueur.useOcclusionCulling = false;

        enObservation = true;
        objetsSuspendus.Clear();

        foreach (GameObject objet in objetsASuspendre)
        {
            if (objet == null || !objet.activeSelf)
                continue;

            // Protéger le système, la caméra et le ciel.
            if (transform.IsChildOf(objet.transform) ||
                cameraJoueur.transform.IsChildOf(objet.transform) ||
                cielTelescope.transform.IsChildOf(objet.transform) ||
                objet.GetComponentInChildren<PriseTelescopeVR>(true) != null)
            {
                continue;
            }

            objetsSuspendus.Add(objet);
            objet.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (!enObservation || cameraJoueur == null ||
            cielTelescope == null)
        {
            return;
        }

        // Suivre la position de la tête, sans suivre sa rotation.
        cielTelescope.transform.position =
            cameraJoueur.transform.position;
    }

    public void QuitterObservation()
    {
        if (!enObservation)
            return;

        enObservation = false;

        if (skyboxCamera != null)
        {
            skyboxCamera.material = skyboxAvant;
            skyboxCamera.enabled = skyboxActiveAvant;
        }

        if (cameraJoueur != null)
        {
            cameraJoueur.cullingMask = masqueAvant;
            cameraJoueur.clearFlags = fondAvant;
            cameraJoueur.backgroundColor = couleurAvant;
            cameraJoueur.farClipPlane = distanceAvant;
            cameraJoueur.useOcclusionCulling = occlusionAvant;
        }

        if (donneesCamera != null)
        {
            donneesCamera.renderPostProcessing = postProcessingAvant;
            donneesCamera.volumeLayerMask = masqueVolumesAvant;
        }

        if (cielTelescope != null)
            cielTelescope.SetActive(false);

        foreach (GameObject objet in objetsSuspendus)
        {
            if (objet != null)
                objet.SetActive(true);
        }

        objetsSuspendus.Clear();
    }

    private void OnDisable()
    {
        QuitterObservation();
    }
}