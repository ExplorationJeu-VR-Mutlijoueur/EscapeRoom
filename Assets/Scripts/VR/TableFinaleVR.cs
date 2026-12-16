using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Validation locale de quatre pieces dans leurs sockets attendus.
/// Toutes les cases de la grille restent utilisables pour essayer une disposition.
/// Relier le bouton UI a Valider() ; aucun abonnement automatique au bouton.
/// </summary>
[DisallowMultipleComponent]
public sealed class TableFinaleVR : MonoBehaviour
{
    [Header("Soleil")]
    [SerializeField] private XRGrabInteractable pieceSoleil;
    [SerializeField] private XRSocketInteractor caseSoleil;

    [Header("Lune")]
    [SerializeField] private XRGrabInteractable pieceLune;
    [SerializeField] private XRSocketInteractor caseLune;

    [Header("Comete")]
    [SerializeField] private XRGrabInteractable pieceComete;
    [SerializeField] private XRSocketInteractor caseComete;

    [Header("Saturne")]
    [SerializeField] private XRGrabInteractable pieceSaturne;
    [SerializeField] private XRSocketInteractor caseSaturne;

    [Header("Retours visuels")]
    [SerializeField] private TMP_Text message;
    [SerializeField] private Button boutonValider;
    [SerializeField] private GameObject signalReussite;
    [SerializeField] private Color couleurNormale = Color.white;
    [SerializeField] private Color couleurErreur = new Color(1f, 0.4f, 0.4f, 1f);
    [SerializeField] private Color couleurReussite = new Color(0.35f, 0.95f, 0.7f, 1f);

    [Header("Evenements")]
    [SerializeField] private UnityEvent quandReussie = new UnityEvent();
    [SerializeField] private UnityEvent quandErreur = new UnityEvent();

    private bool configurationValide;

    public bool EstReussie { get; private set; }

    private void Awake()
    {
        XRGrabInteractable[] pieces = { pieceSoleil, pieceLune, pieceComete, pieceSaturne };
        XRSocketInteractor[] casesAttendues = { caseSoleil, caseLune, caseComete, caseSaturne };
        var piecesUniques = new HashSet<XRGrabInteractable>();
        var casesUniques = new HashSet<XRSocketInteractor>();

        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] == null || casesAttendues[i] == null)
            {
                SignalerConfiguration("Assigner les quatre pieces et leurs quatre cases attendues.");
                return;
            }

            if (!piecesUniques.Add(pieces[i]) || !casesUniques.Add(casesAttendues[i]))
            {
                SignalerConfiguration("Utiliser quatre pieces distinctes et quatre cases distinctes.");
                return;
            }
        }

        configurationValide = true;
        if (signalReussite != null)
            signalReussite.SetActive(false);
        if (boutonValider != null)
            boutonValider.interactable = true;
        AfficherMessage("Placez les quatre astres, puis validez.", couleurNormale);
    }

    public void Valider()
    {
        if (!configurationValide || !isActiveAndEnabled || EstReussie)
            return;

        bool correcte = EstDansCase(pieceSoleil, caseSoleil)
            && EstDansCase(pieceLune, caseLune)
            && EstDansCase(pieceComete, caseComete)
            && EstDansCase(pieceSaturne, caseSaturne);

        if (!correcte)
        {
            // Les pieces restent en place pour permettre un nouvel essai.
            AfficherMessage("Disposition incorrecte. Ajustez les astres.", couleurErreur);
            quandErreur.Invoke();
            return;
        }

        // Memoriser avant les callbacks : la reussite ne sera declenchee qu'une fois.
        EstReussie = true;
        if (boutonValider != null)
            boutonValider.interactable = false;
        if (signalReussite != null)
            signalReussite.SetActive(true);
        AfficherMessage("Alignement réussi. Sortie déverrouillée.", couleurReussite);
        quandReussie.Invoke();
    }

    private static bool EstDansCase(XRGrabInteractable piece, XRSocketInteractor emplacement)
    {
        // Un simple survol visuel du socket ne suffit pas : la piece doit etre
        // selectionnee par ce socket, et relachee par les mains du joueur.
        return piece != null && emplacement != null
            && piece.isActiveAndEnabled && emplacement.isActiveAndEnabled
            && emplacement.IsSelecting(piece)
            && piece.interactorsSelecting.Count == 1;
    }

    private void AfficherMessage(string texte, Color couleur)
    {
        if (message == null)
            return;

        message.text = texte;
        message.color = couleur;
    }

    private void SignalerConfiguration(string detail)
    {
        Debug.LogError("TableFinaleVR : " + detail, this);
        AfficherMessage("Configuration de la table à vérifier.", couleurErreur);
        if (boutonValider != null)
            boutonValider.interactable = false;
        enabled = false;
    }
}
