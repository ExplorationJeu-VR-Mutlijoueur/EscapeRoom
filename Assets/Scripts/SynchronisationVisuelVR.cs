using UnityEngine;
using Unity.Netcode;

public class SynchronisationVisuelVR : NetworkBehaviour
{
    [Header("Sources VR")]
    public Transform cameraVR;
    public Transform controleurGauche;
    public Transform controleurDroit;

    [Header("Visuel réseau")]
    public Transform tete;
    public Transform mainGauche;
    public Transform mainDroite;

    private void LateUpdate()
    {
        // SEUL LE PROPRIÉTAIRE CONTRÔLE SON VISUEL

        if (!IsSpawned || !IsOwner)
            return;

        // SYNCHRONISATION DE LA TÊTE

        SuivreTransform(tete, cameraVR);

        // SYNCHRONISATION DES MAINS

        SuivreTransform(mainGauche, controleurGauche);
        SuivreTransform(mainDroite, controleurDroit);
    }

    private void SuivreTransform(
        Transform visuel,
        Transform source)
    {
        if (visuel == null || source == null)
            return;

        visuel.SetPositionAndRotation(
            source.position,
            source.rotation
        );
    }
}