using System;
using System.Collections;
using System.Collections.Generic;
using Iris.Audio;
using Iris.Gameplay;
using Iris.Visuals;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Iris.Network
{
    public enum EstadoJuego : byte
    {
        EsperandoEnLobby = 0,
        AnalizandoYConteo = 1,
        Jugando = 2,
        Finalizada = 3
    }

    /// <summary>
    /// Máquina de estados autoritativa en red (NGO 2.x) sin congelar Time.timeScale.
    /// Sincroniza selección de canción/dificultad del Host, conteo 3-2-1-¡YA! vía ServerTime y ganador.
    /// </summary>
    public class EstadoPartidaRed : NetworkBehaviour
    {
        public static EstadoPartidaRed Instancia { get; private set; }

        [Header("Referencias de Escena")]
        public CatalogoMusica catalogoMusica;
        public AnalizadorMusicalAvanzado analizador;
        public GeneradorObstaculosRed3D generador;
        public TunelNeon3D tunel;
        public AudioSource fuenteMusica;

        public NetworkVariable<EstadoJuego> EstadoActual = new NetworkVariable<EstadoJuego>(
            EstadoJuego.EsperandoEnLobby, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> IndiceCancion = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> Dificultad = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<FixedString128Bytes> GanadorTexto = new NetworkVariable<FixedString128Bytes>(
            new FixedString128Bytes(""), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public event Action<EstadoJuego> OnEstadoCambiado;
        public event Action OnConfiguracionCambiada;
        public event Action<string> OnConteoTexto;

        public float ProgresoCancion { get; private set; }

        private double dspInicioCancionLocal;
        private float duracionCancionActual = 120f;
        private Coroutine rutinaConteo;

        private void Awake()
        {
            Instancia = this;
        }

        public override void OnNetworkSpawn()
        {
            EstadoActual.OnValueChanged += AlCambiarEstado;
            IndiceCancion.OnValueChanged += (_, __) => OnConfiguracionCambiada?.Invoke();
            Dificultad.OnValueChanged += (_, __) => OnConfiguracionCambiada?.Invoke();

            OnEstadoCambiado?.Invoke(EstadoActual.Value);
            OnConfiguracionCambiada?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            EstadoActual.OnValueChanged -= AlCambiarEstado;
        }

        private void AlCambiarEstado(EstadoJuego anterior, EstadoJuego nuevo)
        {
            OnEstadoCambiado?.Invoke(nuevo);
        }

        public void HostCambiarConfiguracion(int nuevoIndiceCancion, int nuevaDificultad)
        {
            if (!IsServer || EstadoActual.Value != EstadoJuego.EsperandoEnLobby) return;
            IndiceCancion.Value = Mathf.Clamp(nuevoIndiceCancion, 0, Mathf.Max(0, catalogoMusica.Cantidad - 1));
            Dificultad.Value = Mathf.Clamp(nuevaDificultad, 0, 3);
        }

        public async void HostIniciarPartida()
        {
            if (!IsServer) return;
            if (EstadoActual.Value != EstadoJuego.EsperandoEnLobby && EstadoActual.Value != EstadoJuego.Finalizada) return;

            EstadoActual.Value = EstadoJuego.AnalizandoYConteo;
            GanadorTexto.Value = new FixedString128Bytes("");

            var pista = catalogoMusica != null ? catalogoMusica.ObtenerPista(IndiceCancion.Value) : null;
            AudioClip clip = pista != null ? pista.clip : null;

            MapaMusical mapa = analizador != null
                ? await analizador.AnalizarClipAsync(clip, Dificultad.Value)
                : AnalizadorMusicalAvanzado.GenerarMapaRespaldoBPM(120f, Dificultad.Value);

            if (!IsSpawned || !IsServer) return;

            // Reiniciar naves para nueva ronda
            foreach (var c in NetworkManager.ConnectedClientsList)
            {
                if (c.PlayerObject != null && c.PlayerObject.TryGetComponent<NaveJugador3D>(out var nave))
                    nave.ServerReiniciarParaPartida();
            }

            double serverStartTime = NetworkManager.ServerTime.Time + 3.2;
            IniciarConteoRpc(IndiceCancion.Value, Dificultad.Value, serverStartTime);

            double localDspStart = AudioSettings.dspTime + Math.Max(0.05, serverStartTime - NetworkManager.ServerTime.Time);
            if (generador != null)
                generador.ConfigurarYComenzar(mapa, Dificultad.Value, localDspStart);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void IniciarConteoRpc(int indiceCancion, int dificultad, double serverStartTime)
        {
            if (rutinaConteo != null) StopCoroutine(rutinaConteo);
            rutinaConteo = StartCoroutine(RutinaConteoYMusica(indiceCancion, serverStartTime));
        }

        private IEnumerator RutinaConteoYMusica(int indiceCancion, double serverStartTime)
        {
            var pista = catalogoMusica != null ? catalogoMusica.ObtenerPista(indiceCancion) : null;
            AudioClip clip = pista != null ? pista.clip : null;
            duracionCancionActual = clip != null ? clip.length : 120f;

            double delta = Math.Max(0.05, serverStartTime - NetworkManager.ServerTime.Time);
            dspInicioCancionLocal = AudioSettings.dspTime + delta;

            if (fuenteMusica != null)
            {
                fuenteMusica.Stop();
                fuenteMusica.clip = clip;
                fuenteMusica.loop = false;
                if (clip != null)
                    fuenteMusica.PlayScheduled(dspInicioCancionLocal);
            }

            int ultimoPaso = 4;
            while (NetworkManager.Singleton != null && NetworkManager.ServerTime.Time < serverStartTime)
            {
                double restante = serverStartTime - NetworkManager.ServerTime.Time;
                int paso = restante > 2.15 ? 3 : (restante > 1.10 ? 2 : 1);
                if (paso != ultimoPaso)
                {
                    ultimoPaso = paso;
                    OnConteoTexto?.Invoke(paso.ToString());
                    SintetizadorSFX.Instancia?.ReproducirConteo(false);
                }
                yield return null;
            }

            OnConteoTexto?.Invoke("¡YA!");
            SintetizadorSFX.Instancia?.ReproducirConteo(true);

            if (IsServer)
                EstadoActual.Value = EstadoJuego.Jugando;

            yield return new WaitForSeconds(0.65f);
            OnConteoTexto?.Invoke(string.Empty);
        }

        public void HostVolverALobby()
        {
            if (!IsServer) return;
            DetenerPartidaRpc();
            EstadoActual.Value = EstadoJuego.EsperandoEnLobby;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DetenerPartidaRpc()
        {
            if (rutinaConteo != null) StopCoroutine(rutinaConteo);
            if (fuenteMusica != null) fuenteMusica.Stop();
            if (generador != null) generador.DetenerYLimpiar();
            OnConteoTexto?.Invoke(string.Empty);
            ProgresoCancion = 0f;
        }

        private void Update()
        {
            if (analizador != null)
                analizador.ActualizarReactividadEnVivo(fuenteMusica);

            if (EstadoActual.Value != EstadoJuego.Jugando) return;

            double transcurrido = Math.Max(0.0, AudioSettings.dspTime - dspInicioCancionLocal);
            ProgresoCancion = Mathf.Clamp01((float)(transcurrido / Mathf.Max(1f, duracionCancionActual)));

            if (!IsServer) return;

            var naves = FindObjectsByType<NaveJugador3D>(FindObjectsSortMode.None);
            int vivas = 0;
            NaveJugador3D ganadora = null;
            int mejorPuntaje = -1;

            foreach (var n in naves)
            {
                if (!n.IsSpawned) continue;
                if (n.EstaViva.Value) vivas++;
                if (n.Puntaje.Value > mejorPuntaje)
                {
                    mejorPuntaje = n.Puntaje.Value;
                    ganadora = n;
                }
            }

            bool cancionTermino = transcurrido >= duracionCancionActual;
            if ((naves.Length > 0 && vivas == 0) || cancionTermino)
            {
                string msg = ganadora != null
                    ? $"¡GANADOR: JUGADOR {ganadora.OwnerClientId + 1}! ({ganadora.Puntaje.Value} pts)"
                    : "PARTIDA FINALIZADA";

                GanadorTexto.Value = new FixedString128Bytes(msg);
                DetenerPartidaRpc();
                EstadoActual.Value = EstadoJuego.Finalizada;
            }
        }
    }
}
