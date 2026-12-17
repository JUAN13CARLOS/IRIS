using Iris.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Iris.UI
{
    /// <summary>
    /// Animación suave de escala y brillo neón al pasar el cursor o pulsar un botón.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class BotonNeonAnimado : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float escalaHover = 1.045f;
        public float escalaClick = 0.965f;
        public float velocidad = 14f;

        private Vector3 escalaMeta = Vector3.one;
        private Image imagen;
        private Color colorBase = Color.white;
        private bool inicializado;

        private void Awake()
        {
            imagen = GetComponent<Image>();
            if (imagen != null)
            {
                colorBase = imagen.color;
                inicializado = true;
            }
        }

        private void OnEnable()
        {
            escalaMeta = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, escalaMeta, Time.unscaledDeltaTime * velocidad);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            escalaMeta = Vector3.one * escalaHover;
            if (inicializado && imagen != null)
                imagen.color = Color.Lerp(colorBase, Color.white, 0.25f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            escalaMeta = Vector3.one;
            if (inicializado && imagen != null)
                imagen.color = colorBase;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            escalaMeta = Vector3.one * escalaClick;
            SintetizadorSFX.Instancia?.ReproducirClick();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            escalaMeta = Vector3.one * escalaHover;
        }
    }
}
