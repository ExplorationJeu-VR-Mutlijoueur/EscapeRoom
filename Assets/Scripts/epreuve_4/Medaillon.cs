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
[RequireComponent(typeof(BoxCollider))]
public class Medallion : NetworkBehaviour
{
    public MedallionType Type;
    [SerializeField] GridPuzzle puzzle;
    public UnityEvent onPlaced;                          // branchez le son ici

    // Écrit par le propriétaire, lisible par tous
    readonly NetworkVariable<bool> held = new(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<int> placedCellIndex = new(-1,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    XRGrabInteractable grab;
    BoxCollider medallionCollider;
    Pose start;

    // Case où se trouve le médaillon (null s'il est tenu ou hors de la grille)
    public GridCell Cell => held.Value ? null : CellAtCurrentBounds();
    public int PlacedCellIndex => placedCellIndex.Value;
    public bool InRightCell =>
        puzzle.CellAt(placedCellIndex.Value) is { } cell && cell.Expected == Type;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        medallionCollider = GetComponent<BoxCollider>();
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
        if (grab.isSelected)
        {
            held.Value = true;
            SetPlacedCellRpc(-1);
        }
    }

    public void Freeze() => grab.enabled = false;

    // Demander la propriété dès que la main approche masque le délai réseau
    void OnHover(HoverEnterEventArgs _)
    {
        if (!IsOwner && !held.Value) RequestOwnershipRpc();
    }

    void OnSelect(SelectEnterEventArgs _)
    {
        if (!IsOwner) return;
        held.Value = true;
        SetPlacedCellRpc(-1);
    }

    void OnRelease(SelectExitEventArgs _)
    {
        if (!IsOwner) return;
        held.Value = false;

        GridCell cell = CellAtCurrentBounds();
        if (cell == null || !puzzle.IsFree(cell, this))   // hors grille ou case prise
        {
            transform.SetPositionAndRotation(start.position, start.rotation);
            SetPlacedCellRpc(-1);
            return;
        }

        transform.SetPositionAndRotation(cell.transform.position, cell.transform.rotation);
        SetPlacedCellRpc(puzzle.IndexOf(cell));
        PlacedRpc();
    }

    GridCell CellAtCurrentBounds() =>
        puzzle.CellAt(medallionCollider.bounds, medallionCollider.bounds.center);

    [Rpc(SendTo.Server)]
    void SetPlacedCellRpc(int cellIndex, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
        if (cellIndex < 0)
        {
            placedCellIndex.Value = -1;
            return;
        }

        if (puzzle.CellAt(cellIndex) == null || !puzzle.IsCellFree(cellIndex, this))
        {
            placedCellIndex.Value = -1;
            return;
        }

        placedCellIndex.Value = cellIndex;
    }

    [Rpc(SendTo.Server)]
    void RequestOwnershipRpc(RpcParams rpcParams = default)
    {
        if (held.Value) return;

        NetworkObject.ChangeOwnership(rpcParams.Receive.SenderClientId);
        placedCellIndex.Value = -1;
    }

    [Rpc(SendTo.Everyone)]
    void PlacedRpc() => onPlaced.Invoke();
}