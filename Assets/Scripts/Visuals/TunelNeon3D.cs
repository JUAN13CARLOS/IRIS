using UnityEngine;

namespace Iris.Visuals
{
    /// <summary>
    /// Túnel 3D infinito con pooling de segmentos, curvatura suave anti-mareo en GPU,
    /// transición armónica de 5 biomas y reactividad espectral a la música.
    /// </summary>
    public class TunelNeon3D : MonoBehaviour
    {
        private static readonly int IdCurveX = Shader.PropertyToID("_IrisCurveX");
        private static readonly int IdCurveY = Shader.PropertyToID("_IrisCurveY");
        private static readonly int IdPlayerZ = Shader.PropertyToID("_IrisPlayerZ");
        private static readonly int IdScroll = Shader.PropertyToID("_IrisTunnelScroll");
        private static readonly int IdNeonColor = Shader.PropertyToID("_NeonColor");
        private static readonly int IdAccentColor = Shader.PropertyToID("_AccentColor");

        [Header("Geometría y Pool")]
        public Mesh mallaSegmento;
        public Material materialTunel;
        public int cantidadSegmentos = 16;
        public float largoSegmento = 8.0f;
        public float radioTunel = 6.2f;

        [Header("Movimiento y Curvas Anti-Mareo")]
        public float velocidadBase = 24f;
        public float amplitudCurvaX = 1.6f;
        public float amplitudCurvaY = 0.85f;
        public float frecuenciaCurva = 0.18f;

        [Header("Partículas Espaciales")]
        public ParticleSystem particulasVelocidad;

        public float MultiplicadorVelocidad { get; set; } = 1.0f;
        public bool ModoFeverActivo { get; set; } = false;

        private Transform[] segmentos;
        private float[] posicionesZ;
        private float scrollAcumulado;
        private float curvaTimer;

        private readonly Color[] biomasPrimarios =
        {
            new Color(0.0f, 1.45f, 1.85f, 1f),  // Cian Cyber
            new Color(0.15f, 0.75f, 1.95f, 1f), // Azul Eléctrico
            new Color(1.15f, 0.25f, 1.85f, 1f), // Violeta Synthwave
            new Color(1.85f, 0.15f, 1.15f, 1f), // Magenta Neón
            new Color(1.85f, 1.25f, 0.15f, 1f)  // Dorado Solar (Fever)
        };

        private readonly Color[] biomasSecundarios =
        {
            new Color(1.55f, 0.18f, 1.25f, 1f),
            new Color(0.0f, 1.60f, 1.45f, 1f),
            new Color(0.15f, 1.25f, 1.85f, 1f),
            new Color(1.85f, 0.55f, 0.15f, 1f),
            new Color(0.15f, 1.70f, 1.55f, 1f)
        };

        private void Awake()
        {
            Shader.SetGlobalFloat(IdPlayerZ, 0f);
            Shader.SetGlobalFloat(IdCurveX, 0f);
            Shader.SetGlobalFloat(IdCurveY, 0f);
        }

        private void Start()
        {
            if (mallaSegmento == null)
                mallaSegmento = GeneradorMallas3D.CrearSegmentoTunel(16, radioTunel, largoSegmento, 4);

            InicializarPoolSegmentos();
        }

        private void InicializarPoolSegmentos()
        {
            if (segmentos != null && segmentos.Length > 0) return;

            segmentos = new Transform[cantidadSegmentos];
            posicionesZ = new float[cantidadSegmentos];

            for (int i = 0; i < cantidadSegmentos; i++)
            {
                GameObject seg = new GameObject($"TunelSeg_{i}");
                seg.transform.SetParent(transform, false);
                MeshFilter mf = seg.AddComponent<MeshFilter>();
                mf.sharedMesh = mallaSegmento;
                MeshRenderer mr = seg.AddComponent<MeshRenderer>();
                mr.sharedMaterial = materialTunel;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                posicionesZ[i] = (i - 1) * largoSegmento;
                seg.transform.localPosition = new Vector3(0f, 0f, posicionesZ[i]);
                segmentos[i] = seg.transform;
            }
        }

        private void Update()
        {
            float vel = velocidadBase * Mathf.Clamp(MultiplicadorVelocidad, 0.4f, 3.2f);
            float dt = Time.deltaTime;

            // Avance de segmentos en pool
            float maxZ = float.MinValue;
            for (int i = 0; i < cantidadSegmentos; i++)
            {
                posicionesZ[i] -= vel * dt;
                if (posicionesZ[i] > maxZ) maxZ = posicionesZ[i];
            }

            for (int i = 0; i < cantidadSegmentos; i++)
            {
                if (posicionesZ[i] < -largoSegmento * 1.5f)
                {
                    posicionesZ[i] = maxZ + largoSegmento;
                    maxZ = posicionesZ[i];
                }
                segmentos[i].localPosition = new Vector3(0f, 0f, posicionesZ[i]);
            }

            scrollAcumulado += (vel * dt) / largoSegmento * 4.0f;
            Shader.SetGlobalFloat(IdScroll, scrollAcumulado);

            // Curvas suaves anti-mareo en GPU
            curvaTimer += dt * frecuenciaCurva * Mathf.PI * 2f;
            float cx = Mathf.Sin(curvaTimer) * amplitudCurvaX;
            float cy = Mathf.Cos(curvaTimer * 0.7f) * amplitudCurvaY;
            Shader.SetGlobalFloat(IdCurveX, cx);
            Shader.SetGlobalFloat(IdCurveY, cy);

            // Transición armónica de biomas
            if (materialTunel != null)
            {
                if (ModoFeverActivo)
                {
                    materialTunel.SetColor(IdNeonColor, biomasPrimarios[4]);
                    materialTunel.SetColor(IdAccentColor, biomasSecundarios[4]);
                }
                else
                {
                    float t = Time.time * 0.08f;
                    int idx = Mathf.FloorToInt(t) % 4;
                    int next = (idx + 1) % 4;
                    float blend = t - Mathf.Floor(t);
                    materialTunel.SetColor(IdNeonColor, Color.Lerp(biomasPrimarios[idx], biomasPrimarios[next], blend));
                    materialTunel.SetColor(IdAccentColor, Color.Lerp(biomasSecundarios[idx], biomasSecundarios[next], blend));
                }
            }

            // Ajustar velocidad visual de partículas espaciales
            if (particulasVelocidad != null)
            {
                var main = particulasVelocidad.main;
                main.simulationSpeed = Mathf.Lerp(0.8f, 2.8f, (MultiplicadorVelocidad - 0.5f) / 2.5f);
            }
        }
    }
}
