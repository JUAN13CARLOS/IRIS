using UnityEngine;

namespace Iris.Visuals
{
    /// <summary>
    /// Cámara de seguimiento 3D anti-mareo: amortiguación suave (SmoothDamp),
    /// banking acotado, FOV progresivo en Turbo y soporte automático de Modo Espectador.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CamaraSeguimiento3D : MonoBehaviour
    {
        [Header("Seguimiento")]
        public float suavizadoPosicion = 0.09f;
        public float suavizadoRotacion = 10f;
        public float distanciaAtras = 7.8f;
        public float alturaSobreNave = 2.15f;
        public float distanciaMiraZ = 16f;

        [Header("FOV y Confort Anti-Mareo")]
        public float fovNormal = 62f;
        public float fovTurbo = 72f;
        public float fovMegaTurbo = 78f;
        public float maxRollCamara = 9f;

        private Camera cam;
        private Transform objetivoNave;
        private Vector3 velocidadSmooth;
        private float intensidadShake;
        private float rollActual;

        public bool TurboActivo { get; set; }
        public bool MegaTurboActivo { get; set; }
        public float GiroNormalizado { get; set; }

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public void AsignarObjetivo(Transform nuevoObjetivo)
        {
            objetivoNave = nuevoObjetivo;
        }

        public void ActivarMicroShake(float fuerza = 0.28f)
        {
            intensidadShake = Mathf.Max(intensidadShake, fuerza);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float fovMeta = MegaTurboActivo ? fovMegaTurbo : (TurboActivo ? fovTurbo : fovNormal);
            if (cam != null)
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovMeta, dt * 6f);

            Vector3 posDeseada;
            Vector3 puntoMira;

            if (objetivoNave != null)
            {
                // Ángulo 3D superior-trasero elegante con la nave completa bien encuadrada adelante
                Vector3 dirHaciaCentro = (-new Vector3(objetivoNave.position.x, objetivoNave.position.y, 0f)).normalized;
                posDeseada = objetivoNave.position + dirHaciaCentro * alturaSobreNave + new Vector3(0f, 0f, -distanciaAtras);
                puntoMira = new Vector3(objetivoNave.position.x * 0.88f, objetivoNave.position.y * 0.88f, distanciaMiraZ);
            }
            else
            {
                posDeseada = new Vector3(0f, -1.2f, -distanciaAtras);
                puntoMira = new Vector3(0f, 0f, distanciaMiraZ);
            }

            if (intensidadShake > 0.001f)
            {
                posDeseada += Random.insideUnitSphere * intensidadShake;
                intensidadShake = Mathf.Lerp(intensidadShake, 0f, dt * 12f);
            }

            transform.position = Vector3.SmoothDamp(transform.position, posDeseada, ref velocidadSmooth, suavizadoPosicion);

            Quaternion rotMira = Quaternion.LookRotation((puntoMira - transform.position).normalized, Vector3.up);
            rollActual = Mathf.Lerp(rollActual, -GiroNormalizado * maxRollCamara, dt * 6f);
            Quaternion rotFinal = rotMira * Quaternion.Euler(0f, 0f, rollActual);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotFinal, dt * suavizadoRotacion);
        }
    }
}
