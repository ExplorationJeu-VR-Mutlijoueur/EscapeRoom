using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Un recepteur reste actif tant qu'au moins un emetteur l'atteint.
/// L'etat expose permet ensuite de verifier les deux recepteurs ensemble.
/// </summary>
[DisallowMultipleComponent]
public sealed class RecepteurRayon : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Un voyant enfant du recepteur, sans collider. Ne pas assigner le recepteur lui-meme.")]
    private GameObject voyantActif;

    [SerializeField] private UnityEvent<bool> etatChange = new UnityEvent<bool>();

    private readonly HashSet<RayonLumineux> sources = new HashSet<RayonLumineux>();

    public bool EstActif { get; private set; }

    private void Awake()
    {
        if (voyantActif != null && voyantActif != gameObject)
            voyantActif.SetActive(false);
    }

    public void DefinirSource(RayonLumineux source, bool atteint)
    {
        if (source == null)
            return;

        if (atteint)
            sources.Add(source);
        else
            sources.Remove(source);

        AppliquerEtat(isActiveAndEnabled && sources.Count > 0);
    }

    private void AppliquerEtat(bool actif)
    {
        if (EstActif == actif)
            return;

        EstActif = actif;
        if (voyantActif != null && voyantActif != gameObject)
            voyantActif.SetActive(actif);

        etatChange.Invoke(actif);
    }

    private void OnDisable()
    {
        sources.Clear();
        AppliquerEtat(false);
    }
}
