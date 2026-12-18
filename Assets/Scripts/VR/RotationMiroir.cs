using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Rotation locale d'un pivot de miroir, par crans autour de son axe Y.
/// Les boutons UI peuvent appeler TournerGauche et TournerDroite.
/// </summary>
[DisallowMultipleComponent]
public sealed class RotationMiroir : MonoBehaviour
{
    [SerializeField, Range(4, 72)]
    [Tooltip("24 positions correspondent a des crans de 15 degres.")]
    private int nombrePositions = 24;

    [SerializeField]
    private UnityEvent<int> positionChangee = new UnityEvent<int>();

    private Quaternion rotationInitiale;

    public int PositionActuelle { get; private set; }

    private void Awake()
    {
        rotationInitiale = transform.localRotation;
    }

    public void TournerGauche()
    {
        DefinirPosition(PositionActuelle - 1);
    }

    public void TournerDroite()
    {
        DefinirPosition(PositionActuelle + 1);
    }

    // Point d'entree pour appliquer une position connue, notamment depuis le reseau.
    // Ce composant ne realise pas la synchronisation multijoueur lui-meme.
    public void DefinirPosition(int position)
    {
        int totalPositions = Mathf.Max(2, nombrePositions);
        int nouvellePosition = ((position % totalPositions) + totalPositions) % totalPositions;

        if (nouvellePosition == PositionActuelle)
            return;

        PositionActuelle = nouvellePosition;
        float angle = 360f * PositionActuelle / totalPositions;
        transform.localRotation = rotationInitiale * Quaternion.AngleAxis(angle, Vector3.up);

        positionChangee.Invoke(PositionActuelle);
    }
}
