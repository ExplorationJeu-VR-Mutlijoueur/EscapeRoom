using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/*
Gère l'épreuve 4. Les joueurs placent les médaillons librement et rien n'est
vérifié avant l'appui sur le bouton. À l'appui, le serveur contrôle que chaque
médaillon est dans la bonne case. Si c'est juste, l'épreuve est validée et
signalée à la progression. Sinon, un signal d'erreur est envoyé aux deux joueurs.
*/

public class GridPuzzle : NetworkBehaviour
{
    [SerializeField] GridCell[] cells;
    [SerializeField] Medallion[] medallions;
    [SerializeField] Button button;
    [SerializeField] Button resetButton;
    /*[SerializeField] ProgressionManager progression;*/
    [SerializeField] float cooldown = 1.5f;

    public UnityEvent onSolved, onWrong;

    readonly NetworkVariable<bool> solved = new();
    float nextPress;

    public override void OnNetworkSpawn()
    {
        if (button != null) button.onClick.AddListener(ValidatePuzzle);
        if (resetButton != null) resetButton.onClick.AddListener(ResetPuzzle);
        solved.OnValueChanged += OnSolved;
        if (solved.Value) Freeze();                      // joueur qui rejoint après la fin
    }

    public override void OnNetworkDespawn()
    {
        if (button != null) button.onClick.RemoveListener(ValidatePuzzle);
        if (resetButton != null) resetButton.onClick.RemoveListener(ResetPuzzle);
        solved.OnValueChanged -= OnSolved;
    }

    // Utilisé par les médaillons 

    public GridCell CellAt(Bounds bounds, Vector3 center)
    {
        GridCell closest = null;
        float closestDistance = float.PositiveInfinity;

        foreach (GridCell cell in cells)
        {
            if (!cell.Contains(bounds)) continue;

            float distance = (cell.transform.position - center).sqrMagnitude;
            if (distance >= closestDistance) continue;

            closest = cell;
            closestDistance = distance;
        }

        return closest;
    }

    public GridCell CellAt(int index) =>
        index >= 0 && index < cells.Length ? cells[index] : null;

    public int IndexOf(GridCell cell) => System.Array.IndexOf(cells, cell);

    public bool IsFree(GridCell cell, Medallion except)
    {
        foreach (Medallion m in medallions)
            if (m != except && m.Cell == cell) return false;
        return true;
    }

    public bool IsCellFree(int index, Medallion except)
    {
        foreach (Medallion m in medallions)
            if (m != except && m.PlacedCellIndex == index) return false;
        return true;
    }

    // Validation (serveur)

    public void ValidatePuzzle() => PressRpc();
    public void ResetPuzzle() => ResetPuzzleRpc();

    [Rpc(SendTo.Server)]
    void ResetPuzzleRpc()
    {
        if (solved.Value) return;

        foreach (Medallion medallion in medallions)
            medallion.ResetToStartRpc();
    }

    [Rpc(SendTo.Server)]
    void PressRpc()
    {
        if (solved.Value || Time.time < nextPress) return;
        nextPress = Time.time + cooldown;

        if (System.Array.TrueForAll(medallions, m => m.InRightCell))
        {
            solved.Value = true;
            /*progression.ReportCompleted(ProgressionManager.Trial.Table);*/
        }
        else WrongRpc();
    }

    [Rpc(SendTo.Everyone)]
    void WrongRpc() => onWrong.Invoke();

    void OnSolved(bool previous, bool current)
    {
        if (!current) return;
        Freeze();
        onSolved.Invoke();                               // illumination de la table, son
    }

    void Freeze()
    {
        foreach (Medallion m in medallions) m.Freeze();
    }
}