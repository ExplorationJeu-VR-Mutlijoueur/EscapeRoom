using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class VueTelescopeVR : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private Camera cameraJoueur;
    [SerializeField] private Camera cameraConstellation;
    [SerializeField] private Canvas canvasConstellation;
    [SerializeField] private RenderTexture textureConstellation;
    [SerializeField] private Material materiauBase;

    [Header("Ciel")]
    [SerializeField]
    private string coucheImmersive =
        "ObservationImmersive";

    [SerializeField, Range(45f, 100f)]
    private float champCiel = 85f;

    [SerializeField, Min(3f)]
    private float distanceCiel = 12f;

    [SerializeField]
    private Vector2 decalageConstellation = new Vector2(35f, 12f);

    [Header("Déplacements et menus à suspendre")]
    [SerializeField]
    private GameObject[] objetsASuspendre = new GameObject[0];

    private readonly List<GameObject> objetsSuspendus =
        new List<GameObject>();

    private GameObject ciel;
    private Mesh meshCiel;
    private Material materiauCiel;
    private int couche;
    private bool pret;
    private bool enObservation;

    private int masqueAvant;
    private CameraClearFlags fondAvant;
    private Color couleurAvant;
    private float farAvant;
    private bool occlusionAvant;

    private bool canvasAvant;
    private bool captureAvant;
    private RenderTexture cibleAvant;
    private StereoTargetEyeMask stereoAvant;

    public bool EstEnObservation => enObservation;
    public Camera CameraJoueur => cameraJoueur;
    public Camera CameraConstellation => cameraConstellation;

    public Transform RepereCiel =>
        ciel != null ? ciel.transform : null;

    public float TangenteChamp =>
        Mathf.Tan(champCiel * 0.5f * Mathf.Deg2Rad);

    private void Awake()
    {
        couche = LayerMask.NameToLayer(coucheImmersive);

        if (cameraJoueur == null ||
            cameraConstellation == null ||
            cameraJoueur == cameraConstellation ||
            canvasConstellation == null ||
            textureConstellation == null ||
            materiauBase == null ||
            couche < 0)
        {
            Debug.LogError(
                "VueTelescopeVR : vérifier les références " +
                "et créer la couche ObservationImmersive.",
                this
            );
            enabled = false;
            return;
        }

        if (couche == canvasConstellation.gameObject.layer ||
            textureConstellation.width != textureConstellation.height ||
            !materiauBase.HasProperty("_BaseMap") ||
            !materiauBase.HasProperty("_BaseColor"))
        {
            Debug.LogError(
                "VueTelescopeVR : utiliser une couche distincte " +
                "du Canvas, une Render Texture carrée " +
                "et un matériau URP/Unlit.",
                this
            );
            enabled = false;
            return;
        }

        materiauCiel = new Material(materiauBase);
        materiauCiel.name = "Materiau_Ciel_Runtime";
        materiauCiel.SetTexture("_BaseMap", textureConstellation);
        materiauCiel.SetColor("_BaseColor", Color.white);

        meshCiel = CreerSurfaceCiel();

        ciel = new GameObject(
            "Ciel_Telescope_Runtime",
            typeof(MeshFilter),
            typeof(MeshRenderer)
        );

        ciel.layer = couche;
        ciel.GetComponent<MeshFilter>().sharedMesh = meshCiel;

        MeshRenderer rendu = ciel.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = materiauCiel;
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        rendu.receiveShadows = false;

        ciel.SetActive(false);
        pret = true;
    }

    public void EntrerObservation()
    {
        if (!Application.isPlaying || !pret ||
            !isActiveAndEnabled || enObservation)
        {
            return;
        }

        canvasAvant = canvasConstellation.gameObject.activeSelf;
        canvasConstellation.gameObject.SetActive(true);

        if (!canvasConstellation.gameObject.activeInHierarchy ||
            !cameraConstellation.gameObject.activeInHierarchy)
        {
            canvasConstellation.gameObject.SetActive(canvasAvant);

            Debug.LogError(
                "VueTelescopeVR : un parent du Canvas " +
                "ou de la caméra de capture est désactivé.",
                this
            );
            return;
        }

        masqueAvant = cameraJoueur.cullingMask;
        fondAvant = cameraJoueur.clearFlags;
        couleurAvant = cameraJoueur.backgroundColor;
        farAvant = cameraJoueur.farClipPlane;
        occlusionAvant = cameraJoueur.useOcclusionCulling;

        captureAvant = cameraConstellation.enabled;
        cibleAvant = cameraConstellation.targetTexture;
        stereoAvant = cameraConstellation.stereoTargetEye;

        cameraConstellation.targetTexture = textureConstellation;
        cameraConstellation.stereoTargetEye = StereoTargetEyeMask.None;
        cameraConstellation.enabled = true;

        Vector3 horizon = Vector3.ProjectOnPlane(
            cameraJoueur.transform.forward,
            Vector3.up
        );

        if (horizon.sqrMagnitude < 0.001f)
            horizon = Vector3.forward;

        Quaternion orientation =
            Quaternion.LookRotation(horizon, Vector3.up) *
            Quaternion.Euler(
                -decalageConstellation.y,
                decalageConstellation.x,
                0f
            );

        ciel.transform.SetPositionAndRotation(
            cameraJoueur.transform.position,
            orientation
        );

        ciel.SetActive(true);

        cameraJoueur.cullingMask = 1 << couche;
        cameraJoueur.clearFlags = CameraClearFlags.SolidColor;
        cameraJoueur.backgroundColor =
            cameraConstellation.backgroundColor;

        cameraJoueur.farClipPlane =
            Mathf.Max(farAvant, distanceCiel + 1f);

        cameraJoueur.useOcclusionCulling = false;
        enObservation = true;

        objetsSuspendus.Clear();

        foreach (GameObject objet in objetsASuspendre)
        {
            if (objet == null || !objet.activeSelf)
                continue;

            // Conserver les objets indispensables à la vue.
            if (transform.IsChildOf(objet.transform) ||
                cameraJoueur.transform.IsChildOf(objet.transform) ||
                cameraConstellation.transform.IsChildOf(objet.transform) ||
                canvasConstellation.transform.IsChildOf(objet.transform))
            {
                continue;
            }

            objetsSuspendus.Add(objet);
            objet.SetActive(false);
        }
    }

    public void QuitterObservation()
    {
        if (!enObservation)
            return;

        enObservation = false;

        if (cameraJoueur != null)
        {
            cameraJoueur.cullingMask = masqueAvant;
            cameraJoueur.clearFlags = fondAvant;
            cameraJoueur.backgroundColor = couleurAvant;
            cameraJoueur.farClipPlane = farAvant;
            cameraJoueur.useOcclusionCulling = occlusionAvant;
        }

        if (ciel != null)
            ciel.SetActive(false);

        if (cameraConstellation != null)
        {
            cameraConstellation.enabled = captureAvant;
            cameraConstellation.targetTexture = cibleAvant;
            cameraConstellation.stereoTargetEye = stereoAvant;
        }

        if (canvasConstellation != null)
            canvasConstellation.gameObject.SetActive(canvasAvant);

        foreach (GameObject objet in objetsSuspendus)
        {
            if (objet != null)
                objet.SetActive(true);
        }

        objetsSuspendus.Clear();
    }

    private void LateUpdate()
    {
        if (enObservation && ciel != null && cameraJoueur != null)
        {
            // Le centre suit la tête, mais pas sa rotation.
            ciel.transform.position = cameraJoueur.transform.position;
        }
    }

    private Mesh CreerSurfaceCiel()
    {
        const int divisions = 32;

        var positions = new Vector3[
            (divisions + 1) * (divisions + 1)
        ];

        var uv = new Vector2[positions.Length];
        var triangles = new List<int>(divisions * divisions * 12);

        for (int y = 0; y <= divisions; y++)
        {
            for (int x = 0; x <= divisions; x++)
            {
                int i = y * (divisions + 1) + x;
                float u = (float)x / divisions;
                float v = (float)y / divisions;

                Vector3 direction = new Vector3(
                    (u * 2f - 1f) * TangenteChamp,
                    (v * 2f - 1f) * TangenteChamp,
                    1f
                );

                positions[i] = direction.normalized * distanceCiel;
                uv[i] = new Vector2(u, v);

                if (x == divisions || y == divisions)
                    continue;

                int b = i + 1;
                int c = i + divisions + 1;
                int d = c + 1;

                // Deux faces pour rendre le ciel depuis l'intérieur.
                triangles.AddRange(new[]
                {
                    i, c, b, b, c, d,
                    i, b, c, b, d, c
                });
            }
        }

        var mesh = new Mesh();
        mesh.name = "Surface_Ciel_Courbe";
        mesh.vertices = positions;
        mesh.uv = uv;
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        return mesh;
    }

    private void OnDisable()
    {
        QuitterObservation();
    }

    private void OnDestroy()
    {
        QuitterObservation();

        if (ciel != null) Destroy(ciel);
        if (meshCiel != null) Destroy(meshCiel);
        if (materiauCiel != null) Destroy(materiauCiel);
    }
}