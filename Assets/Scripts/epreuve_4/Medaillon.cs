using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/*
Un médaillon saisissable en VR et synchronisé en réseau.
Quand la main approche, il demande la propriété pour éviter le délai réseau.
Au relâchement, il se place au centre de la case sous lui, ou retourne
à sa position de départ s'il est hors grille ou si la case est déjà prise.
"Cell" donne la case où il se trouve, et "InRightCell" dit si c'est la bonne.
*/

[RequireComponent(typeof(XRGrabInteractable))]
public class Medallion : NetworkBehaviour
{
    public MedallionType Type;
    [SerializeField] GridPuzzle puzzle;
    public UnityEvent onPlaced;                          // branchez le son ici

    // Écrit par le propriétaire, lisible par tous
    readonly NetworkVariable<bool> held = new(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    XRGrabInteractable grab;
    Pose start;

    // Case où se trouve le médaillon (null s'il est tenu ou hors de la grille)
    public GridCell Cell => held.Value ? null : puzzle.CellAt(transform.position);
    public bool InRightCell => Cell is { } c && c.Expected == Type;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        start = new Pose(transform.position, transform.rotation);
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

    // La propriété peut arriver après que la main a déjà saisi l'objet
    public override void OnGainedOwnership()
    {
        if (grab.isSelected) held.Value = true;
    }

    public void Freeze() => grab.enabled = false;

    // Demander la propriété dès que la main approche masque le délai réseau
    void OnHover(HoverEnterEventArgs _)
    {
        if (!IsOwner && !held.Value) RequestOwnershipRpc();
    }

    void OnSelect(SelectEnterEventArgs _)
    {
        if (IsOwner) held.Value = true;
    }

    void OnRelease(SelectExitEventArgs _)
    {
        if (!IsOwner) return;
        held.Value = false;

        GridCell cell = puzzle.CellAt(transform.position);
        if (cell == null || !puzzle.IsFree(cell, this))   // hors grille ou case prise
        {
            transform.SetPositionAndRotation(start.position, start.rotation);
            return;
        }

        transform.SetPositionAndRotation(cell.transform.position, cell.transform.rotation);
        PlacedRpc();
    }

    [Rpc(SendTo.Server)]
    void RequestOwnershipRpc(RpcParams rpcParams = default)
    {
        if (!held.Value) NetworkObject.ChangeOwnership(rpcParams.Receive.SenderClientId);
    }

    [Rpc(SendTo.Everyone)]
    void PlacedRpc() => onPlaced.Invoke();
}