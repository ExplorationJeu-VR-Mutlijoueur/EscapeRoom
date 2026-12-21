using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class RotationMiroir : MonoBehaviour
{
    [Header("Reglage")]
    [SerializeField, Range(4, 72)]
    private int nombrePositions = 24;

    [SerializeField, Min(0)]
    private int positionDepart = 3;

    [Header("Calibrage du parcours")]
    [SerializeField] private Transform centreRayon;
    [SerializeField] private Transform pointPrecedent;
    [SerializeField] private Transform pointSuivant;

    [SerializeField]
    private UnityEvent<int> positionChangee =
        new UnityEvent<int>();

    private Quaternion rotationInitiale;
    private Vector3 positionInitiale;
    private Vector3 centreFixe;
    private bool pret;

    public int PositionActuelle { get; private set; } = -1;

    private void Awake()
    {
        if (centreRayon == null ||
            pointPrecedent == null ||
            pointSuivant == null ||
            centreRayon == transform ||
            !centreRayon.IsChildOf(transform) ||
            pointPrecedent.IsChildOf(transform) ||
            pointSuivant.IsChildOf(transform))
        {
            SignalerErreur(
                "Assigner un centre enfant du miroir, " +
                "et deux points exterieurs a ce miroir."
            );
            return;
        }

        Vector3 entree = Horizontale(
            centreRayon.position - pointPrecedent.position
        );

        Vector3 sortie = Horizontale(
            pointSuivant.position - centreRayon.position
        );

        Vector3 normaleActuelle =
            Horizontale(centreRayon.forward);

        if (entree == Vector3.zero ||
            sortie == Vector3.zero ||
            normaleActuelle == Vector3.zero)
        {
            SignalerErreur(
                "Verifier les positions des points et " +
                "l'orientation du centre : son axe Z " +
                "ne doit pas etre vertical."
            );
            return;
        }

        // Normale qui reflechit l'entree vers la sortie.
        Vector3 normaleVoulue = entree - sortie;

        if (normaleVoulue.sqrMagnitude < 0.000001f)
            normaleVoulue = Vector3.Cross(Vector3.up, entree);

        normaleVoulue.Normalize();

        float correction = Vector3.SignedAngle(
            normaleActuelle, normaleVoulue, Vector3.up
        );

        // Une normale et son oppose donnent la meme reflexion.
        if (correction > 90f)
            correction -= 180f;
        else if (correction < -90f)
            correction += 180f;

        centreFixe = centreRayon.position;

        transform.RotateAround(
            centreFixe, Vector3.up, correction
        );

        // Corriger les petites erreurs numeriques de position.
        transform.position += centreFixe - centreRayon.position;

        rotationInitiale = transform.rotation;
        positionInitiale = transform.position;
        pret = true;
    }

    private void Start()
    {
        DefinirPosition(positionDepart);
    }

    public void TournerGauche()
    {
        DefinirPosition(PositionActuelle - 1);
    }

    public void TournerDroite()
    {
        DefinirPosition(PositionActuelle + 1);
    }

    public void DefinirPosition(int position)
    {
        if (!pret)
            return;

        int total = Mathf.Clamp(nombrePositions, 4, 72);

        int nouvellePosition =
            ((position % total) + total) % total;

        if (nouvellePosition == PositionActuelle)
            return;

        Quaternion decalage = Quaternion.AngleAxis(
            360f * nouvellePosition / total,
            Vector3.up
        );

        transform.SetPositionAndRotation(
            centreFixe + decalage * (positionInitiale - centreFixe),
            decalage * rotationInitiale
        );

        PositionActuelle = nouvellePosition;
        positionChangee.Invoke(PositionActuelle);
    }

    private static Vector3 Horizontale(Vector3 direction)
    {
        direction.y = 0f;
        return direction.normalized;
    }

    private void SignalerErreur(string message)
    {
        Debug.LogError(
            "[Miroir] " + name + " : " + message,
            this
        );

        enabled = false;
    }
}