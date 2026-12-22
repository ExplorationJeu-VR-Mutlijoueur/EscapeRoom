using UnityEngine;
using System.Collections;

/*
Retours de l'épreuve 4 : sons et lampes qui changent de couleur.
PlayWrong  : à brancher sur GridPuzzle.onWrong  (lampes rouges un instant, puis retour).
PlaySolved : à brancher sur GridPuzzle.onSolved (lampes vertes pour de bon). + porte qui pivote pour s'ouvrir.
*/

public class Epreuve4Feedback : MonoBehaviour
{
    [SerializeField] Light[] lamps;                 // les deux lampes de la scène
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip wrongClip, solvedClip;
    [SerializeField] Color wrongColor = Color.red;
    [SerializeField] Color solvedColor = Color.green;
    [SerializeField] float wrongDuration = 1.5f;
    [SerializeField] GameObject door;
    [SerializeField] Vector3 doorOpenRotation = new Vector3(0f, 90f, 0f);
    [SerializeField, Min(0.05f)] float doorOpenDuration = 1.2f;

    Color[] original;
    bool solved;
    Coroutine doorCoroutine;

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
        PorteOuverte();
        source.PlayOneShot(solvedClip);
    }

    void SetColor(Color color)
    {
        foreach (Light lamp in lamps) lamp.color = color;
    }

    void ResetColor()
    {
        for (int i = 0; i < lamps.Length; i++) lamps[i].color = original[i];
    }

    public void PorteOuverte()
    {
        if (solved) return;

        solved = true;
        CancelInvoke(nameof(ResetColor));
        SetColor(solvedColor);

        if (door == null)
        {
            Debug.LogWarning("Epreuve4Feedback : aucune porte assignée.", this);
            return;
        }

        if (doorCoroutine != null) StopCoroutine(doorCoroutine);
        doorCoroutine = StartCoroutine(PivoterPorte());
    }

    IEnumerator PivoterPorte()
    {
        Transform pivot = door.transform;
        Quaternion rotationInitiale = pivot.localRotation;
        Quaternion rotationCible = rotationInitiale *
            Quaternion.Euler(doorOpenRotation);

        float progression = 0f;

        while (progression < 1f)
        {
            progression = Mathf.Min(
                1f,
                progression + Time.deltaTime / doorOpenDuration
            );

            float interpolation = Mathf.SmoothStep(0f, 1f, progression);
            pivot.localRotation = Quaternion.Slerp(
                rotationInitiale,
                rotationCible,
                interpolation
            );

            yield return null;
        }

        pivot.localRotation = rotationCible;
        doorCoroutine = null;
    }
}