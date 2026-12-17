using System;
using Unity.Netcode;
using UnityEngine;

namespace Iris.Gameplay
{
    public enum TipoObstaculo : byte
    {
        Cubo = 0,     // Graves / BOOM
        Piramide = 1, // Medios / Voz / Gritos
        Octaedro = 2  // Agudos / Synths
    }

    /// <summary>
    /// Obstáculo 3D neón puro gestionado por pool local y sincronizado determinísticamente
    /// usando NetworkManager.ServerTime.Time desde el instante de spawn.
    /// </summary>
    public class Obstaculo3D : MonoBehaviour
    {
        private static readonly int IdSpawnProgress = Shader.PropertyToID("_SpawnProgress");

        public TipoObstaculo tipo;
        public float radioOrbita = 5.25f;
        public float zInicial = 96f;
        public float zDespawn = -6f;

        private float anguloBase;
        private float velocidadZ;
        private float velocidadAngular;
        private float escalaBase;
        private double serverSpawnTime;
        private Vector3 ejeRotacion;
        private float velocidadRotVisual;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propBlock;
        private bool nearMissConsumido;
        private bool impactoConsumido;
        private Action<Obstaculo3D> alLiberar;

        public bool NearMissDisponible => !nearMissConsumido && !impactoConsumido;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            propBlock = new MaterialPropertyBlock();
        }

        public void Activar(
            float angulo,
            float velocidad,
            float velAngular,
            float escala,
            double spawnTime,
            Action<Obstaculo3D> callbackLiberar)
        {
            anguloBase = angulo;
            velocidadZ = velocidad;
            velocidadAngular = velAngular;
            escalaBase = escala;
            serverSpawnTime = spawnTime;
            alLiberar = callbackLiberar;

            nearMissConsumido = false;
            impactoConsumido = false;

            float seed = Mathf.Abs(Mathf.Sin(angulo * 12.9898f + (float)spawnTime));
            ejeRotacion = new Vector3(0.4f + seed, 0.8f, 0.3f - seed * 0.5f).normalized;
            velocidadRotVisual = 65f + seed * 85f;

            transform.localScale = Vector3.one * escalaBase;
            gameObject.SetActive(true);
            ActualizarTransform(0f);
        }

        public void MarcarNearMissConsumido()
        {
            nearMissConsumido = true;
        }

        public void ConsumirPorImpacto()
        {
            if (impactoConsumido) return;
            impactoConsumido = true;
            Desactivar();
        }

        public void Desactivar()
        {
            gameObject.SetActive(false);
            alLiberar?.Invoke(this);
        }

        private void Update()
        {
            double ahora = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening
                ? NetworkManager.Singleton.ServerTime.Time
                : Time.realtimeSinceStartupAsDouble;

            float elapsed = Mathf.Max(0f, (float)(ahora - serverSpawnTime));
            ActualizarTransform(elapsed);
        }

        private void ActualizarTransform(float elapsed)
        {
            float z = zInicial - velocidadZ * elapsed;
            if (z < zDespawn)
            {
                Desactivar();
                return;
            }

            float ang = anguloBase + velocidadAngular * elapsed;
            float x = Mathf.Cos(ang) * radioOrbita;
            float y = Mathf.Sin(ang) * radioOrbita;

            transform.position = new Vector3(x, y, z);
            transform.rotation = Quaternion.AngleAxis(velocidadRotVisual * elapsed, ejeRotacion);

            if (meshRenderer != null)
            {
                float progress = Mathf.Clamp01(elapsed * 2.4f);
                meshRenderer.GetPropertyBlock(propBlock);
                propBlock.SetFloat(IdSpawnProgress, progress);
                meshRenderer.SetPropertyBlock(propBlock);
            }
        }
    }
}
