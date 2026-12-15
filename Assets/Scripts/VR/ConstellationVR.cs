using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Prototype local : boutons-etoiles d'un Canvas World Space.
/// Les segments sont des Images UI, ordonnees derriere les etoiles.
/// Les boutons sont automatiquement relies a SelectionnerEtoile dans Awake.
/// </summary>
[DisallowMultipleComponent]
public sealed class ConstellationVR : MonoBehaviour
{
    [SerializeField] private RectTransform zoneEtoiles;
    [SerializeField] private Button[] etoiles = new Button[5];
    [SerializeField] private int[] ordreAttendu = { 0, 2, 4, 1, 3 };

    [Header("Retours visuels")]
    [SerializeField] private Color couleurRepos = Color.white;
    [SerializeField] private Color couleurTrace = new Color(1f, 0.784f, 0.341f, 1f);
    [SerializeField] private Color couleurReussite = new Color(0.35f, 0.95f, 0.7f, 1f);
    [SerializeField, Min(1f)] private float epaisseurTrace = 5f;
    [SerializeField] private GameObject signalReussite;
    [SerializeField] private GameObject signalErreur;
    [SerializeField] private UnityEvent quandReussie = new UnityEvent();
    [SerializeField] private UnityEvent quandErreur = new UnityEvent();

    private SequenceConstellation sequence;
    private RectTransform conteneurTrace;
    private readonly List<int> trace = new List<int>();
    private readonly List<Image> segments = new List<Image>();
    private UnityAction[] abonnements;
    private Coroutine affichageErreur;

    public bool EstReussie => sequence != null && sequence.EstReussie;
    public int Progression => sequence != null ? sequence.Progression : 0;

    private void Awake()
    {
        if (zoneEtoiles == null)
            zoneEtoiles = transform as RectTransform;

        if (zoneEtoiles == null || etoiles == null || etoiles.Length == 0)
        {
            SignalerConfiguration("Assigner une zone UI et les boutons-etoiles.");
            return;
        }

        var boutonsUniques = new HashSet<Button>();
        foreach (Button bouton in etoiles)
        {
            if (bouton == null || bouton.image == null || !boutonsUniques.Add(bouton))
            {
                SignalerConfiguration("Chaque etoile doit etre un bouton distinct avec une Image.");
                return;
            }
        }

        try
        {
            sequence = new SequenceConstellation(ordreAttendu, etoiles.Length);
        }
        catch (ArgumentException exception)
        {
            SignalerConfiguration(exception.Message);
            return;
        }

        var objetTrace = new GameObject("Trace_Constellation", typeof(RectTransform));
        objetTrace.layer = zoneEtoiles.gameObject.layer;
        conteneurTrace = objetTrace.GetComponent<RectTransform>();
        conteneurTrace.SetParent(zoneEtoiles, false);
        conteneurTrace.anchorMin = Vector2.zero;
        conteneurTrace.anchorMax = Vector2.one;
        conteneurTrace.offsetMin = Vector2.zero;
        conteneurTrace.offsetMax = Vector2.zero;
        conteneurTrace.pivot = new Vector2(0.5f, 0.5f);
        conteneurTrace.SetAsFirstSibling();

        abonnements = new UnityAction[etoiles.Length];
        for (int i = 0; i < etoiles.Length; i++)
        {
            int id = i;
            abonnements[i] = () => SelectionnerEtoile(id);
            etoiles[i].onClick.AddListener(abonnements[i]);
            etoiles[i].transition = Selectable.Transition.None;
        }

        if (signalReussite != null)
            signalReussite.SetActive(false);
        MasquerErreur();
        ActualiserVisuels();
    }

    public void SelectionnerEtoile(int id)
    {
        if (!isActiveAndEnabled || sequence == null)
            return;

        ResultatConstellation resultat = sequence.Choisir(id);
        if (resultat == ResultatConstellation.Ignore)
            return;

        MasquerErreur();
        if (resultat == ResultatConstellation.Erreur)
        {
            trace.Clear();
            ActualiserVisuels();
            if (signalErreur != null)
                affichageErreur = StartCoroutine(AfficherErreur());
            quandErreur.Invoke();
            return;
        }

        trace.Add(id);
        ActualiserVisuels();
        if (resultat == ResultatConstellation.Reussite)
        {
            if (signalReussite != null)
                signalReussite.SetActive(true);
            quandReussie.Invoke();
        }
    }

    public void EffacerTrace()
    {
        if (sequence == null || EstReussie)
            return;

        sequence.Effacer();
        trace.Clear();
        MasquerErreur();
        ActualiserVisuels();
    }

    public void ReinitialiserPourTest()
    {
        if (sequence == null)
            return;

        sequence.Reinitialiser();
        trace.Clear();
        if (signalReussite != null)
            signalReussite.SetActive(false);
        MasquerErreur();
        ActualiserVisuels();
    }

    private void ActualiserVisuels()
    {
        Color couleur = EstReussie ? couleurReussite : couleurTrace;
        foreach (Button bouton in etoiles)
        {
            bouton.image.color = couleurRepos;
            bouton.interactable = !EstReussie;
        }
        foreach (int id in trace)
            etoiles[id].image.color = couleur;

        int nombreSegments = Mathf.Max(0, trace.Count - 1);
        while (segments.Count < nombreSegments)
        {
            var objet = new GameObject("Segment", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            objet.layer = zoneEtoiles.gameObject.layer;
            objet.transform.SetParent(conteneurTrace, false);
            Image image = objet.GetComponent<Image>();
            image.raycastTarget = false;
            segments.Add(image);
        }

        for (int i = 0; i < segments.Count; i++)
        {
            Image image = segments[i];
            image.gameObject.SetActive(i < nombreSegments);
            if (i >= nombreSegments)
                continue;

            Vector2 depart = PositionLocale(trace[i]);
            Vector2 arrivee = PositionLocale(trace[i + 1]);
            Vector2 delta = arrivee - depart;
            RectTransform rectangle = image.rectTransform;
            rectangle.anchorMin = rectangle.anchorMax = new Vector2(0.5f, 0.5f);
            rectangle.pivot = new Vector2(0.5f, 0.5f);
            rectangle.anchoredPosition = (depart + arrivee) * 0.5f;
            rectangle.sizeDelta = new Vector2(delta.magnitude, epaisseurTrace);
            rectangle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            image.color = couleur;
        }
    }

    private Vector2 PositionLocale(int id)
    {
        RectTransform etoile = etoiles[id].GetComponent<RectTransform>();
        Vector3 centreMonde = etoile.TransformPoint(etoile.rect.center);
        return conteneurTrace.InverseTransformPoint(centreMonde);
    }

    private IEnumerator AfficherErreur()
    {
        signalErreur.SetActive(true);
        yield return new WaitForSecondsRealtime(1f);
        signalErreur.SetActive(false);
        affichageErreur = null;
    }

    private void MasquerErreur()
    {
        if (affichageErreur != null)
            StopCoroutine(affichageErreur);
        affichageErreur = null;
        if (signalErreur != null)
            signalErreur.SetActive(false);
    }

    private void OnDisable()
    {
        MasquerErreur();
    }

    private void OnDestroy()
    {
        if (abonnements == null || etoiles == null)
            return;
        for (int i = 0; i < Mathf.Min(abonnements.Length, etoiles.Length); i++)
            if (etoiles[i] != null)
                etoiles[i].onClick.RemoveListener(abonnements[i]);
    }

    private void SignalerConfiguration(string message)
    {
        Debug.LogError("ConstellationVR : " + message, this);
        enabled = false;
    }
}
