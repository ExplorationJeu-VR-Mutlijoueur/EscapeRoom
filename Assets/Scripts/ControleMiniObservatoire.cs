using UnityEngine;

public class ControleMiniObservatoire : MonoBehaviour
{
    public GameObject BoutCanon;
    private LineRenderer lineRenderer;
    [SerializeField] private LayerMask layerDecor;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();

        if (lineRenderer == null) return;

        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
    }

    // Update is called once per frame
    void Update()
    {
        Laser();
    }

    public void Laser()
    {
        if (BoutCanon == null || lineRenderer == null) return;

        Vector3 origine = BoutCanon.transform.position;
        Vector3 direction = BoutCanon.transform.forward;

        lineRenderer.SetPosition(0, origine);

        if (Physics.Raycast(
            origine,
            direction,
            out RaycastHit infoCollision,
            50f,
            layerDecor))
        {
            lineRenderer.SetPosition(1, infoCollision.point);

            Debug.DrawRay(origine, direction * infoCollision.distance, Color.red, 0f, false);
        }
        else
        {
            lineRenderer.SetPosition(1, origine + direction * 50f);

            Debug.DrawRay(origine, direction * 50f, Color.red, 0f, false);
        }
    }
}