using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
[DisallowMultipleComponent]
public sealed class VoyantPorteVR : MonoBehaviour
{
    [SerializeField] private Material materiauRouge;
    [SerializeField] private Material materiauVert;

    [SerializeField, Min(0)]
    private int indexMateriau = 0;

    private MeshRenderer surface;

    public bool EstReussi { get; private set; }

    public bool EstConfigure
    {
        get
        {
            if (surface == null)
                surface = GetComponent<MeshRenderer>();

            return surface != null &&
                   materiauRouge != null &&
                   materiauVert != null &&
                   indexMateriau >= 0 &&
                   indexMateriau < surface.sharedMaterials.Length;
        }
    }

    private void Awake()
    {
        DefinirEtat(EstReussi);
    }

    public void DefinirEtat(bool reussi)
    {
        if (!EstConfigure)
        {
            Debug.LogError(
                "VoyantPorteVR : vérifier les matériaux et leur index sur "
                + gameObject.name,
                this
            );

            return;
        }

        EstReussi = reussi;

        Material[] materiaux = surface.sharedMaterials;

        materiaux[indexMateriau] = reussi
            ? materiauVert
            : materiauRouge;

        surface.sharedMaterials = materiaux;
    }
}