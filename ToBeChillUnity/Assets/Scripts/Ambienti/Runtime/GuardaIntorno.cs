using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ToBeChill.Ambienti
{
    /// <summary>
    /// Permette all'utente di guardarsi intorno restando fermo: tasto destro del mouse
    /// premuto + movimento, oppure le frecce della tastiera. Rotazione orizzontale libera
    /// (360°), verticale limitata, movimento morbido e con velocità massima per ridurre
    /// il rischio di malessere (cybersickness). Va sulla Main Camera di ogni stanza.
    /// </summary>
    [AddComponentMenu("ToBeChill/Guarda Intorno")]
    [DisallowMultipleComponent]
    public sealed class GuardaIntorno : MonoBehaviour
    {
        [Tooltip("Gradi di rotazione per pixel di movimento del mouse")]
        [Min(0f)] public float sensibilita = 0.12f;

        [Tooltip("Velocità massima di rotazione in gradi al secondo (viene moltiplicata per la sensibilità dell'utente)")]
        [Min(1f)] public float velocitaMassima = 90f;

        [Tooltip("Tempo in secondi per raggiungere la direzione voluta: più alto = più morbido")]
        [Min(0.01f)] public float morbidezza = 0.25f;

        [Tooltip("x = quanto si può guardare in basso, y = quanto in alto (gradi)")]
        public Vector2 limiteVerticale = new Vector2(-20f, 35f);

        [Tooltip("Permette di girarsi anche con le frecce della tastiera")]
        public bool frecceTastiera = true;
        [Min(0f)] public float velocitaFrecce = 35f;

        [Tooltip("Nasconde e blocca il cursore mentre si tiene premuto il tasto destro")]
        public bool bloccaCursore = true;

        // ------------------------------------------------ sensibilità scelta dall'utente
        const string ChiaveSalvataggio = "ToBeChill.SensibilitaVisuale";
        public const float SensibilitaMin = 0.25f, SensibilitaMax = 3f;
        static float? sensibilitaUtente;

        /// <summary>
        /// Moltiplicatore della sensibilità scelto dall'utente (1 = normale, 0.25 = lento,
        /// 3 = veloce). Vale per tutte le stanze e resta salvato anche dopo la chiusura.
        /// Il Blocco 3 può collegarci il suo slider: GuardaIntorno.ImpostaSensibilita(valore).
        /// </summary>
        public static float SensibilitaUtente
        {
            get
            {
                if (!sensibilitaUtente.HasValue)
                    sensibilitaUtente = Mathf.Clamp(PlayerPrefs.GetFloat(ChiaveSalvataggio, 1f), SensibilitaMin, SensibilitaMax);
                return sensibilitaUtente.Value;
            }
        }

        public static void ImpostaSensibilita(float valore)
        {
            sensibilitaUtente = Mathf.Clamp(valore, SensibilitaMin, SensibilitaMax);
            PlayerPrefs.SetFloat(ChiaveSalvataggio, sensibilitaUtente.Value);
            PlayerPrefs.Save();
        }

        float yaw, pitch, yawObiettivo, pitchObiettivo, velYaw, velPitch;
        bool cursoreBloccato;

        void OnEnable()
        {
            var e = transform.localEulerAngles;
            yaw = yawObiettivo = e.y;
            pitch = pitchObiettivo = -Normalizza(e.x);
            velYaw = velPitch = 0f;
        }

        void OnDisable() => ImpostaCursore(false);

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float k = SensibilitaUtente;
            LeggiInput(out bool premuto, out Vector2 mouse, out Vector2 frecce);

            if (premuto)
            {
                yawObiettivo += mouse.x * sensibilita * k;
                pitchObiettivo += mouse.y * sensibilita * k;
            }
            if (frecceTastiera)
            {
                yawObiettivo += frecce.x * velocitaFrecce * k * dt;
                pitchObiettivo += frecce.y * velocitaFrecce * k * dt;
            }
            pitchObiettivo = Mathf.Clamp(pitchObiettivo, limiteVerticale.x, limiteVerticale.y);

            if (bloccaCursore) ImpostaCursore(premuto);

            yaw = Mathf.SmoothDampAngle(yaw, yawObiettivo, ref velYaw, morbidezza, velocitaMassima * k, dt);
            pitch = Mathf.SmoothDamp(pitch, pitchObiettivo, ref velPitch, morbidezza, velocitaMassima * k, dt);
            transform.localRotation = Quaternion.Euler(-pitch, yaw, 0f);
        }

        static void LeggiInput(out bool premuto, out Vector2 mouse, out Vector2 frecce)
        {
            premuto = false;
            mouse = Vector2.zero;
            frecce = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null)
            {
                premuto = m.rightButton.isPressed;
                mouse = m.delta.ReadValue();
            }
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.leftArrowKey.isPressed) frecce.x -= 1f;
                if (k.rightArrowKey.isPressed) frecce.x += 1f;
                if (k.upArrowKey.isPressed) frecce.y += 1f;
                if (k.downArrowKey.isPressed) frecce.y -= 1f;
            }
#else
            premuto = Input.GetMouseButton(1);
            mouse = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
            if (Input.GetKey(KeyCode.LeftArrow)) frecce.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow)) frecce.x += 1f;
            if (Input.GetKey(KeyCode.UpArrow)) frecce.y += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) frecce.y -= 1f;
#endif
        }

        void ImpostaCursore(bool blocca)
        {
            if (blocca == cursoreBloccato) return;
            cursoreBloccato = blocca;
            Cursor.lockState = blocca ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !blocca;
        }

        static float Normalizza(float gradi)
        {
            gradi %= 360f;
            if (gradi > 180f) gradi -= 360f;
            if (gradi < -180f) gradi += 360f;
            return gradi;
        }
    }
}
