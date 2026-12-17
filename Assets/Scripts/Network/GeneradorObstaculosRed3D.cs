using System.Collections.Generic;
using Iris.Audio;
using Iris.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace Iris.Network
{
    public enum PatronOleada : byte
    {
        Puerta = 0,
        Espiral = 1,
        AnilloParcial = 2,
        OndaAlternada = 3
    }

    /// <summary>
    /// Generador autoritativo de oleadas 3D sincronizadas por Wave RPC (~28 bytes)
    /// con Object Pool local en Host y Cliente y compensación exacta de tiempo de vuelo.
    /// </summary>
    public class GeneradorObstaculosRed3D : NetworkBehaviour
    {
        [Header("Prefabs de Obstáculos 3D")]
        public Obstaculo3D prefabCubo;
        public Obstaculo3D prefabPiramide;
        public Obstaculo3D prefabOctaedro;
        public int tamanoPoolPorTipo = 64;

        [Header("Parámetros de Túnel")]
        public float zSpawn = 96f;
        public float zJugador = 0f;

        private readonly Queue<Obstaculo3D>[] pools = new Queue<Obstaculo3D>[3];
        private readonly List<Obstaculo3D> activos = new List<Obstaculo3D>();
        private Transform contenedorPool;
        private bool poolsListos;

        private MapaMusical mapaActual;
        private int indiceEvento;
        private float velocidadActual = 34f;
        private float escalaActual = 1.0f;
        private int dificultadActual = 1;
        private double dspInicioCancion;
        private bool emisionActiva;
        private float ultimoHuecoSeguro = 0f;

        private void Awake()
        {
            InicializarPools();
        }

        public void InicializarPools()
        {
            if (poolsListos) return;
            contenedorPool = new GameObject("Pool_Obstaculos3D").transform;
            contenedorPool.SetParent(transform, false);

            Obstaculo3D[] prefabs = { prefabCubo, prefabPiramide, prefabOctaedro };
            for (int t = 0; t < 3; t++)
            {
                pools[t] = new Queue<Obstaculo3D>(tamanoPoolPorTipo);
                if (prefabs[t] == null) continue;

                for (int i = 0; i < tamanoPoolPorTipo; i++)
                {
                    Obstaculo3D inst = Instantiate(prefabs[t], contenedorPool);
                    inst.gameObject.SetActive(false);
                    pools[t].Enqueue(inst);
                }
            }
            poolsListos = true;
        }

        public void ConfigurarYComenzar(MapaMusical mapa, int dificultad, double localDspStart)
        {
            InicializarPools();
            LimpiarActivos();

            mapaActual = mapa;
            dificultadActual = dificultad;
            indiceEvento = 0;
            dspInicioCancion = localDspStart;
            ultimoHuecoSeguro = Random.Range(0f, Mathf.PI * 2f);

            switch (dificultad)
            {
                case 0: velocidadActual = 26f; escalaActual = 0.85f; break;
                case 1: velocidadActual = 34f; escalaActual = 1.00f; break;
                case 2: velocidadActual = 42f; escalaActual = 1.08f; break;
                default: velocidadActual = 50f; escalaActual = 1.15f; break;
            }

            emisionActiva = IsServer;
        }

        public void DetenerYLimpiar()
        {
            emisionActiva = false;
            LimpiarActivos();
        }

        private void LimpiarActivos()
        {
            for (int i = activos.Count - 1; i >= 0; i--)
            {
                if (activos[i] != null && activos[i].gameObject.activeSelf)
                    activos[i].Desactivar();
            }
            activos.Clear();
        }

        private void Update()
        {
            if (!IsServer || !emisionActiva || mapaActual == null) return;

            double tiempoCancion = AudioSettings.dspTime - dspInicioCancion;
            float tiempoVuelo = (zSpawn - zJugador) / Mathf.Max(1f, velocidadActual);

            while (indiceEvento < mapaActual.eventos.Count)
            {
                EventoMusical ev = mapaActual.eventos[indiceEvento];
                if (tiempoCancion + tiempoVuelo < ev.tiempo)
                    break;

                EmitirOleadaPorEvento(ev);
                indiceEvento++;
            }
        }

        private void EmitirOleadaPorEvento(EventoMusical ev)
        {
            TipoObstaculo tipo;
            PatronOleada patron;

            switch (ev.banda)
            {
                case BandaMusical.GravesBoom:
                    tipo = TipoObstaculo.Cubo;
                    patron = ev.intensidad > 1.85f ? PatronOleada.AnilloParcial : PatronOleada.Puerta;
                    break;
                case BandaMusical.MediosVoz:
                    tipo = TipoObstaculo.Piramide;
                    patron = ev.intensidad > 1.6f ? PatronOleada.Espiral : PatronOleada.OndaAlternada;
                    break;
                default:
                    tipo = TipoObstaculo.Octaedro;
                    patron = PatronOleada.Espiral;
                    break;
            }

            // Mantener un corredor seguro alcanzable para evitar paredes imposibles
            ultimoHuecoSeguro += Random.Range(-1.1f, 1.1f);
            float anguloBase = ultimoHuecoSeguro + Mathf.PI; // Centro del obstáculo opuesto al hueco seguro
            float velAng = (Random.value > 0.5f ? 1f : -1f) * (0.25f + dificultadActual * 0.18f);
            double spawnTime = NetworkManager.Singleton != null
                ? NetworkManager.Singleton.ServerTime.Time
                : Time.realtimeSinceStartupAsDouble;

            SpawnOleadaRpc((byte)tipo, (byte)patron, anguloBase, velocidadActual, velAng, escalaActual, spawnTime);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SpawnOleadaRpc(
            byte tipoByte,
            byte patronByte,
            float anguloBase,
            float velocidad,
            float velAngular,
            float escala,
            double serverSpawnTime)
        {
            InicializarPools();
            TipoObstaculo tipo = (TipoObstaculo)Mathf.Clamp(tipoByte, 0, 2);
            PatronOleada patron = (PatronOleada)Mathf.Clamp(patronByte, 0, 3);

            switch (patron)
            {
                case PatronOleada.Puerta:
                    SpawnUno(tipo, anguloBase - 0.55f, velocidad, velAngular * 0.4f, escala, serverSpawnTime);
                    SpawnUno(tipo, anguloBase + 0.55f, velocidad, velAngular * 0.4f, escala, serverSpawnTime);
                    if (dificultadActual >= 2)
                        SpawnUno(tipo, anguloBase, velocidad, velAngular * 0.4f, escala * 0.9f, serverSpawnTime - 0.08);
                    break;

                case PatronOleada.Espiral:
                    int cantEsp = dificultadActual >= 2 ? 4 : 3;
                    for (int i = 0; i < cantEsp; i++)
                    {
                        float a = anguloBase + i * 0.65f;
                        SpawnUno(tipo, a, velocidad, velAngular, escala * 0.92f, serverSpawnTime - i * 0.07);
                    }
                    break;

                case PatronOleada.AnilloParcial:
                    // Anillo con hueco garantizado de al menos ~100 grados
                    int totalAnillo = dificultadActual >= 2 ? 5 : 4;
                    float arcoOcupado = Mathf.PI * 1.35f;
                    for (int i = 0; i < totalAnillo; i++)
                    {
                        float t = totalAnillo > 1 ? (float)i / (totalAnillo - 1) - 0.5f : 0f;
                        float a = anguloBase + t * arcoOcupado;
                        SpawnUno(tipo, a, velocidad, velAngular * 0.25f, escala * 0.95f, serverSpawnTime);
                    }
                    break;

                case PatronOleada.OndaAlternada:
                    SpawnUno(tipo, anguloBase - 0.9f, velocidad, velAngular, escala, serverSpawnTime);
                    SpawnUno(tipo, anguloBase + 0.9f, velocidad, -velAngular, escala, serverSpawnTime - 0.10);
                    break;
            }
        }

        private void SpawnUno(
            TipoObstaculo tipo,
            float angulo,
            float velocidad,
            float velAngular,
            float escala,
            double spawnTime)
        {
            int idx = (int)tipo;
            if (pools[idx] == null || pools[idx].Count == 0) return;

            Obstaculo3D obs = pools[idx].Dequeue();
            activos.Add(obs);
            obs.zInicial = zSpawn;
            obs.Activar(angulo, velocidad, velAngular, escala, spawnTime, o =>
            {
                activos.Remove(o);
                pools[idx].Enqueue(o);
            });
        }
    }
}
