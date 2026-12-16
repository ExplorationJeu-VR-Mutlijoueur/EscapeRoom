using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Prototype local : lentille circulaire, visee avec la tete et validation
/// avec une InputAction de type Button. Reutilise ConstellationVR sans le modifier.
/// Le +Z de cet objet doit pointer vers l'observateur. Echelle monde : 1,1,1.
/// </summary>
[DisallowMultipleComponent]
public sealed class OculaireTelescopeVR : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera cameraJoueur;
    [SerializeField] private Camera cameraConstellation;
    [SerializeField] private RenderTexture textureConstellation;
    [Tooltip("Materiau URP/Unlit reference dans le projet pour conserver le shader dans le build.")]
    [SerializeField] private Material materiauBase;
    [SerializeField] private Canvas canvasConstellation;
    [SerializeField] private ConstellationVR constellation;
    [Tooltip("Meme ordre que dans ConstellationVR : A, B, C, D, E.")]
    [SerializeField] private Button[] etoiles = new Button[5];
    [Tooltip("Action Button liee a la gachette, deja activee par votre Input Action Manager.")]
    [SerializeField] private InputActionReference actionValider;

    [Header("Observation (metres et degres)")]
    [SerializeField, Min(0.04f)] private float diametreLentille = 0.18f;
    [SerializeField, Min(0.01f)] private float distanceMin = 0.10f;
    [SerializeField, Min(0.05f)] private float distanceMax = 0.45f;
    [SerializeField, Range(5f, 85f)] private float angleMax = 40f;
    [SerializeField, Min(0.001f)] private float diametreReticule = 0.003f;

    private Mesh disque;
    private Material materiauLentille;
    private Material materiauReticule;
    private MeshRenderer lentille;
    private Transform reticule;
    private bool observe;
    private bool avertissementAction;
    private bool configure;

    private void Awake()
    {
        if (cameraJoueur == null || cameraConstellation == null ||
            cameraJoueur == cameraConstellation || textureConstellation == null || materiauBase == null ||
            canvasConstellation == null || constellation == null ||
            actionValider == null || actionValider.action == null ||
            etoiles == null || etoiles.Length != 5 ||
            transform.IsChildOf(canvasConstellation.transform))
        {
            Echec("Verifier les references, les cinq boutons et l'action de gachette. " +
                  "L'oculaire doit etre en dehors du Canvas source.");
            return;
        }

        for (int i = 0; i < etoiles.Length; i++)
        {
            if (etoiles[i] == null || !etoiles[i].transform.IsChildOf(canvasConstellation.transform))
            {
                Echec("Chaque bouton doit etre un enfant du Canvas source.");
                return;
            }
            for (int j = 0; j < i; j++)
                if (etoiles[i] == etoiles[j])
                {
                    Echec("Les cinq boutons doivent etre distincts.");
                    return;
                }
        }

        if (!materiauBase.HasProperty("_BaseMap") || !materiauBase.HasProperty("_BaseColor"))
        {
            Echec("Assigner un materiau Universal Render Pipeline/Unlit dans Materiau Base.");
            return;
        }

        disque = CreerDisque();
        materiauLentille = new Material(materiauBase) { name = "Oculaire_Runtime" };
        materiauLentille.SetTexture("_BaseMap", textureConstellation);
        materiauLentille.SetColor("_BaseColor", Color.black);
        materiauReticule = new Material(materiauBase) { name = "Reticule_Runtime" };
        materiauReticule.SetTexture("_BaseMap", Texture2D.whiteTexture);
        materiauReticule.SetColor("_BaseColor", Color.white);

        lentille = AjouterDisque("Lentille_Runtime", diametreLentille, materiauLentille);
        MeshRenderer viseur = AjouterDisque("Reticule_Runtime", diametreReticule, materiauReticule);
        reticule = viseur.transform;
        reticule.gameObject.SetActive(false);

        cameraConstellation.targetTexture = textureConstellation;
        cameraConstellation.stereoTargetEye = StereoTargetEyeMask.None;
        cameraConstellation.enabled = false;
        canvasConstellation.gameObject.SetActive(false);
        configure = true;

        Vector3 echelle = transform.lossyScale;
        if ((echelle - Vector3.one).sqrMagnitude > 0.0001f)
            Debug.LogWarning("OculaireTelescopeVR : garder l'echelle monde de l'oculaire a 1,1,1.", this);
    }

    private void Update()
    {
        if (!configure)
            return;

        Vector3 versJoueur = cameraJoueur.transform.position - transform.position;
        float distance = versJoueur.magnitude;
        bool proche = Vector3.Dot(versJoueur, transform.forward) > 0f &&
                      distance >= distanceMin && distance <= distanceMax &&
                      Vector3.Angle(cameraJoueur.transform.forward, -transform.forward) <= angleMax;
        DefinirObservation(proche);
        reticule.gameObject.SetActive(false);
        if (!observe)
            return;

        InputAction action = actionValider.action;
        if (!action.enabled && !avertissementAction)
        {
            avertissementAction = true;
            Debug.LogWarning("OculaireTelescopeVR : l'action de gachette est desactivee. " +
                             "Verifier l'Input Action Manager existant.", this);
        }

        var plan = new Plane(transform.forward, transform.position);
        var rayon = new Ray(cameraJoueur.transform.position, cameraJoueur.transform.forward);
        if (!plan.Raycast(rayon, out float entree))
            return;

        Vector3 point = transform.InverseTransformPoint(rayon.GetPoint(entree));
        float rayonLentille = diametreLentille * 0.5f;
        if (point.x * point.x + point.y * point.y > rayonLentille * rayonLentille)
            return;

        reticule.localPosition = new Vector3(point.x, point.y, 0.001f);
        reticule.gameObject.SetActive(true);

        if (!action.enabled || !action.WasPressedThisFrame() || constellation.EstReussie)
            return;

        // Le +Z regarde l'observateur : inverser X pour eviter une image miroir.
        Vector2 uv = new Vector2(0.5f - point.x / diametreLentille,
                                 point.y / diametreLentille + 0.5f);
        Vector2 pixel = new Vector2(uv.x * cameraConstellation.pixelWidth,
                                    uv.y * cameraConstellation.pixelHeight);
        for (int i = 0; i < etoiles.Length; i++)
        {
            Button bouton = etoiles[i];
            if (bouton == null || !bouton.isActiveAndEnabled || !bouton.IsInteractable())
                continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(
                    bouton.transform as RectTransform, pixel, cameraConstellation))
            {
                constellation.SelectionnerEtoile(i);
                break;
            }
        }
    }

    private void DefinirObservation(bool actif)
    {
        if (observe == actif)
            return;
        observe = actif;
        canvasConstellation.gameObject.SetActive(actif);
        cameraConstellation.enabled = actif;
        materiauLentille.SetColor("_BaseColor", actif ? Color.white : Color.black);
    }

    private MeshRenderer AjouterDisque(string nom, float diametre, Material materiau)
    {
        var objet = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer));
        objet.layer = gameObject.layer;
        objet.transform.SetParent(transform, false);
        objet.transform.localScale = new Vector3(diametre, diametre, 1f);
        objet.GetComponent<MeshFilter>().sharedMesh = disque;
        MeshRenderer rendu = objet.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        return rendu;
    }

    private static Mesh CreerDisque()
    {
        const int nombre = 64;
        var sommets = new Vector3[nombre + 1];
        var normales = new Vector3[nombre + 1];
        var uv = new Vector2[nombre + 1];
        var triangles = new int[nombre * 6];
        uv[0] = new Vector2(0.5f, 0.5f);
        normales[0] = Vector3.forward;
        for (int i = 0; i < nombre; i++)
        {
            float angle = i * Mathf.PI * 2f / nombre;
            Vector2 p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.5f;
            sommets[i + 1] = new Vector3(p.x, p.y, 0f);
            uv[i + 1] = new Vector2(0.5f - p.x, p.y + 0.5f);
            normales[i + 1] = Vector3.forward;
            int suivant = (i + 1) % nombre + 1;
            int t = i * 6;
            triangles[t] = 0;
            triangles[t + 1] = i + 1;
            triangles[t + 2] = suivant;
            triangles[t + 3] = 0;
            triangles[t + 4] = suivant;
            triangles[t + 5] = i + 1;
        }
        var mesh = new Mesh { name = "Disque_Oculaire_Runtime", vertices = sommets, normals = normales,
                              uv = uv, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    private void OnDisable()
    {
        if (!configure)
            return;
        DefinirObservation(false);
        if (reticule != null)
            reticule.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (materiauLentille != null) Destroy(materiauLentille);
        if (materiauReticule != null) Destroy(materiauReticule);
        if (disque != null) Destroy(disque);
    }

    private void Echec(string message)
    {
        Debug.LogError("OculaireTelescopeVR : " + message, this);
        enabled = false;
    }
}
