
using UnityEngine;
using Unity.Netcode;

[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(RotationMiroir))]
public class SynchronisationRotation : NetworkBehaviour
{
    private RotationMiroir rotation;
    private bool initialisationTerminee;

    // POSITION SYNCHRONISEE DU MIROIR
    private NetworkVariable<int> positionReseau =
        new NetworkVariable<int>(
            -1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private void Awake()
    {
        rotation = GetComponent<RotationMiroir>();
    }

    private void Start()
    {
        initialisationTerminee = true;

        InitialiserPosition();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        positionReseau.OnValueChanged += PositionChangee;

        InitialiserPosition();
    }

    // INITIALISATION DU MIROIR
    private void InitialiserPosition()
    {
        if (!IsSpawned || !initialisationTerminee)
            return;

        if (IsServer)
        {
            positionReseau.Value = rotation.PositionActuelle;
        }
        else if (positionReseau.Value >= 0)
        {
            rotation.DefinirPosition(positionReseau.Value);
        }
    }

    // DEMANDE DE ROTATION DU JOUEUR
    public void DemanderRotation()
    {
        if (!IsSpawned)
            return;

        TournerRpc();
    }

    // ROTATION EXECUTEE PAR LE SERVEUR
    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void TournerRpc()
    {
        if (rotation == null || !initialisationTerminee)
            return;

        rotation.TournerDroite();

        positionReseau.Value = rotation.PositionActuelle;

        Debug.Log(
            "[RESEAU] Rotation du miroir : " + name +
            " | Position : " + positionReseau.Value
        );
    }

    // APPLICATION DE LA POSITION SYNCHRONISEE
    private void PositionChangee(
        int anciennePosition,
        int nouvellePosition)
    {
        if (IsServer ||
            !initialisationTerminee ||
            nouvellePosition < 0)
        {
            return;
        }

        rotation.DefinirPosition(nouvellePosition);

        Debug.Log(
            "[RESEAU] Miroir synchronise : " + name +
            " | Position : " + nouvellePosition
        );
    }

    // NETTOYAGE
    public override void OnNetworkDespawn()
    {
        positionReseau.OnValueChanged -= PositionChangee;

        base.OnNetworkDespawn();
    }
}
