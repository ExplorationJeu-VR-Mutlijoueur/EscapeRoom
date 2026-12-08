using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

[RequireComponent(typeof(NetworkObject))]
public sealed class EpreuveTelescope : NetworkBehaviour
{
    [SerializeField] Transform oculaire;
    [SerializeField] Transform pointeurDroit;
    [SerializeField] Transform pointeurGauche;
    [SerializeField] AtlasCeleste atlas;
    [SerializeField] Texture2D panorama;
    [SerializeField] Shader projection;
    [SerializeField] Vector2[] carte;
    [SerializeField] GameObject[] voyants;
    [SerializeField] float rayonObservation = 1.05f;

    readonly NetworkVariable<int> progression = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly List<LocomotionProvider> deplacements = new List<LocomotionProvider>();
    InputAction observer, tirerDroit, tirerGauche;
    Camera casque;
    XRInteractionManager interactionsSuspendues;
    GameObject voute;
    Material ciel;
    CameraClearFlags ancienEffacement;
    Color ancienFond;
    int ancienMasque, etapeSolo;
    bool observe, mainGauche;
    float finErreur;
    const int CoucheVoute = 30;

    void Awake()
    {
        observer = new InputAction("Observer ou quitter", InputActionType.Button);
        observer.AddBinding("<XRController>{RightHand}/primaryButton");
        observer.AddBinding("<XRController>{LeftHand}/primaryButton");
        observer.AddBinding("<Keyboard>/e");
        tirerDroit = new InputAction("Pointer à droite", InputActionType.Button,
            "<XRController>{RightHand}/triggerPressed");
        tirerGauche = new InputAction("Pointer à gauche", InputActionType.Button,
            "<XRController>{LeftHand}/triggerPressed");
        tirerDroit.AddBinding("<Mouse>/leftButton");
        voute = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        voute.name = "Voûte céleste locale";
        voute.SetActive(false);
        voute.transform.SetParent(transform, false);
        voute.layer = CoucheVoute;
        voute.GetComponent<Collider>().enabled = false;
        var rendu = voute.GetComponent<Renderer>();
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        ciel = new Material(projection);
        ciel.SetTexture("_MainTex", panorama);
        var etoiles = new Vector4[carte.Length];
        for (int i = 0; i < carte.Length; i++)
            etoiles[i] = new Vector4(carte[i].x, carte[i].y, 0, 0);
        ciel.SetVectorArray("_Stars", etoiles);
        rendu.sharedMaterial = ciel;
        Afficher(0);
    }

    void OnEnable()
    {
        observer.Enable();
        tirerDroit.Enable();
        tirerGauche.Enable();
    }

    void OnDisable()
    {
        Quitter();
        observer.Disable();
        tirerDroit.Disable();
        tirerGauche.Disable();
    }

    public override void OnDestroy()
    {
        Quitter();
        observer?.Dispose();
        tirerDroit?.Dispose();
        tirerGauche?.Dispose();
        if (ciel) Destroy(ciel);
        base.OnDestroy();
    }

    void LateUpdate()
    {
        if (!casque || !casque.isActiveAndEnabled)
        {
            Quitter();
            casque = Camera.main;
            if (!casque) return;
        }
        if (observer.WasPressedThisFrame())
        {
            if (observe) Quitter();
            else if (APortee() || (!XRSettings.isDeviceActive && Keyboard.current != null &&
                Keyboard.current.eKey.wasPressedThisFrame))
            {
                mainGauche = observer.activeControl?.device.usages.Contains(UnityEngine.InputSystem.CommonUsages.LeftHand) == true;
                Entrer();
            }
            return;
        }
        bool gauche = tirerGauche.WasPressedThisFrame();
        bool clic = gauche || tirerDroit.WasPressedThisFrame();
        if (clic) mainGauche = gauche;
        Ray rayon = Rayon(mainGauche);
        if (!observe)
        {
            if (clic) atlas.Feuilleter(rayon);
            return;
        }
        voute.transform.position = casque.transform.position;
        Vector3 visee = voute.transform.InverseTransformDirection(rayon.direction).normalized;
        int index = EtoilePointee(visee);
        ciel.SetVector("_Pointer", visee);
        ciel.SetFloat("_Hover", index);
        ciel.SetFloat("_Error", Mathf.Clamp01((finErreur - Time.unscaledTime) * 4f));
        if (clic && index >= 0) Choisir(index);
    }

    Ray Rayon(bool gauche)
    {
        if (!XRSettings.isDeviceActive && Mouse.current != null)
            return casque.ScreenPointToRay(Mouse.current.position.ReadValue());
        Transform main = gauche ? pointeurGauche : pointeurDroit;
        return new Ray(main.position, main.forward);
    }

    bool APortee()
    {
        Vector3 d = casque.transform.position - oculaire.position;
        return Mathf.Abs(d.y) < 1.7f && Vector3.ProjectOnPlane(d, Vector3.up).sqrMagnitude <
            rayonObservation * rayonObservation && Vector3.Dot(casque.transform.forward, oculaire.forward) > 0.1f;
    }

    void Entrer()
    {
        ancienMasque = casque.cullingMask;
        ancienEffacement = casque.clearFlags;
        ancienFond = casque.backgroundColor;
        foreach (var fournisseur in casque.transform.root.GetComponentsInChildren<LocomotionProvider>())
        {
            if (!fournisseur.enabled) continue;
            deplacements.Add(fournisseur);
            fournisseur.enabled = false;
        }
        var gestionnaire = casque.transform.root.GetComponentInChildren<XRInteractionManager>();
        if (gestionnaire && gestionnaire.enabled)
        {
            interactionsSuspendues = gestionnaire;
            gestionnaire.enabled = false;
        }
        observe = true;
        voute.transform.SetPositionAndRotation(casque.transform.position,
            Quaternion.LookRotation(casque.transform.forward, Vector3.up));
        voute.transform.localScale = Vector3.one * Mathf.Min(64f, casque.farClipPlane);
        ciel.SetFloat("_Hover", -1);
        ciel.SetVector("_Pointer", Vector4.zero);
        voute.SetActive(true);
        casque.cullingMask = 1 << CoucheVoute;
        casque.clearFlags = CameraClearFlags.SolidColor;
        casque.backgroundColor = Color.black;
    }

    void Quitter()
    {
        if (!observe) return;
        observe = false;
        if (voute) voute.SetActive(false);
        if (interactionsSuspendues) interactionsSuspendues.enabled = true;
        interactionsSuspendues = null;
        if (casque)
        {
            casque.cullingMask = ancienMasque;
            casque.clearFlags = ancienEffacement;
            casque.backgroundColor = ancienFond;
        }
        foreach (var fournisseur in deplacements)
            if (fournisseur) fournisseur.enabled = true;
        deplacements.Clear();
    }

    int EtoilePointee(Vector3 direction)
    {
        if (direction.z < 0.82f) return -1;
        Vector2 position = new Vector2(direction.x, direction.y) / direction.z;
        int choix = -1;
        float distance = 0.035f * 0.035f;
        for (int i = 0; i < carte.Length; i++)
        {
            float ecart = (carte[i] - position).sqrMagnitude;
            if (ecart >= distance) continue;
            distance = ecart;
            choix = i;
        }
        return choix;
    }

    public override void OnNetworkSpawn()
    {
        progression.OnValueChanged += Synchroniser;
        Afficher(progression.Value);
    }
    public override void OnNetworkDespawn()
    {
        progression.OnValueChanged -= Synchroniser;
        etapeSolo = 0;
        Afficher(0);
    }

    void Choisir(int index)
    {
        int etape = IsSpawned ? progression.Value : etapeSolo;
        if (etape == carte.Length) return;
        if (index != etape) finErreur = Time.unscaledTime + 0.3f;
        if (IsSpawned) ChoisirRpc(index);
        else if (!NetworkManager || !NetworkManager.IsListening)
        {
            etapeSolo = EtapeSuivante(etapeSolo, index);
            Afficher(etapeSolo);
        }
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Everyone)]
    void ChoisirRpc(int index)
    {
        if (index >= 0 && index < carte.Length)
            progression.Value = EtapeSuivante(progression.Value, index);
    }

    int EtapeSuivante(int etape, int index)
    {
        if (etape == carte.Length) return etape;
        return index == etape ? etape + 1 : 0;
    }

    void Synchroniser(int avant, int apres) => Afficher(apres);

    void Afficher(int etape)
    {
        ciel.SetFloat("_Step", etape);
        foreach (GameObject voyant in voyants)
            voyant.SetActive(etape == carte.Length);
    }
}
