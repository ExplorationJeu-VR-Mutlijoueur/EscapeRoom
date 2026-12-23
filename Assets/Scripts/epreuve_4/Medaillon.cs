using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class Medallion : NetworkBehaviour
{
    public MedallionType Type;

    [SerializeField] private GridPuzzle puzzle;

    public UnityEvent onPlaced = new UnityEvent();

    // Écrit par le propriétaire, lisible par tous.
    private readonly NetworkVariable<bool> held = new(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    private XRGrabInteractable grab;
    private Pose start;

    // Un médaillon tenu en main ne compte pas comme placé.
    public GridCell Cell =>
        held.Value ? null : puzzle.CellAt(transform.position);

    public bool InRightCell =>
        Cell is { } cell && cell.Expected == Type;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();

        start = new Pose(
            transform.position,
            transform.rotation
        );
    }

    public override void OnNetworkSpawn()
    {
        grab.hoverEntered.AddListener(OnHover);
        grab.selectEntered.AddListener(OnSelect);
        grab.selectExited.AddListener(OnRelease);
    }

    public override void OnNetworkDespawn()
    {
        grab.hoverEntered.RemoveListener(OnHover);
        grab.selectEntered.RemoveListener(OnSelect);
        grab.selectExited.RemoveListener(OnRelease);
    }

    public override void OnGainedOwnership()
    {
        held.Value = EstTenuEnMain();
    }

    public void Freeze()
    {
        grab.enabled = false;
    }

    private void OnHover(HoverEnterEventArgs args)
    {
        // Un socket ne demande pas la propriété réseau.
        if (args.interactorObject is XRSocketInteractor)
            return;

        if (!IsOwner && !held.Value)
            RequestOwnershipRpc();
    }

    private void OnSelect(SelectEnterEventArgs args)
    {
        if (IsOwner)
            held.Value = EstTenuEnMain();
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        // Sortir d'un socket n'est pas un lâcher par la main.
        if (args.interactorObject is XRSocketInteractor)
            return;

        if (!IsOwner)
            return;

        held.Value = false;

        GridCell cell = puzzle.CellAt(transform.position);

        // Hors grille ou case occupée : retour au départ.
        if (cell == null || !puzzle.IsFree(cell, this))
        {
            transform.SetPositionAndRotation(
                start.position,
                start.rotation
            );

            return;
        }

        // Centrer le médaillon sur la case.
        transform.SetPositionAndRotation(
            cell.transform.position,
            cell.transform.rotation
        );

        PlacedRpc();
    }

    [Rpc(SendTo.Server)]
    private void RequestOwnershipRpc(
        RpcParams rpcParams = default)
    {
        if (!held.Value)
        {
            NetworkObject.ChangeOwnership(
                rpcParams.Receive.SenderClientId
            );
        }
    }

    [Rpc(SendTo.Everyone)]
    private void PlacedRpc()
    {
        onPlaced.Invoke();
    }

    private bool EstTenuEnMain()
    {
        foreach (var interactor in grab.interactorsSelecting)
        {
            if (interactor is not XRSocketInteractor)
                return true;
        }

        return false;
    }
}