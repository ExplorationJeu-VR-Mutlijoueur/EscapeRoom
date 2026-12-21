using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace XRMultiplayer
{
    public sealed class BruitsDePas : MonoBehaviour
    {
        [SerializeField] AudioClip marche;
        [SerializeField] CharacterController controleur;
        [SerializeField] ContinuousMoveProvider deplacement;
        [SerializeField] XRINetworkPlayer avatarDistant;

        AudioSource sourcePas;
        Vector3 positionPrecedente;

        Transform vueSimulee;
        Vector3 positionVuePrecedente;

        void Awake()
        {
            if (!avatarDistant && !controleur) controleur = GetComponent<CharacterController>();
            sourcePas = gameObject.AddComponent<AudioSource>();
            sourcePas.playOnAwake = false;
            sourcePas.clip = marche;
            sourcePas.loop = true;
            sourcePas.volume = 0.25f;
            sourcePas.spatialBlend = avatarDistant ? 1f : 0f;
            sourcePas.dopplerLevel = 0f;
            sourcePas.rolloffMode = AudioRolloffMode.Linear;
            sourcePas.minDistance = 1f;
            sourcePas.maxDistance = 8f;
        }

        void OnEnable()
        {
            positionPrecedente = transform.position;
        }

        void LateUpdate()
        {
            bool marcheEnCours;
            if (avatarDistant)
            {
                marcheEnCours = avatarDistant.IsSpawned && !avatarDistant.IsOwner &&
                    avatarDistant.marcheEnCours.Value;
            }
            else
            {
                Vector3 distance = Vector3.ProjectOnPlane(transform.position - positionPrecedente, transform.up);
                positionPrecedente = transform.position;
                marcheEnCours = MarcheSimulee() || MarcheAuSol(distance.magnitude);
                PublierMarche(marcheEnCours);
            }

            if (marcheEnCours && !sourcePas.isPlaying)
                sourcePas.Play();
            else if (!marcheEnCours && sourcePas.isPlaying)
                sourcePas.Stop();
        }

        bool MarcheSimulee()
        {
            var simulateur = XRInteractionSimulator.instance;
            Transform vue = simulateur && simulateur.isActiveAndEnabled ? simulateur.cameraTransform : null;
            if (!vue || !vue.IsChildOf(transform))
            {
                vueSimulee = null;
                return false;
            }

            Vector3 position = vue.position;
            Vector3 delta = position - positionVuePrecedente;
            positionVuePrecedente = position;
            if (vueSimulee != vue)
            {
                vueSimulee = vue;
                return false;
            }

            if ((!simulateur.manipulatingFPS && !simulateur.manipulatingHMD) || Time.deltaTime <= 0f)
                return false;

            Vector2 commande = new Vector2(simulateur.translateXInput.ReadValue(), simulateur.translateZInput.ReadValue());
            float vitesse = Vector3.ProjectOnPlane(delta, transform.up).magnitude / Time.deltaTime;
            return commande.sqrMagnitude > 0.0001f && vitesse > 0.03f;
        }

        bool MarcheAuSol(float distance)
        {
            if (!controleur || !controleur.isGrounded || !deplacement || !deplacement.isActiveAndEnabled || Time.deltaTime <= 0f)
                return false;

            Vector2 commande = deplacement.leftHandMoveInput.ReadValue() + deplacement.rightHandMoveInput.ReadValue();
            float vitesse = distance / Time.deltaTime;
            return commande.sqrMagnitude > 0.0001f && vitesse > 0.03f && vitesse <= deplacement.moveSpeed * 1.5f;
        }

        static void PublierMarche(bool valeur)
        {
            var joueur = XRINetworkPlayer.LocalPlayer;
            if (joueur && joueur.IsSpawned && joueur.IsOwner && joueur.marcheEnCours.Value != valeur)
                joueur.marcheEnCours.Value = valeur;
        }

        void OnDisable()
        {
            if (sourcePas) sourcePas.Stop();
            vueSimulee = null;
            if (!avatarDistant) PublierMarche(false);
        }
    }
}
