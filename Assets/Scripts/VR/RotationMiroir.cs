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

    [SerializeField]
    private UnityEvent<int> positionChangee =
        new UnityEvent<int>();

    private Quaternion rotationInitiale;

    public int PositionActuelle { get; private set; }

    private void Awake()
    {
        // La rotation enregistree dans la scene est la solution.
        rotationInitiale = transform.rotation;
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
        int total = Mathf.Clamp(nombrePositions, 4, 72);

        int nouvellePosition =
            ((position % total) + total) % total;

        if (nouvellePosition == PositionActuelle)
            return;

        PositionActuelle = nouvellePosition;

        float angle =
            360f * PositionActuelle / total;

        transform.rotation =
            Quaternion.AngleAxis(angle, Vector3.up)
            * rotationInitiale;

        positionChangee.Invoke(PositionActuelle);
    }
}