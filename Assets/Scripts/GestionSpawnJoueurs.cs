using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class GestionSpawnJoueurs : MonoBehaviour
{
    [Header("Prefab du joueur")]
    public GameObject prefabJoueur;

    [Header("Points de spawn")]
    public Transform spawnHost;
    public Transform spawnClient;

    private NetworkManager networkManager;

    private IEnumerator Start()
    {
        Debug.Log("GestionSpawnJoueurs démarré");

        networkManager = NetworkManager.Singleton;

        if (networkManager == null)
        {
            Debug.LogError("NetworkManager introuvable");
            yield break;
        }

        Debug.Log("NetworkManager trouvé");
        Debug.Log("IsServer : " + networkManager.IsServer);
        Debug.Log("IsHost : " + networkManager.IsHost);

        if (!networkManager.IsServer)
            yield break;

        if (prefabJoueur == null ||
            spawnHost == null ||
            spawnClient == null)
        {
            Debug.LogError("Références de spawn manquantes");
            yield break;
        }

        networkManager.SceneManager.OnLoadEventCompleted
            += ChargementTermine;

        Debug.Log("Nombre de joueurs connectés : "
            + networkManager.ConnectedClientsIds.Count);

        // SOLUTION DE SECOURS POUR LE CHARGEMENT INITIAL

        yield return new WaitForSecondsRealtime(2f);

        Debug.Log("Début du spawn des joueurs");

        foreach (ulong clientId in networkManager.ConnectedClientsIds)
        {
            FaireApparaitreJoueur(clientId);
        }
    }

    // CHARGEMENT DE LA SCÈNE TERMINÉ

    private void ChargementTermine(
        string nomScene,
        LoadSceneMode mode,
        List<ulong> clientsCharges,
        List<ulong> clientsNonCharges)
    {
        Debug.Log("Chargement terminé : " + nomScene);

        if (nomScene != gameObject.scene.name)
            return;

        foreach (ulong clientId in clientsCharges)
        {
            FaireApparaitreJoueur(clientId);
        }
    }

    // FAIRE APPARAÎTRE UN JOUEUR

    private void FaireApparaitreJoueur(ulong clientId)
    {
        Debug.Log("Tentative de spawn : " + clientId);

        if (!networkManager.ConnectedClients.TryGetValue(
            clientId, out var client))
        {
            Debug.LogError("Client introuvable : " + clientId);
            return;
        }

        // EMPÊCHER LES DOUBLONS

        if (client.PlayerObject != null)
        {
            Debug.LogWarning("PlayerObject déjà existant : "
                + client.PlayerObject.name);

            return;
        }

        // CHOISIR LE POINT DE SPAWN

        Transform pointSpawn =
            clientId == NetworkManager.ServerClientId
            ? spawnHost
            : spawnClient;

        Debug.Log("Point de spawn : " + pointSpawn.name);

        // INSTANCIER LE PREFAB

        GameObject joueur = Instantiate(
            prefabJoueur,
            pointSpawn.position,
            pointSpawn.rotation
        );

        Debug.Log("Prefab instancié : " + joueur.name);

        // RÉCUPÉRER LE NETWORK OBJECT

        NetworkObject networkObject =
            joueur.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError("NetworkObject absent du prefab");

            Destroy(joueur);

            return;
        }

        // FAIRE APPARAÎTRE LE JOUEUR SUR LE RÉSEAU

        networkObject.SpawnAsPlayerObject(clientId, true);

        Debug.Log("Joueur apparu : " + clientId);
    }

    // DÉSABONNEMENT DE L'ÉVÉNEMENT

    private void OnDestroy()
    {
        if (networkManager != null &&
            networkManager.SceneManager != null)
        {
            networkManager.SceneManager.OnLoadEventCompleted
                -= ChargementTermine;
        }
    }
}