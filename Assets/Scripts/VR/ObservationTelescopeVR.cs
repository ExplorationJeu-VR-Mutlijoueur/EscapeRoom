using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Mode d'observation local : ciel courbe distant, contour d'oculaire et visee a la tete.
/// Reutilise le Canvas capture et ConstellationVR. Ne deplace pas le rig XR.
/// </summary>
[DisallowMultipleComponent]
public sealed class ObservationTelescopeVR : MonoBehaviour
{
    [Header("References deja utilisees par l'oculaire")]
    [SerializeField] private Camera cameraJoueur;
    [SerializeField] private Camera cameraConstellation;
    [SerializeField] private RenderTexture textureConstellation;
    [SerializeField] private Material materiauBase;
    [SerializeField] private Canvas canvasConstellation;
    [SerializeField] private ConstellationVR constellation;
    [SerializeField] private Button[] etoiles = new Button[5];
    [SerializeField] private InputActionReference actionValider;

    [Header("Entree / sortie")]
    [Tooltip("Position de l'oculaire ; son +Z pointe vers l'observateur.")]
    [SerializeField] private Transform pointObservation;
    [SerializeField] private bool activationAutomatique;
    [SerializeField] private bool quitterEnReculant;
    [SerializeField] private bool maintienGachettePourQuitter;
    [SerializeField, Min(0.05f)] private float distanceEntree = 0.45f;
    [SerializeField, Min(0.1f)] private float distanceSortie = 0.8f;
    [SerializeField, Range(5f, 85f)] private float angleEntree = 60f;
    [SerializeField, Min(0.5f)] private float maintienPourQuitter = 1.2f;
    [Tooltip("Optionnel : action Button distincte pour quitter immediatement.")]
    [SerializeField] private InputActionReference actionQuitter;

    [Header("Vue immersive")]
    [SerializeField] private string coucheImmersive = "ObservationImmersive";
    [SerializeField, Range(45f, 100f)] private float champCiel = 85f;
    [SerializeField, Min(3f)] private float distanceCiel = 12f;
    [SerializeField, Min(0.3f)] private float distanceContour = 0.8f;
    [SerializeField, Range(0.25f, 0.49f)] private float ouverture = 0.47f;
    [SerializeField, Min(0.001f)] private float tailleReticule = 0.004f;
    [Tooltip("Assigner le shader TelescopeVignetteXR fourni pour une bordure progressive.")]
    [SerializeField] private Shader shaderVignette;
    [SerializeField, Range(0.01f, 0.2f)] private float douceurVignette = 0.07f;
    [Tooltip("Azimut vers la droite et elevation en degres, pour chercher dans le ciel.")]
    [SerializeField] private Vector2 decalageConstellation = new Vector2(35f, 12f);
    [SerializeField, Range(0, 400)] private int nombreEtoilesDeFond = 180;
    [SerializeField] private int graineDuCiel = 42;
    [Tooltip("Draguer les OBJETS enfants Move, Turn, Teleportation, etc. Pas le rig entier.")]
    [SerializeField] private GameObject[] locomotionASuspendre = new GameObject[0];

    [Header("Diagnostic temporaire")]
    [Tooltip("En Play uniquement : force la vue pour tester le rendu sans la proximite.")]
    [SerializeField] private bool forcerObservationPourTest;

    private bool pret;
    private bool observe;
    private bool attendreEloignement;
    private bool forcagePrecedent;
    private bool avertissementInput;
    private int couche;
    private float tangenteChamp;
    private GameObject ciel;
    private GameObject contour;
    private Transform reticule;
    private Material materiauCiel;
    private Material materiauNoir;
    private Material materiauReticule;
    private Mesh meshCiel;
    private Mesh meshContour;
    private Mesh meshReticule;
    private Mesh meshEtoilesDeFond;
    private Material materiauEtoilesDeFond;
    private Quaternion orientationCiel;
    private int masqueAvant;
    private CameraClearFlags fondAvant;
    private Color couleurFondAvant;
    private float farAvant;
    private bool canvasAvant;
    private bool cameraCaptureAvant;
    private bool objetCameraAvant;
    private TextureWrapMode wrapAvant;
    private bool[] locomotionAvant;
    private bool[] locomotionModifiee;
    private bool appuiEnCours;
    private float debutAppui;
    private int etoileAuDebut = -1;
    private bool attendreRelachementGachette;

    public bool EstEnObservation => observe;

    private void Awake()
    {
        couche = LayerMask.NameToLayer(coucheImmersive);
        if (cameraJoueur == null || cameraConstellation == null || cameraJoueur == cameraConstellation ||
            textureConstellation == null || materiauBase == null || canvasConstellation == null ||
            constellation == null || couche < 0 ||
            couche == canvasConstellation.gameObject.layer ||
            !materiauBase.HasProperty("_BaseMap") || !materiauBase.HasProperty("_BaseColor") ||
            etoiles == null || etoiles.Length != 5 ||
            transform.IsChildOf(canvasConstellation.transform))
        {
            Echec("Verifier les references et creer ObservationImmersive, distincte de ConstellationOptique. " +
                  "Utiliser M_Oculaire en URP/Unlit et garder ce composant hors du Canvas source.");
            return;
        }
        var uniques = new HashSet<Button>();
        foreach (Button bouton in etoiles)
            if (bouton == null || !uniques.Add(bouton) ||
                !bouton.transform.IsChildOf(canvasConstellation.transform))
            {
                Echec("Assigner cinq boutons distincts A, B, C, D, E du Canvas source.");
                return;
            }
        if (textureConstellation.width != textureConstellation.height)
        {
            Echec("Utiliser une Render Texture carree, par exemple 1024 x 1024.");
            return;
        }

        distanceSortie = Mathf.Max(distanceSortie, distanceEntree + 0.1f);
        if (pointObservation == null)
        {
            activationAutomatique = false;
            quitterEnReculant = false;
        }
        distanceContour = Mathf.Max(distanceContour, cameraJoueur.nearClipPlane + 0.1f);
        distanceCiel = Mathf.Max(distanceCiel, distanceContour * 4f);
        tangenteChamp = Mathf.Tan(champCiel * Mathf.Deg2Rad * 0.5f);

        materiauCiel = new Material(materiauBase) { name = "Ciel_Immersif_Runtime" };
        materiauCiel.SetTexture("_BaseMap", textureConstellation);
        materiauCiel.SetColor("_BaseColor", Color.white);
        materiauNoir = new Material(shaderVignette != null ? shaderVignette : materiauBase.shader)
        { name = "Contour_Oculaire_Runtime" };
        if (shaderVignette != null && (!materiauNoir.HasProperty("_RayonInterieur") ||
                                      !materiauNoir.HasProperty("_RayonExterieur")))
        {
            Echec("Dans Shader Vignette, assigner Observatoire/TelescopeVignetteXR, pas le shader du materiau de base.");
            return;
        }
        if (shaderVignette == null)
        {
            materiauNoir.CopyPropertiesFromMaterial(materiauBase);
            materiauNoir.SetTexture("_BaseMap", Texture2D.whiteTexture);
            materiauNoir.SetColor("_BaseColor", Color.black);
        }
        materiauReticule = new Material(materiauBase) { name = "Reticule_Immersif_Runtime" };
        materiauReticule.SetTexture("_BaseMap", Texture2D.whiteTexture);
        materiauReticule.SetColor("_BaseColor", Color.white);

        meshCiel = CreerCiel();
        ciel = AjouterRendu("Ciel_Immersif_Runtime", meshCiel, materiauCiel, null);
        if (nombreEtoilesDeFond > 0)
        {
            materiauEtoilesDeFond = new Material(materiauBase) { name = "Fond_Etoile_Runtime" };
            materiauEtoilesDeFond.SetTexture("_BaseMap", Texture2D.whiteTexture);
            materiauEtoilesDeFond.SetColor("_BaseColor", new Color(0.3f, 0.36f, 0.48f, 1f));
            meshEtoilesDeFond = CreerEtoilesDeFond();
            AjouterRendu("Etoiles_De_Fond_Runtime", meshEtoilesDeFond, materiauEtoilesDeFond, ciel.transform);
        }
        float rayonInterieur = distanceContour * tangenteChamp * ouverture * 2f;
        float rayonExterieur = distanceContour * Mathf.Tan(85f * Mathf.Deg2Rad);
        if (shaderVignette != null)
        {
            materiauNoir.SetFloat("_RayonInterieur", rayonInterieur);
            materiauNoir.SetFloat("_RayonExterieur", rayonInterieur + distanceContour * douceurVignette);
            meshContour = CreerPlanVignette(rayonExterieur, distanceContour);
        }
        else
            meshContour = CreerAnneau(rayonInterieur, rayonExterieur, distanceContour);
        contour = AjouterRendu("Contour_Oculaire_Runtime", meshContour, materiauNoir, cameraJoueur.transform);
        meshReticule = CreerAnneau(0f, tailleReticule * 0.5f, 0f);
        reticule = AjouterRendu("Reticule_Immersif_Runtime", meshReticule, materiauReticule,
                                contour.transform).transform;
        float profondeurReticule = distanceCiel - 0.5f;
        reticule.localPosition = new Vector3(0f, 0f, profondeurReticule);
        reticule.localScale = Vector3.one * (profondeurReticule / distanceContour);
        ciel.SetActive(false);
        contour.SetActive(false);
        pret = true;
    }

    private void Update()
    {
        if (!pret)
            return;
        if (forcerObservationPourTest && !observe)
            EntrerObservation();
        else if (!forcerObservationPourTest && forcagePrecedent && observe)
            QuitterObservation();
        forcagePrecedent = forcerObservationPourTest;

        float distance = pointObservation != null
            ? Vector3.Distance(cameraJoueur.transform.position, pointObservation.position) : float.PositiveInfinity;
        if (!observe)
        {
            if (attendreEloignement && distance > distanceSortie)
                attendreEloignement = false;
            if (activationAutomatique && pointObservation != null && !attendreEloignement)
            {
                Vector3 versTete = cameraJoueur.transform.position - pointObservation.position;
                if (distance <= distanceEntree && distance >= 0.08f &&
                    Vector3.Dot(versTete, pointObservation.forward) > 0f &&
                    Vector3.Angle(cameraJoueur.transform.forward, -pointObservation.forward) <= angleEntree)
                    EntrerObservation();
            }
            return;
        }

        if ((!forcerObservationPourTest && quitterEnReculant && distance > distanceSortie) ||
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (actionQuitter != null && actionQuitter.action != null &&
             actionQuitter.action.enabled && actionQuitter.action.WasPressedThisFrame()))
        {
            QuitterObservation();
            return;
        }
        int visee = TrouverEtoileVisee();
        materiauReticule.SetColor("_BaseColor", visee >= 0 ? new Color(1f, 0.78f, 0.34f) : Color.white);
        InputAction action = actionValider != null ? actionValider.action : null;
        if (action == null || !action.enabled)
        {
            if (!avertissementInput)
            {
                avertissementInput = true;
                Debug.LogWarning("ObservationTelescopeVR : vue active, mais action de gachette absente/desactivee. " +
                                 "Utiliser B/Y avec PriseTelescopeVR, l'action Quitter ou Echap pour sortir.", this);
            }
            return;
        }
        if (attendreRelachementGachette)
        {
            attendreRelachementGachette = action.IsPressed();
            return;
        }
        if (!maintienGachettePourQuitter)
        {
            if (action.WasPressedThisFrame() && visee >= 0 && !constellation.EstReussie)
                constellation.SelectionnerEtoile(visee);
            return;
        }
        if (action.WasPressedThisFrame())
        {
            appuiEnCours = true;
            debutAppui = Time.unscaledTime;
            etoileAuDebut = visee;
        }
        if (appuiEnCours && action.IsPressed() && Time.unscaledTime - debutAppui >= maintienPourQuitter)
        {
            QuitterObservation();
            return;
        }
        if (appuiEnCours && action.WasReleasedThisFrame())
        {
            appuiEnCours = false;
            if (Time.unscaledTime - debutAppui < maintienPourQuitter && visee >= 0 &&
                visee == etoileAuDebut && !constellation.EstReussie)
                constellation.SelectionnerEtoile(visee);
        }
    }

    private void LateUpdate()
    {
        if (observe && ciel != null && cameraJoueur != null)
            ciel.transform.position = cameraJoueur.transform.position;
    }

    [ContextMenu("Entrer en observation (Play)")]
    public void EntrerObservation()
    {
        if (!Application.isPlaying || !pret || observe || !isActiveAndEnabled)
            return;
        masqueAvant = cameraJoueur.cullingMask;
        fondAvant = cameraJoueur.clearFlags;
        couleurFondAvant = cameraJoueur.backgroundColor;
        farAvant = cameraJoueur.farClipPlane;
        canvasAvant = canvasConstellation.gameObject.activeSelf;
        cameraCaptureAvant = cameraConstellation.enabled;
        objetCameraAvant = cameraConstellation.gameObject.activeSelf;
        wrapAvant = textureConstellation.wrapMode;

        cameraConstellation.gameObject.SetActive(true);
        canvasConstellation.gameObject.SetActive(true);
        if (!cameraConstellation.gameObject.activeInHierarchy ||
            !canvasConstellation.gameObject.activeInHierarchy)
        {
            cameraConstellation.gameObject.SetActive(objetCameraAvant);
            canvasConstellation.gameObject.SetActive(canvasAvant);
            Debug.LogError("ObservationTelescopeVR : un parent du Canvas ou de la camera de capture est inactif.", this);
            return;
        }
        cameraConstellation.targetTexture = textureConstellation;
        textureConstellation.wrapMode = TextureWrapMode.Clamp;
        cameraConstellation.stereoTargetEye = StereoTargetEyeMask.None;
        cameraConstellation.enabled = true;

        Vector3 horizon = Vector3.ProjectOnPlane(cameraJoueur.transform.forward, Vector3.up);
        if (horizon.sqrMagnitude < 0.001f)
            horizon = Vector3.ProjectOnPlane(cameraJoueur.transform.up, Vector3.up);
        if (horizon.sqrMagnitude < 0.001f) horizon = Vector3.forward;
        orientationCiel = Quaternion.LookRotation(horizon, Vector3.up) *
                          Quaternion.Euler(-decalageConstellation.y, decalageConstellation.x, 0f);
        ciel.transform.SetPositionAndRotation(cameraJoueur.transform.position, orientationCiel);
        ciel.SetActive(true);
        contour.SetActive(true);
        cameraJoueur.cullingMask = 1 << couche;
        cameraJoueur.clearFlags = CameraClearFlags.SolidColor;
        cameraJoueur.backgroundColor = Color.black;
        cameraJoueur.farClipPlane = Mathf.Max(farAvant, distanceCiel + 1f);

        locomotionAvant = new bool[locomotionASuspendre.Length];
        locomotionModifiee = new bool[locomotionASuspendre.Length];
        var traites = new HashSet<GameObject>();
        for (int i = 0; i < locomotionASuspendre.Length; i++)
        {
            GameObject objet = locomotionASuspendre[i];
            if (objet == null || !traites.Add(objet) ||
                cameraJoueur.transform.IsChildOf(objet.transform) || transform.IsChildOf(objet.transform) ||
                (pointObservation != null && pointObservation.IsChildOf(objet.transform)) ||
                cameraConstellation.transform.IsChildOf(objet.transform) ||
                canvasConstellation.transform.IsChildOf(objet.transform))
                continue;
            locomotionAvant[i] = objet.activeSelf;
            locomotionModifiee[i] = true;
            objet.SetActive(false);
        }
        appuiEnCours = false;
        attendreRelachementGachette = actionValider != null && actionValider.action != null &&
                                      actionValider.action.enabled && actionValider.action.IsPressed();
        observe = true;
    }

    public void ConfigurerEntreeParPrise()
    {
        activationAutomatique = false;
        quitterEnReculant = false;
        maintienGachettePourQuitter = false;
    }

    [ContextMenu("Quitter l'observation (Play)")]
    public void QuitterObservation()
    {
        if (!observe)
            return;
        observe = false;
        forcerObservationPourTest = false;
        attendreEloignement = true;
        appuiEnCours = false;
        attendreRelachementGachette = false;
        if (cameraJoueur != null)
        {
            cameraJoueur.cullingMask = masqueAvant;
            cameraJoueur.clearFlags = fondAvant;
            cameraJoueur.backgroundColor = couleurFondAvant;
            cameraJoueur.farClipPlane = farAvant;
        }
        if (ciel != null) ciel.SetActive(false);
        if (contour != null) contour.SetActive(false);
        if (textureConstellation != null) textureConstellation.wrapMode = wrapAvant;
        if (canvasConstellation != null) canvasConstellation.gameObject.SetActive(canvasAvant);
        if (cameraConstellation != null)
        {
            cameraConstellation.enabled = cameraCaptureAvant;
            cameraConstellation.gameObject.SetActive(objetCameraAvant);
        }
        if (locomotionAvant != null)
            for (int i = 0; i < locomotionAvant.Length; i++)
                if (locomotionModifiee[i] && locomotionASuspendre[i] != null)
                    locomotionASuspendre[i].SetActive(locomotionAvant[i]);
    }

    private int TrouverEtoileVisee()
    {
        Vector3 direction = Quaternion.Inverse(orientationCiel) * cameraJoueur.transform.forward;
        if (direction.z <= 0.001f)
            return -1;
        Vector2 uv = new Vector2(0.5f + direction.x / direction.z / (2f * tangenteChamp),
                                0.5f + direction.y / direction.z / (2f * tangenteChamp));
        if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f)
            return -1;
        Vector2 pixel = new Vector2(uv.x * cameraConstellation.pixelWidth,
                                   uv.y * cameraConstellation.pixelHeight);
        for (int i = 0; i < etoiles.Length; i++)
            if (etoiles[i] != null && etoiles[i].isActiveAndEnabled && etoiles[i].IsInteractable() &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    etoiles[i].transform as RectTransform, pixel, cameraConstellation))
                return i;
        return -1;
    }

    private Mesh CreerCiel()
    {
        const int colonnes = 64;
        const int lignes = 32;
        var positions = new Vector3[(colonnes + 1) * (lignes + 1)];
        var uv = new Vector2[positions.Length];
        var triangles = new List<int>(colonnes * lignes * 12);
        for (int y = 0; y <= lignes; y++)
            for (int x = 0; x <= colonnes; x++)
            {
                int i = y * (colonnes + 1) + x;
                float longitude = ((float)x / colonnes * 2f - 1f) * Mathf.PI;
                float latitude = ((float)y / lignes - 0.5f) * Mathf.PI;
                Vector3 direction = new Vector3(Mathf.Sin(longitude) * Mathf.Cos(latitude),
                                                Mathf.Sin(latitude),
                                                Mathf.Cos(longitude) * Mathf.Cos(latitude));
                // Projection rectilineaire : le meme calcul est utilise pour la visee.
                // Hors champ, Clamp prolonge les pixels du bord ; l'arriere utilise le coin du ciel.
                uv[i] = direction.z > 0.001f
                    ? new Vector2(0.5f + direction.x / direction.z / (2f * tangenteChamp),
                                  0.5f + direction.y / direction.z / (2f * tangenteChamp))
                    : Vector2.zero;
                positions[i] = direction * distanceCiel;
                if (x < colonnes && y < lignes)
                {
                    int b = i + 1;
                    int c = i + colonnes + 1;
                    AjouterTriangle(triangles, i, c, b);
                    AjouterTriangle(triangles, b, c, c + 1);
                }
            }
        var mesh = new Mesh { name = "Ciel_Courbe", vertices = positions, uv = uv };
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreerAnneau(float interieur, float exterieur, float z)
    {
        const int divisions = 96;
        var positions = new Vector3[divisions * 2];
        var triangles = new List<int>(divisions * 12);
        for (int i = 0; i < divisions; i++)
        {
            float angle = i * Mathf.PI * 2f / divisions;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            positions[i * 2] = direction * interieur + Vector3.forward * z;
            positions[i * 2 + 1] = direction * exterieur + Vector3.forward * z;
            int suivant = (i + 1) % divisions;
            AjouterTriangle(triangles, i * 2, i * 2 + 1, suivant * 2);
            AjouterTriangle(triangles, suivant * 2, i * 2 + 1, suivant * 2 + 1);
        }
        var mesh = new Mesh { name = "Anneau_Oculaire", vertices = positions };
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private Mesh CreerEtoilesDeFond()
    {
        const int cotes = 6;
        var random = new System.Random(graineDuCiel);
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        float profondeur = distanceCiel - 0.2f;
        for (int n = 0; n < nombreEtoilesDeFond; n++)
        {
            float y = (float)(random.NextDouble() * 2.0 - 1.0);
            float angle = (float)(random.NextDouble() * Mathf.PI * 2f);
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            Vector3 direction = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
            // Garder le voisinage de la constellation lisible. Ces points restent decoratifs.
            if (direction.z > 0.001f)
            {
                float u = 0.5f + direction.x / direction.z / (2f * tangenteChamp);
                float v = 0.5f + direction.y / direction.z / (2f * tangenteChamp);
                if (u > 0.12f && u < 0.88f && v > 0.25f && v < 0.85f) continue;
            }
            Vector3 droite = Vector3.Cross(direction, Vector3.up);
            if (droite.sqrMagnitude < 0.001f) droite = Vector3.Cross(direction, Vector3.right);
            droite.Normalize();
            Vector3 haut = Vector3.Cross(droite, direction).normalized;
            float taille = profondeur * Mathf.Tan((float)(0.025 + random.NextDouble() * 0.04) * Mathf.Deg2Rad);
            int centre = vertices.Count;
            vertices.Add(direction * profondeur);
            for (int i = 0; i < cotes; i++)
            {
                float a = i * Mathf.PI * 2f / cotes;
                vertices.Add(direction * profondeur + (droite * Mathf.Cos(a) + haut * Mathf.Sin(a)) * taille);
                AjouterTriangle(triangles, centre, centre + 1 + i, centre + 1 + (i + 1) % cotes);
            }
        }
        var mesh = new Mesh { name = "Etoiles_De_Fond" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreerPlanVignette(float rayon, float z)
    {
        var mesh = new Mesh { name = "Plan_Vignette_Progressive" };
        mesh.vertices = new[] { new Vector3(-rayon, -rayon, z), new Vector3(-rayon, rayon, z),
                                new Vector3(rayon, rayon, z), new Vector3(rayon, -rayon, z) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AjouterTriangle(List<int> triangles, int a, int b, int c)
    {
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
        triangles.Add(a); triangles.Add(c); triangles.Add(b);
    }

    private GameObject AjouterRendu(string nom, Mesh mesh, Material materiau, Transform parent)
    {
        var objet = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer));
        objet.layer = couche;
        objet.transform.SetParent(parent, false);
        objet.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer rendu = objet.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        return objet;
    }

    private void OnDisable() => QuitterObservation();

    private void OnDestroy()
    {
        QuitterObservation();
        if (ciel != null) Destroy(ciel);
        if (contour != null) Destroy(contour);
        if (meshCiel != null) Destroy(meshCiel);
        if (meshContour != null) Destroy(meshContour);
        if (meshReticule != null) Destroy(meshReticule);
        if (meshEtoilesDeFond != null) Destroy(meshEtoilesDeFond);
        if (materiauCiel != null) Destroy(materiauCiel);
        if (materiauNoir != null) Destroy(materiauNoir);
        if (materiauReticule != null) Destroy(materiauReticule);
        if (materiauEtoilesDeFond != null) Destroy(materiauEtoilesDeFond);
    }

    private void OnDrawGizmosSelected()
    {
        if (pointObservation == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(pointObservation.position, distanceEntree);
        Gizmos.DrawLine(pointObservation.position, pointObservation.position + pointObservation.forward * 0.5f);
    }

    private void Echec(string message)
    {
        Debug.LogError("ObservationTelescopeVR : " + message, this);
        enabled = false;
    }
}
