
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;
using TMPro;
using System;

public class GestionMultijoueur : MonoBehaviour
{
    [Header("Menus")]
    public GameObject menuPrincipal;
    public GameObject menuSalleAttente;
    public GameObject menuRejoindrePartie;

    [Header("Joueur 1 - Host")]
    public TMP_InputField nomJoueur1;
    public TMP_Text etatJoueur1;

    [Header("Joueur 2 - Client")]
    public TMP_InputField nomJoueur2;
    public TMP_Text etatJoueur2;

    [Header("Bouton Prêt / Commencer")]
    public Button boutonCommencerPartie;
    public TMP_Text texteBoutonCommencerPartie;

    [Header("Menu Recherche")]
    public TMP_Text texteRecherchePartie;

    [Header("Scène de jeu")]
    public string nomSceneJeu;

    [Header("Mode de test")]
    [SerializeField] private bool modeTestSolo = false;

    private ISession session;
    private bool servicesPrets;
    private bool connexionEnCours;
    private bool lancementEnCours;

    // INITIALISATION DES SERVICES UNITY

    private async void Start()
    {
        RetourMenu();

        nomJoueur1.onEndEdit.AddListener(ModifierNom);
        nomJoueur2.onEndEdit.AddListener(ModifierNom);

        try
        {
            await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            servicesPrets = true;

            Debug.Log("Services Unity connectés");
        }
        catch (Exception e)
        {
            Debug.LogError(
                "Erreur d'initialisation : " + e
            );
        }
    }

    // CRÉER UNE PARTIE

    public async void CreerPartie()
    {
        if (!servicesPrets || connexionEnCours || session != null)
            return;

        connexionEnCours = true;

        AfficherRecherche();

        texteRecherchePartie.text = "Création de la partie...";

        try
        {
            SessionOptions options = new SessionOptions
            {
                MaxPlayers = 2,
                IsPrivate = modeTestSolo,
                IsLocked = false

            }.WithRelayNetwork();

            session = await MultiplayerService.Instance
                .CreateSessionAsync(options);

            AfficherSalleAttente();

            Debug.Log("Partie créée !");
        }
        catch (Exception e)
        {
            RetourMenu();

            Debug.LogError(
                "Erreur de création : " + e
            );
        }
        finally
        {
            connexionEnCours = false;
        }
    }

    // REJOINDRE AUTOMATIQUEMENT UNE PARTIE

    public async void RejoindrePartie()
    {
        if (!servicesPrets || connexionEnCours || session != null)
            return;

        connexionEnCours = true;

        AfficherRecherche();

        texteRecherchePartie.text =
            "Recherche d'une partie en cours...";

        try
        {
            QuickJoinOptions rechercheOptions =
                new QuickJoinOptions
                {
                    CreateSession = false,
                    Timeout = TimeSpan.FromSeconds(10)
                };

            SessionOptions sessionOptions =
                new SessionOptions
                {
                    MaxPlayers = 2

                }.WithRelayNetwork();

            session = await MultiplayerService.Instance
                .MatchmakeSessionAsync(
                    rechercheOptions,
                    sessionOptions
                );

            AfficherSalleAttente();

            Debug.Log("Partie rejointe !");
        }
        catch (Exception e)
        {
            RetourMenu();

            Debug.LogError(
                "Connexion impossible : " + e
            );
        }
        finally
        {
            connexionEnCours = false;
        }
    }

    // RÉCUPÉRER LE HOST

    private IReadOnlyPlayer RecupererHost()
    {
        if (session == null)
            return null;

        foreach (var joueur in session.Players)
        {
            if (joueur.Id == session.Host)
            {
                return joueur;
            }
        }

        return null;
    }

    // RÉCUPÉRER LE CLIENT

    private IReadOnlyPlayer RecupererClient()
    {
        if (session == null)
            return null;

        foreach (var joueur in session.Players)
        {
            if (joueur.Id != session.Host)
            {
                return joueur;
            }
        }

        return null;
    }

    // RÉCUPÉRER UNE PROPRIÉTÉ DU JOUEUR

    private string RecupererPropriete(
        IReadOnlyPlayer joueur,
        string cle,
        string valeurDefaut
    )
    {
        if (joueur == null || joueur.Properties == null)
            return valeurDefaut;

        if (joueur.Properties.TryGetValue(
            cle, out var propriete))
        {
            return propriete.Value;
        }

        return valeurDefaut;
    }

    // MODIFIER LE NOM DU JOUEUR LOCAL

    public async void ModifierNom(string nouveauNom)
    {
        if (session == null || connexionEnCours)
            return;

        connexionEnCours = true;

        try
        {
            nouveauNom = nouveauNom.Trim();

            session.CurrentPlayer.SetProperty(
                "Nom",
                new PlayerProperty(
                    nouveauNom,
                    VisibilityPropertyOptions.Member
                )
            );

            await session.SaveCurrentPlayerDataAsync();

            Debug.Log("Nom enregistré : " + nouveauNom);
        }
        catch (Exception e)
        {
            Debug.LogError(
                "Erreur de modification du nom : " + e
            );
        }
        finally
        {
            connexionEnCours = false;
        }
    }

    // VÉRIFIER SI UN JOUEUR EST PRÊT

    private bool JoueurEstPret(IReadOnlyPlayer joueur)
    {
        return RecupererPropriete(
            joueur,
            "Pret",
            "false"
        ) == "true";
    }

    // BOUTON À DOUBLE FONCTION

    public void ActionJoueur()
    {
        if (session == null ||
            connexionEnCours ||
            lancementEnCours)
            return;

        if (session.IsHost)
        {
            CommencerPartie();
        }
        else
        {
            ChangerEtatPret();
        }
    }

    // MODIFIER L'ÉTAT PRÊT DU CLIENT

    private async void ChangerEtatPret()
    {
        if (session == null ||
            session.IsHost ||
            connexionEnCours)
            return;

        connexionEnCours = true;

        bool estPret = JoueurEstPret(
            session.CurrentPlayer
        );

        try
        {
            session.CurrentPlayer.SetProperty(
                "Pret",
                new PlayerProperty(
                    estPret ? "false" : "true",
                    VisibilityPropertyOptions.Member
                )
            );

            await session.SaveCurrentPlayerDataAsync();

            Debug.Log("Joueur prêt : " + !estPret);
        }
        catch (Exception e)
        {
            Debug.LogError(
                "Erreur de changement d'état : " + e
            );
        }
        finally
        {
            connexionEnCours = false;
        }
    }

    // ACTUALISER LA SALLE D'ATTENTE

    private void ActualiserSalleAttente()
    {
        if (session == null)
            return;

        IReadOnlyPlayer host = RecupererHost();
        IReadOnlyPlayer client = RecupererClient();

        bool clientConnecte = client != null;
        bool clientPret = JoueurEstPret(client);

        // ÉTAT DU HOST

        etatJoueur1.text =
            host != null ? "Connecté" : "En attente";

        // ÉTAT DU CLIENT

        if (!clientConnecte)
        {
            etatJoueur2.text = "En attente";
        }
        else if (clientPret)
        {
            etatJoueur2.text = "Prêt";
        }
        else
        {
            etatJoueur2.text = "Connecté";
        }

        // AUTORISER LA MODIFICATION DU NOM LOCAL

        nomJoueur1.interactable = session.IsHost;

        nomJoueur2.interactable =
            !session.IsHost && clientConnecte;

        // SYNCHRONISER LES NOMS

        if (!nomJoueur1.isFocused)
        {
            nomJoueur1.SetTextWithoutNotify(
                RecupererPropriete(host, "Nom", "")
            );
        }

        if (!nomJoueur2.isFocused)
        {
            nomJoueur2.SetTextWithoutNotify(
                RecupererPropriete(client, "Nom", "")
            );
        }

        // BOUTON DU HOST

        if (session.IsHost)
        {
            texteBoutonCommencerPartie.text =
                "Commencer Partie";

            boutonCommencerPartie.interactable =
                (modeTestSolo || (clientConnecte && clientPret)) &&
                !connexionEnCours &&
                !lancementEnCours;
        }

        // BOUTON DU CLIENT

        else
        {
            texteBoutonCommencerPartie.text =
                clientPret
                    ? "Annuler Prêt"
                    : "Se mettre Prêt";

            boutonCommencerPartie.interactable =
                !connexionEnCours &&
                !lancementEnCours;
        }
    }

    // COMMENCER LA PARTIE

    private void CommencerPartie()
    {
        if (session == null ||
            !session.IsHost ||
            lancementEnCours)
            return;

        if (!modeTestSolo && !JoueurEstPret(RecupererClient()))
            return;

        NetworkManager nm = NetworkManager.Singleton;

        if (nm == null || !nm.IsHost)
        {
            Debug.LogError("NetworkManager ou Host introuvable");
            return;
        }

        if ((!modeTestSolo && nm.ConnectedClientsIds.Count != 2) ||
            (modeTestSolo && nm.ConnectedClientsIds.Count < 1))
        {
            Debug.LogError("Les deux joueurs ne sont pas connectés");
            return;
        }

        if (string.IsNullOrWhiteSpace(nomSceneJeu))
        {
            Debug.LogWarning("Aucune scène configurée");
            return;
        }

        lancementEnCours = true;

        // DÉBOGAGE DU CHARGEMENT RÉSEAU

        nm.SceneManager.OnSceneEvent += evenement =>
        {
            Debug.Log(
                "[SCENE RESEAU] " +
                evenement.SceneEventType +
                " | Scene : " + evenement.SceneName +
                " | Client ID : " + evenement.ClientId
            );
        };

        Debug.Log("Chargement de la scène : " + nomSceneJeu);

        var resultat = nm.SceneManager.LoadScene(
            nomSceneJeu,
            LoadSceneMode.Single
        );

        Debug.Log("Résultat du chargement : " + resultat);

        if (resultat != SceneEventProgressStatus.Started)
        {
            lancementEnCours = false;
            Debug.LogError(resultat);
        }
    }

    // QUITTER LA PARTIE

    public async void QuitterPartie()
    {
        if (session == null || connexionEnCours)
            return;

        connexionEnCours = true;

        try
        {
            if (session.IsHost)
            {
                await session.AsHost().DeleteAsync();
            }
            else
            {
                await session.LeaveAsync();
            }

            session = null;
            lancementEnCours = false;

            nomJoueur1.SetTextWithoutNotify("");
            nomJoueur2.SetTextWithoutNotify("");

            RetourMenu();

            Debug.Log("Partie quittée");
        }
        catch (Exception e)
        {
            Debug.LogError(
                "Erreur de déconnexion : " + e
            );
        }
        finally
        {
            connexionEnCours = false;
        }
    }

    // AFFICHER LE MENU DE RECHERCHE

    private void AfficherRecherche()
    {
        menuPrincipal.SetActive(false);
        menuSalleAttente.SetActive(false);
        menuRejoindrePartie.SetActive(true);
    }

    // AFFICHER LA SALLE D'ATTENTE

    private void AfficherSalleAttente()
    {
        menuPrincipal.SetActive(false);
        menuSalleAttente.SetActive(true);
        menuRejoindrePartie.SetActive(false);

        ActualiserSalleAttente();
    }

    // RETOUR AU MENU PRINCIPAL

    public void RetourMenu()
    {
        menuPrincipal.SetActive(true);
        menuSalleAttente.SetActive(false);
        menuRejoindrePartie.SetActive(false);
    }

    // QUITTER LE JEU

    public void QuitterJeu()
    {
        Application.Quit();
    }

    // ACTUALISATION

    private void Update()
    {
        if (session != null &&
            menuSalleAttente.activeSelf)
        {
            ActualiserSalleAttente();
        }
    }
}

