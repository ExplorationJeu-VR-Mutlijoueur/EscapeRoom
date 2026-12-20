using UnityEngine;

[DisallowMultipleComponent]
public sealed class PorteCoulissanteVR : MonoBehaviour
{
    [Header("Les trois parties mobiles de la porte")]
    [SerializeField]
    private Transform[] partiesMobiles = new Transform[3];

    [Header("Repère fixe placé sur les gonds")]
    [SerializeField] private Transform pivotCharniere;

    [Header("Ouverture")]
    [SerializeField, Range(-180f, 180f)]
    private float angleOuverture = 90f;

    [SerializeField, Min(0.05f)]
    private float dureeOuverture = 1.2f;

    private float progression;
    private float angleDejaApplique;
    private bool ouvertureDemandee;

    public bool EstOuverte => progression >= 1f;

    private void Awake()
    {
        if (pivotCharniere == null ||
            partiesMobiles == null ||
            partiesMobiles.Length == 0)
        {
            SignalerErreur(
                "Assigner les parties mobiles et le repère des charnières."
            );
            return;
        }

        for (int i = 0; i < partiesMobiles.Length; i++)
        {
            Transform partie = partiesMobiles[i];

            if (partie == null)
            {
                SignalerErreur("Une partie mobile est manquante.");
                return;
            }

            if (pivotCharniere == partie ||
                pivotCharniere.IsChildOf(partie))
            {
                SignalerErreur(
                    "Le repère des charnières doit être extérieur "
                    + "aux parties mobiles."
                );
                return;
            }

            for (int j = 0; j < i; j++)
            {
                Transform autre = partiesMobiles[j];

                if (partie == autre ||
                    partie.IsChildOf(autre) ||
                    autre.IsChildOf(partie))
                {
                    string cause;

                    if (partie == autre)
                    {
                        cause = "Le meme objet est reference deux fois";
                    }
                    else if (partie.IsChildOf(autre))
                    {
                        cause = $"Element {i} est un enfant de Element {j}";
                    }
                    else
                    {
                        cause = $"Element {j} est un enfant de Element {i}";
                    }

                    SignalerErreur(
                        $"Sur {name} : {cause}.\n" +
                        $"Element {j} : {autre.name}\n" +
                        $"Element {i} : {partie.name}"
                    );
                    return;
                }
            }
        }
    }

    [ContextMenu("Tester l'ouverture (Play)")]
    public void Ouvrir()
    {
        if (!Application.isPlaying || !enabled)
            return;

        ouvertureDemandee = true;
    }

    private void Update()
    {
        if (!ouvertureDemandee || EstOuverte)
            return;

        progression = Mathf.Min(
            1f,
            progression +
            Time.deltaTime / Mathf.Max(0.05f, dureeOuverture)
        );

        float interpolation =
            Mathf.SmoothStep(0f, 1f, progression);

        float angleCible = angleOuverture * interpolation;
        float variationAngle = angleCible - angleDejaApplique;

        Vector3 point = pivotCharniere.position;
        Vector3 axe = pivotCharniere.up;

        foreach (Transform partie in partiesMobiles)
        {
            partie.RotateAround(point, axe, variationAngle);
        }

        angleDejaApplique = angleCible;
    }

    private void SignalerErreur(string message)
    {
        Debug.LogError("PorteCoulissanteVR : " + message, this);
        enabled = false;
    }
}