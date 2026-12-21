using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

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
    [SerializeField] XRSimpleInteractable button;
    /*[SerializeField] ProgressionManager progression;*/
    [SerializeField] float cooldown = 1.5f;

    public UnityEvent onSolved, onWrong;

    readonly NetworkVariable<bool> solved = new();
    float nextPress;

    public override void OnNetworkSpawn()
    {
        button.selectEntered.AddListener(OnButton);
        solved.OnValueChanged += OnSolved;
        if (solved.Value) Freeze();                      // joueur qui rejoint après la fin
    }

    public override void OnNetworkDespawn()
    {
        button.selectEntered.RemoveListener(OnButton);
        solved.OnValueChanged -= OnSolved;
    }

    // ---------- Utilisé par les médaillons ----------

    public GridCell CellAt(Vector3 point)
    {
        foreach (GridCell cell in cells)
            if (cell.Contains(point)) return cell;
        return null;
    }

    public bool IsFree(GridCell cell, Medallion except)
    {
        foreach (Medallion m in medallions)
            if (m != except && m.Cell == cell) return false;
        return true;
    }

    // ---------- Validation (serveur) ----------

    void OnButton(SelectEnterEventArgs _) => PressRpc();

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

    // ---------- Sur toutes les machines ----------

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