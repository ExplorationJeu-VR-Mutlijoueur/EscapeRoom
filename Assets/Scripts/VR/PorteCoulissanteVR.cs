using UnityEngine;

/// <summary>
/// Deplace un panneau depuis sa position locale au demarrage.
/// L'objet portant ce composant reste actif pendant l'ouverture.
/// </summary>
[DisallowMultipleComponent]
public sealed class PorteCoulissanteVR : MonoBehaviour
{
    [SerializeField] private Transform panneau;
    [SerializeField] private Vector3 deplacementLocal = new Vector3(0f, 2.3f, 0f);
    [SerializeField, Min(0.05f)] private float dureeOuverture = 1.2f;

    private Vector3 positionFermee;
    private float progression;
    private bool ouvertureDemandee;
    private bool initialisee;

    public bool EstOuverte => progression >= 1f;

    private void Awake()
    {
        Initialiser();
    }

    public void Ouvrir()
    {
        Initialiser();
        ouvertureDemandee = true;
    }

    private void Update()
    {
        if (!ouvertureDemandee || EstOuverte)
            return;

        progression = Mathf.Min(1f, progression + Time.deltaTime / Mathf.Max(0.05f, dureeOuverture));
        float interpolation = Mathf.SmoothStep(0f, 1f, progression);
        panneau.localPosition = Vector3.Lerp(positionFermee, positionFermee + deplacementLocal, interpolation);
    }

    private void Initialiser()
    {
        if (initialisee)
            return;

        if (panneau == null)
            panneau = transform;
        positionFermee = panneau.localPosition;
        initialisee = true;
    }
}
