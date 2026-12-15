using UnityEngine;


/* Une case de la grille 4 x 4. Sa zone (BoxCollider) sert à savoir si un médaillon
 s'y trouve. "Expected" indique le médaillon attendu dans cette case (None = vide).
 la case ne vérifie rien toute seule, la validation se fait au bouton.*/


[RequireComponent(typeof(BoxCollider))]
public class GridCell : MonoBehaviour
{
    public MedallionType Expected;      // None = case erreur
    BoxCollider zone;

    void Awake() => zone = GetComponent<BoxCollider>(); // la zone de la case est le collider de l'objet

    public bool Contains(Vector3 point) => zone.bounds.Contains(point); // le médaillon est-il dans la zone de la case ?
}