
using UnityEngine;
using Unity.Netcode;

public class GestionJoueurVR : NetworkBehaviour
{
    public static GestionJoueurVR JoueurLocal { get; private set; }

    [Header("Objets VR locaux")]
    public GameObject[] objetsLocaux;

    [Header("Composants VR locaux")]
    public Behaviour[] composantsLocaux;

    [Header("Character Controller")]
    public CharacterController characterController;

    [Header("Visuel réseau")]
    public GameObject visuelNetwork;

    public override void OnNetworkSpawn()
    {
        Debug.Log($"[JOUEUR VR] Owner ID : {OwnerClientId} | Local ID : {NetworkManager.Singleton.LocalClientId} | IsOwner : {IsOwner} | IsHost : {IsHost}");
        base.OnNetworkSpawn();

        ConfigurerJoueur(IsOwner);

        // RECUPERATION DU JOUEUR LOCAL
        if (IsOwner)
        {
            JoueurLocal = this;
        }
    }

    private void ConfigurerJoueur(bool joueurLocal)
    {
        // ACTIVATION DES OBJETS VR LOCAUX
        foreach (GameObject objet in objetsLocaux)
        {
            if (objet != null)
                objet.SetActive(joueurLocal);
        }

        // ACTIVATION DES COMPOSANTS VR LOCAUX
        foreach (Behaviour composant in composantsLocaux)
        {
            if (composant != null)
                composant.enabled = joueurLocal;
        }

        // CHARACTER CONTROLLER
        if (characterController != null)
            characterController.enabled = joueurLocal;

        // VISIBILITÉ DU PERSONNAGE
        if (visuelNetwork != null)
        {
            foreach (Renderer rendu in
                visuelNetwork.GetComponentsInChildren<Renderer>(true))
            {
                rendu.enabled = !joueurLocal;
            }
        }

        // DÉBOGAGE
        if (joueurLocal)
            Debug.Log("Joueur VR local activé");
        else
            Debug.Log("Joueur VR distant");
    }

    // NETTOYAGE DU JOUEUR LOCAL
    public override void OnNetworkDespawn()
    {
        if (JoueurLocal == this)
        {
            JoueurLocal = null;
        }

        base.OnNetworkDespawn();
    }
}
