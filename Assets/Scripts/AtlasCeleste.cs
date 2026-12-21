using UnityEngine;
using UnityEngine.Rendering;

// The artwork follows the open book's original spine and raised page edges.
[ExecuteAlways]
public sealed class AtlasCeleste : MonoBehaviour
{
    [SerializeField] Transform livre;
    [SerializeField] Texture2D[] planches;
    [SerializeField] Shader papier;

    GameObject feuilles;
    Mesh surface;
    Material encre;
    int page;

    void OnEnable()
    {
        if (!livre || !papier || planches == null || planches.Length == 0) return;
        feuilles = new GameObject("Feuillets de l’atlas") { hideFlags = HideFlags.HideAndDontSave };
        feuilles.transform.SetParent(livre, false);
        const int bandes = 48;
        var points = new Vector3[(bandes + 1) * 2];
        var uv = new Vector2[points.Length];
        var indices = new int[bandes * 6];
        for (int i = 0; i <= bandes; i++)
        {
            float u = (float)i / bandes;
            float z = (u - 0.5f) * 1.01f;
            float y = 0.082f + 0.036f * (1f - Mathf.Exp(-Mathf.Abs(z) * 22f)) + 0.006f * Mathf.Abs(z);
            points[2*i] = new Vector3(-0.303f,y,z);
            points[2*i+1] = new Vector3(0.303f,y,z);
            uv[2*i] = new Vector2(u,0);
            uv[2*i+1] = new Vector2(u,1);
            if (i == bandes) continue;
            int v = i * 2, t = i * 6;
            indices[t] = v; indices[t+1] = v+2; indices[t+2] = v+1;
            indices[t+3] = v+2; indices[t+4] = v+3; indices[t+5] = v+1;
        }
        surface = new Mesh { name = "Papier relié", hideFlags = HideFlags.HideAndDontSave };
        surface.vertices = points;
        surface.uv = uv;
        surface.triangles = indices;
        surface.RecalculateNormals();
        surface.RecalculateBounds();
        feuilles.AddComponent<MeshFilter>().sharedMesh = surface;
        var rendu = feuilles.AddComponent<MeshRenderer>();
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        encre = new Material(papier) { hideFlags = HideFlags.HideAndDontSave };
        rendu.sharedMaterial = encre;
        AfficherPage(0);
    }

    public void Feuilleter(Ray rayon)
    {
        if (!feuilles) return;
        var plan = new Plane(livre.up, livre.TransformPoint(new Vector3(0,0.115f,0)));
        if (!plan.Raycast(rayon, out float distance) || distance > 2.3f) return;
        Vector3 p = livre.InverseTransformPoint(rayon.GetPoint(distance));
        if (Mathf.Abs(p.x) <= 0.32f && Mathf.Abs(p.z) <= 0.52f)
            AfficherPage(page + (p.z >= 0 ? 1 : -1));
    }

    void AfficherPage(int index)
    {
        page = (index + planches.Length) % planches.Length;
        encre.SetTexture("_BaseMap", planches[page]);
    }

    void OnDisable()
    {
        Liberer(feuilles);
        Liberer(surface);
        Liberer(encre);
    }

    static void Liberer(Object objet)
    {
        if (!objet) return;
        if (Application.isPlaying) Destroy(objet);
        else DestroyImmediate(objet);
    }
}
