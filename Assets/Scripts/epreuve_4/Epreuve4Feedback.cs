using UnityEngine;

/*
Retours de l'épreuve 4 : sons et lampes qui changent de couleur.
PlayWrong  : à brancher sur GridPuzzle.onWrong  (lampes rouges un instant, puis retour).
PlaySolved : à brancher sur GridPuzzle.onSolved (lampes vertes pour de bon).
*/

public class Epreuve4Feedback : MonoBehaviour
{
    [SerializeField] Light[] lamps;                 // les deux lampes de la scène
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip wrongClip, solvedClip;
    [SerializeField] Color wrongColor = Color.red;
    [SerializeField] Color solvedColor = Color.green;
    [SerializeField] float wrongDuration = 1.5f;

    Color[] original;
    bool solved;

    void Awake()
    {
        original = new Color[lamps.Length];
        for (int i = 0; i < lamps.Length; i++) original[i] = lamps[i].color;
    }

    public void PlayWrong()
    {
        if (solved) return;
        source.PlayOneShot(wrongClip);
        SetColor(wrongColor);
        CancelInvoke(nameof(ResetColor));
        Invoke(nameof(ResetColor), wrongDuration);
    }

    public void PlaySolved()
    {
        solved = true;
        CancelInvoke(nameof(ResetColor));
        source.PlayOneShot(solvedClip);
        SetColor(solvedColor);
    }

    void SetColor(Color color)
    {
        foreach (Light lamp in lamps) lamp.color = color;
    }

    void ResetColor()
    {
        for (int i = 0; i < lamps.Length; i++) lamps[i].color = original[i];
    }
}