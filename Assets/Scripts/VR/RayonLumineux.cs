using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Calcule un rayon et ses rebonds sur les colliders appartenant a un
/// RotationMiroir. Le LineRenderer peut etre masque sans arreter le calcul.
/// </summary>
[DisallowMultipleComponent]
public sealed class RayonLumineux : MonoBehaviour
{
    [SerializeField] private LineRenderer trace;
    [SerializeField, Min(0.1f)] private float distanceMax = 12f;
    [SerializeField, Range(0, 8)] private int rebondsMax = 4;
    [SerializeField] private LayerMask couchesCollision = Physics.DefaultRaycastLayers;

    private const float DecalageApresImpact = 0.002f;
    private readonly List<Vector3> points = new List<Vector3>(10);
    private RecepteurRayon recepteurActuel;

    private void Awake()
    {
        if (trace == null)
            trace = GetComponentInChildren<LineRenderer>(true);

        if (trace != null)
        {
            trace.useWorldSpace = true;
            trace.loop = false;
        }
    }

    private void LateUpdate()
    {
        // Les boutons peuvent avoir tourne un collider pendant cette image.
        Physics.SyncTransforms();

        Vector3 origine = transform.position;
        Vector3 direction = transform.forward;
        float distanceRestante = Mathf.Max(0f, distanceMax);
        RecepteurRayon cible = null;

        points.Clear();
        points.Add(origine);

        // Un dernier segment reste possible apres le dernier rebond.
        for (int rebond = 0; rebond <= rebondsMax && distanceRestante > 0f; rebond++)
        {
            if (!Physics.Raycast(origine, direction, out RaycastHit impact,
                    distanceRestante, couchesCollision, QueryTriggerInteraction.Ignore))
            {
                points.Add(origine + direction * distanceRestante);
                break;
            }

            points.Add(impact.point);
            distanceRestante -= impact.distance;

            RecepteurRayon candidat = impact.collider.GetComponentInParent<RecepteurRayon>();
            if (candidat != null && candidat.isActiveAndEnabled)
            {
                cible = candidat;
                break;
            }

            RotationMiroir miroir = impact.collider.GetComponentInParent<RotationMiroir>();
            if (miroir == null || rebond >= rebondsMax)
                break; // Un obstacle ordinaire arrete le rayon.

            direction = Vector3.Reflect(direction, impact.normal).normalized;
            origine = impact.point + direction * DecalageApresImpact;
            distanceRestante = Mathf.Max(0f, distanceRestante - DecalageApresImpact);
        }

        ActualiserRecepteur(cible);

        if (trace != null)
        {
            trace.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++)
                trace.SetPosition(i, points[i]);
        }
    }

    private void ActualiserRecepteur(RecepteurRayon cible)
    {
        if (recepteurActuel != cible)
        {
            if (recepteurActuel != null)
                recepteurActuel.DefinirSource(this, false);

            recepteurActuel = cible;
        }

        // Cet appel est sans effet supplementaire si la source est deja presente.
        // Il permet aussi de reactiver correctement un recepteur apres une pause.
        if (recepteurActuel != null)
            recepteurActuel.DefinirSource(this, true);
    }

    private void OnDisable()
    {
        if (recepteurActuel != null)
            recepteurActuel.DefinirSource(this, false);

        recepteurActuel = null;
        if (trace != null)
            trace.positionCount = 0;
    }
}
