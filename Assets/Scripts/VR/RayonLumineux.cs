using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class RayonLumineux : MonoBehaviour
{
    [Header("Affichage")]
    [SerializeField] private LineRenderer trace;
    [SerializeField, Min(0.1f)] private float distanceMax = 50f;
    [SerializeField]
    private LayerMask couchesCollision =
        Physics.DefaultRaycastLayers;

    [Header("Centres des miroirs : 1, 2, 3")]
    [SerializeField]
    private Transform[] centresMiroirs =
        new Transform[3];

    [SerializeField] private Transform centreRecepteur;

    [Header("Tolerance de direction horizontale")]
    [SerializeField, Range(0.1f, 15f)]
    private float toleranceAngle = 3f;

    private readonly List<Vector3> points =
        new List<Vector3>(5);

    private readonly RaycastHit[] impacts =
        new RaycastHit[128];

    private readonly RotationMiroir[] miroirs =
        new RotationMiroir[3];

    private RecepteurRayon recepteur;
    private RecepteurRayon recepteurActuel;
    private bool avertissementCollisions;

    private void Awake()
    {
        if (trace == null)
            trace = GetComponentInChildren<LineRenderer>(true);

        if (trace != null)
        {
            trace.useWorldSpace = true;
            trace.loop = false;
            trace.positionCount = 0;
        }
    }

    private void Start()
    {
        if (!ConfigurerReferences())
        {
            Debug.LogError(
                "RayonLumineux : assigner le trace, trois centres " +
                "distincts avec RotationMiroir sur leurs parents, " +
                "et un centre de recepteur avec RecepteurRayon " +
                "sur son parent.",
                this
            );

            enabled = false;
        }
    }

    private bool ConfigurerReferences()
    {
        if (trace == null ||
            centresMiroirs == null ||
            centresMiroirs.Length != 3 ||
            centreRecepteur == null)
        {
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            if (centresMiroirs[i] == null)
                return false;

            miroirs[i] = centresMiroirs[i]
                .GetComponentInParent<RotationMiroir>();

            if (miroirs[i] == null ||
                centreRecepteur.IsChildOf(miroirs[i].transform))
            {
                return false;
            }

            for (int j = 0; j < i; j++)
            {
                if (miroirs[i] == miroirs[j])
                    return false;
            }
        }

        recepteur = centreRecepteur
            .GetComponentInParent<RecepteurRayon>();

        return recepteur != null;
    }

    private bool ReferencesActives()
    {
        if (trace == null ||
            centreRecepteur == null ||
            !centreRecepteur.gameObject.activeInHierarchy ||
            recepteur == null ||
            !recepteur.isActiveAndEnabled)
        {
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            if (centresMiroirs[i] == null ||
                !centresMiroirs[i].gameObject.activeInHierarchy ||
                miroirs[i] == null ||
                !miroirs[i].isActiveAndEnabled)
            {
                return false;
            }
        }

        return true;
    }

    private void LateUpdate()
    {
        if (!ReferencesActives())
        {
            ActualiserRecepteur(null);

            if (trace != null)
                trace.positionCount = 0;

            return;
        }

        Physics.SyncTransforms();

        points.Clear();
        points.Add(transform.position);

        bool reussi = CalculerParcours();

        ActualiserRecepteur(reussi ? recepteur : null);

        trace.positionCount = points.Count;

        for (int i = 0; i < points.Count; i++)
            trace.SetPosition(i, points[i]);
    }

    private bool CalculerParcours()
    {
        float reste = Mathf.Max(0f, distanceMax);

        // L'emetteur fixe vise le centre du premier miroir.
        if (!RejoindreCentre(
                transform.position,
                centresMiroirs[0].position,
                null,
                miroirs[0].transform,
                ref reste))
        {
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            Vector3 centre = centresMiroirs[i].position;

            Vector3 precedent = i == 0
                ? transform.position
                : centresMiroirs[i - 1].position;

            Transform suivant = i < 2
                ? centresMiroirs[i + 1]
                : centreRecepteur;

            Transform racineSuivante = i < 2
                ? miroirs[i + 1].transform
                : recepteur.transform;

            // Le reglage du joueur est compare en vue de dessus.
            Vector3 entree = Horizontale(centre - precedent);

            Vector3 normale =
                Horizontale(centresMiroirs[i].forward);

            Vector3 versCible =
                Horizontale(suivant.position - centre);

            if (entree == Vector3.zero ||
                normale == Vector3.zero ||
                versCible == Vector3.zero)
            {
                return false;
            }

            Vector3 sortie =
                Vector3.Reflect(entree, normale).normalized;

            if (Vector3.Angle(sortie, versCible) > toleranceAngle)
            {
                DessinerFinLibre(
                    centre,
                    sortie,
                    reste,
                    miroirs[i].transform
                );

                return false;
            }

            // Bonne direction : raccord au centre reel en 3D.
            if (!RejoindreCentre(
                    centre,
                    suivant.position,
                    miroirs[i].transform,
                    racineSuivante,
                    ref reste))
            {
                return false;
            }
        }

        return true;
    }

    private bool RejoindreCentre(
        Vector3 depart,
        Vector3 arrivee,
        Transform racineDepart,
        Transform racineArrivee,
        ref float reste)
    {
        Vector3 trajet = arrivee - depart;
        float longueur = trajet.magnitude;

        if (longueur < 0.001f || reste <= 0f)
            return false;

        Vector3 direction = trajet / longueur;
        float portee = Mathf.Min(longueur, reste);

        if (PremierObstacle(
                depart,
                direction,
                portee,
                racineDepart,
                racineArrivee,
                out Vector3 impact))
        {
            points.Add(impact);
            return false;
        }

        points.Add(depart + direction * portee);

        reste = Mathf.Max(0f, reste - portee);

        return portee >= longueur;
    }

    private void DessinerFinLibre(
        Vector3 depart,
        Vector3 direction,
        float distance,
        Transform racineDepart)
    {
        if (distance <= 0f)
            return;

        PremierObstacle(
            depart,
            direction,
            distance,
            racineDepart,
            null,
            out Vector3 fin
        );

        points.Add(fin);
    }

    private bool PremierObstacle(
        Vector3 depart,
        Vector3 direction,
        float distance,
        Transform ignorerA,
        Transform ignorerB,
        out Vector3 point)
    {
        point = depart + direction * distance;

        int nombre = Physics.RaycastNonAlloc(
            depart,
            direction,
            impacts,
            distance,
            couchesCollision,
            QueryTriggerInteraction.Ignore
        );

        // Un tableau plein ne garantit pas les impacts les plus proches.
        if (nombre == impacts.Length)
        {
            point = depart;

            if (!avertissementCollisions)
            {
                avertissementCollisions = true;

                Debug.LogWarning(
                    "RayonLumineux : trop de colliders sur le trajet. " +
                    "Verifier Couches Collision.",
                    this
                );
            }

            return true;
        }

        float plusProche = float.PositiveInfinity;

        for (int i = 0; i < nombre; i++)
        {
            Transform objet = impacts[i].collider.transform;

            if ((ignorerA != null && objet.IsChildOf(ignorerA)) ||
                (ignorerB != null && objet.IsChildOf(ignorerB)))
            {
                continue;
            }

            if (impacts[i].distance < plusProche)
            {
                plusProche = impacts[i].distance;
                point = impacts[i].point;
            }
        }

        return !float.IsPositiveInfinity(plusProche);
    }

    private static Vector3 Horizontale(Vector3 direction)
    {
        direction.y = 0f;
        return direction.normalized;
    }

    private void ActualiserRecepteur(RecepteurRayon cible)
    {
        if (recepteurActuel != cible)
        {
            if (recepteurActuel != null)
                recepteurActuel.DefinirSource(this, false);

            recepteurActuel = cible;

            if (cible != null)
            {
                Debug.Log(
                    "Rayon : trois miroirs valides, recepteur atteint.",
                    this
                );
            }
        }

        if (recepteurActuel != null)
            recepteurActuel.DefinirSource(this, true);
    }

    private void OnDisable()
    {
        ActualiserRecepteur(null);

        if (trace != null)
            trace.positionCount = 0;
    }
}