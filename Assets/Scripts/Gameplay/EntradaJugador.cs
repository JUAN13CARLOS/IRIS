using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Iris.Gameplay
{
    /// <summary>
    /// Capa centralizada de entrada (New Input System) lista para teclado/gamepad hoy
    /// y extensible a controles táctiles/giroscopio para Play Store a futuro.
    /// </summary>
    public class EntradaJugador : MonoBehaviour
    {
        public static EntradaJugador Instancia { get; private set; }

        public float Giro { get; private set; }
        public bool Turbo { get; private set; }
        public bool MegaTurbo { get; private set; }
        public bool Freno { get; private set; }
        public bool PausaPresionada { get; private set; }

        private float giroTactil;
        private bool turboTactil;
        private bool megaTurboTactil;
        private bool frenoTactil;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;
        }

        public void SetGiroTactil(float valor) => giroTactil = Mathf.Clamp(valor, -1f, 1f);
        public void SetTurboTactil(bool activo) => turboTactil = activo;
        public void SetMegaTurboTactil(bool activo) => megaTurboTactil = activo;
        public void SetFrenoTactil(bool activo) => frenoTactil = activo;

        private void Update()
        {
            PausaPresionada = false;

            if (EstaEscribiendoEnInput())
            {
                Giro = 0f;
                Turbo = false;
                MegaTurbo = false;
                Freno = false;
                return;
            }

            float giroTeclado = 0f;
            bool turboTeclado = false;
            bool megaTeclado = false;
            bool frenoTeclado = false;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
                    giroTeclado -= 1f;
                if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)
                    giroTeclado += 1f;

                if (Keyboard.current.spaceKey.isPressed)
                {
                    if (Keyboard.current.cKey.isPressed) megaTeclado = true;
                    else turboTeclado = true;
                }

                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                    frenoTeclado = true;

                if (Keyboard.current.escapeKey.wasPressedThisFrame)
                    PausaPresionada = true;
            }

            if (Gamepad.current != null)
            {
                float stickX = Gamepad.current.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.15f) giroTeclado = stickX;
                if (Gamepad.current.buttonSouth.isPressed) turboTeclado = true;
                if (Gamepad.current.buttonEast.isPressed) megaTeclado = true;
                if (Gamepad.current.leftTrigger.isPressed) frenoTeclado = true;
                if (Gamepad.current.startButton.wasPressedThisFrame) PausaPresionada = true;
            }

            Giro = Mathf.Clamp(giroTeclado + giroTactil, -1f, 1f);
            Turbo = turboTeclado || turboTactil;
            MegaTurbo = megaTeclado || megaTurboTactil;
            Freno = frenoTeclado || frenoTactil;
        }

        private static bool EstaEscribiendoEnInput()
        {
            if (EventSystem.current == null) return false;
            var obj = EventSystem.current.currentSelectedGameObject;
            return obj != null && obj.GetComponent<TMP_InputField>() != null;
        }
    }
}
