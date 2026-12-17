using System;
using Iris.Audio;
using Iris.Network;
using Iris.Visuals;
using Unity.Netcode;
using UnityEngine;

namespace Iris.Gameplay
{
    /// <summary>
    /// Nave 3D del jugador en red: órbita suave dentro del túnel, i-frames de 0.8s,
    /// escudo hexagonal Mega Turbo, Near-Miss, Combo x1-x5 y transición a Modo Espectador.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class NaveJugador3D : NetworkBehaviour
    {
        private static readonly int IdDamageFlash = Shader.PropertyToID("_DamageFlash");
        private static readonly int IdAccentColor = Shader.PropertyToID("_AccentColor");

        [Header("Movimiento en Túnel")]
        public float radioOrbita = 5.05f;
        public float velocidadGiro = 2.65f;
        public float maxBanking = 38f;
        public int vidasMaximas = 20;

        [Header("Referencias Visuales (Auto-enlazadas)")]
        public MeshRenderer rendererCasco;
        public MeshRenderer rendererCabina;
        public GameObject escudoHexagonal;
        public Transform conoLlamaIzq;
        public Transform conoLlamaDer;
        public TrailRenderer estelaIzq;
        public TrailRenderer estelaDer;
        public ParticleSystem particulasPropulsor;
        public Light luzNave;

        // Estado visual/movimiento (Owner-write)
        public NetworkVariable<float> AnguloOrbital = new NetworkVariable<float>(
            -Mathf.PI * 0.5f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public NetworkVariable<float> Inclinacion = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public NetworkVariable<bool> TurboActivo = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public NetworkVariable<bool> MegaTurboActivo = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Estado autoritativo de partida (Server-write)
        public NetworkVariable<int> Vidas = new NetworkVariable<int>(
            20, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Puntaje = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Combo = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> ComboMaximo = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> NearMisses = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> EstaViva = new NetworkVariable<bool>(
            true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public float EnergiaMegaTurbo { get; private set; } = 1f;

        public static event Action<int> OnLocalNearMiss;

        private float iFramesRestantes;
        private float acumuladorPuntos;
        private float acumuladorSupervivencia;
        private int nearMissParaSiguienteCombo;
        private float giroSuave;
        private MaterialPropertyBlock propBlock;
        private CamaraSeguimiento3D camaraSeguimiento;
        private TunelNeon3D tunel;

        private void Awake()
        {
            propBlock = new MaterialPropertyBlock();
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.65f;
        }

        public override void OnNetworkSpawn()
        {
            AplicarIdentidadColor();
            camaraSeguimiento = FindFirstObjectByType<CamaraSeguimiento3D>();
            tunel = FindFirstObjectByType<TunelNeon3D>();

            if (IsOwner)
            {
                AnguloOrbital.Value = OwnerClientId == 0 ? -Mathf.PI * 0.5f : -Mathf.PI * 0.5f + 0.45f;
                if (camaraSeguimiento != null)
                    camaraSeguimiento.AsignarObjetivo(transform);
            }

            EstaViva.OnValueChanged += AlCambiarViva;
            ActualizarVisibilidad();
        }

        public override void OnNetworkDespawn()
        {
            EstaViva.OnValueChanged -= AlCambiarViva;
        }

        public void ServerReiniciarParaPartida()
        {
            if (!IsServer) return;
            Vidas.Value = vidasMaximas;
            Puntaje.Value = 0;
            Combo.Value = 1;
            ComboMaximo.Value = 1;
            NearMisses.Value = 0;
            EstaViva.Value = true;
        }

        private void AlCambiarViva(bool antes, bool ahora)
        {
            ActualizarVisibilidad();
            if (IsOwner && !ahora)
            {
                // Activar Modo Espectador hacia el compañero sobreviviente
                var todas = FindObjectsByType<NaveJugador3D>(FindObjectsSortMode.None);
                foreach (var n in todas)
                {
                    if (n != this && n.EstaViva.Value && camaraSeguimiento != null)
                    {
                        camaraSeguimiento.AsignarObjetivo(n.transform);
                        break;
                    }
                }
            }
            else if (IsOwner && ahora && camaraSeguimiento != null)
            {
                camaraSeguimiento.AsignarObjetivo(transform);
            }
        }

        private void ActualizarVisibilidad()
        {
            bool viva = EstaViva.Value;
            if (rendererCasco != null) rendererCasco.enabled = viva;
            if (rendererCabina != null) rendererCabina.enabled = viva;
            if (luzNave != null) luzNave.enabled = viva;
            if (estelaIzq != null) estelaIzq.emitting = viva;
            if (estelaDer != null) estelaDer.emitting = viva;
            if (particulasPropulsor != null)
            {
                if (viva && !particulasPropulsor.isPlaying) particulasPropulsor.Play();
                else if (!viva && particulasPropulsor.isPlaying) particulasPropulsor.Stop();
            }
        }

        private static readonly Color[] PaletaNave =
        {
            new Color(0.0f, 0.95f, 1.0f, 1f), // Cian
            new Color(0.2f, 0.55f, 1.0f, 1f), // Azul Eléctrico
            new Color(0.65f, 0.25f, 1.0f, 1f), // Violeta
            new Color(1.0f, 0.15f, 0.65f, 1f), // Magenta
            new Color(1.0f, 0.25f, 0.35f, 1f)  // Neón Rosa
        };

        private Color ObtenerColorDinamicoNave()
        {
            if (MegaTurboActivo.Value || Combo.Value >= 5)
                return new Color(1.0f, 0.85f, 0.15f, 1f);

            float fase = OwnerClientId == 0 ? 0f : 2.5f;
            float t = (Time.time * 0.35f + fase) % PaletaNave.Length;
            int idx = Mathf.FloorToInt(t);
            int next = (idx + 1) % PaletaNave.Length;
            return Color.Lerp(PaletaNave[idx], PaletaNave[next], t - idx);
        }

        private void AplicarIdentidadColor()
        {
            Color baseCol = ObtenerColorDinamicoNave();
            Color hdrColor = baseCol * 2.3f;
            hdrColor.a = 1f;

            if (rendererCasco != null)
            {
                float flash = iFramesRestantes > 0f ? (0.5f + 0.5f * Mathf.Sin(Time.time * 38f)) : 0f;
                rendererCasco.GetPropertyBlock(propBlock);
                propBlock.SetColor(IdAccentColor, hdrColor);
                propBlock.SetFloat(IdDamageFlash, flash);
                rendererCasco.SetPropertyBlock(propBlock);
            }
            if (luzNave != null) luzNave.color = baseCol;
            if (estelaIzq != null) { estelaIzq.startColor = baseCol; estelaIzq.endColor = new Color(baseCol.r, baseCol.g, baseCol.b, 0f); }
            if (estelaDer != null) { estelaDer.startColor = baseCol; estelaDer.endColor = new Color(baseCol.r, baseCol.g, baseCol.b, 0f); }
        }

        private void Update()
        {
            if (!IsSpawned) return;

            bool jugando = EstadoPartidaRed.Instancia != null &&
                           EstadoPartidaRed.Instancia.EstadoActual.Value == EstadoJuego.Jugando;

            if (IsOwner && EstaViva.Value)
            {
                ActualizarControlLocal(jugando);
            }

            ActualizarTransformYVisuales();
        }

        private void ActualizarControlLocal(bool jugando)
        {
            float dt = Time.deltaTime;
            var inp = EntradaJugador.Instancia;
            float giro = inp != null ? inp.Giro : 0f;
            bool quiereTurbo = inp != null && inp.Turbo;
            bool quiereMega = inp != null && inp.MegaTurbo;
            bool freno = inp != null && inp.Freno;

            if (quiereMega && EnergiaMegaTurbo > 0.05f)
            {
                EnergiaMegaTurbo = Mathf.Max(0f, EnergiaMegaTurbo - dt * 0.35f);
                MegaTurboActivo.Value = true;
                TurboActivo.Value = false;
            }
            else
            {
                MegaTurboActivo.Value = false;
                TurboActivo.Value = quiereTurbo;
                EnergiaMegaTurbo = Mathf.Min(1f, EnergiaMegaTurbo + dt * 0.06f);
            }

            float multGiro = MegaTurboActivo.Value ? 1.45f : (TurboActivo.Value ? 1.25f : (freno ? 0.65f : 1f));
            giroSuave = Mathf.Lerp(giroSuave, giro, dt * 11f);
            AnguloOrbital.Value += giroSuave * velocidadGiro * multGiro * dt;
            Inclinacion.Value = -giroSuave * maxBanking;

            if (camaraSeguimiento != null)
            {
                camaraSeguimiento.TurboActivo = TurboActivo.Value;
                camaraSeguimiento.MegaTurboActivo = MegaTurboActivo.Value;
                camaraSeguimiento.GiroNormalizado = giroSuave;
            }

            if (tunel != null)
            {
                float velTunel = MegaTurboActivo.Value ? 2.4f : (TurboActivo.Value ? 1.65f : (freno ? 0.65f : 1.0f));
                tunel.MultiplicadorVelocidad = velTunel;
                tunel.ModoFeverActivo = Combo.Value >= 5;
            }

            if (iFramesRestantes > 0f)
                iFramesRestantes = Mathf.Max(0f, iFramesRestantes - dt);

            if (jugando)
            {
                float multPuntos = MegaTurboActivo.Value ? 2.5f : (TurboActivo.Value ? 1.5f : 1.0f);
                acumuladorPuntos += dt * 40f * Combo.Value * multPuntos;
                if (acumuladorPuntos >= 15f)
                {
                    int deltaPts = Mathf.FloorToInt(acumuladorPuntos);
                    acumuladorPuntos -= deltaPts;
                    SumarPuntajeServerRpc(deltaPts, false);
                }

                acumuladorSupervivencia += dt;
                if (acumuladorSupervivencia >= 10f)
                {
                    acumuladorSupervivencia = 0f;
                    IntentarSubirComboServerRpc();
                }
            }
        }

        private void ActualizarTransformYVisuales()
        {
            float ang = AnguloOrbital.Value;
            float flotacion = Mathf.Sin(Time.time * 4.5f) * 0.05f;
            float r = radioOrbita + flotacion;

            transform.position = new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f);

            // Orientar base de la nave hacia la pared del túnel + banking suave
            float degBase = (ang * Mathf.Rad2Deg) + 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, degBase + Inclinacion.Value);

            if (escudoHexagonal != null)
                escudoHexagonal.SetActive(EstaViva.Value && MegaTurboActivo.Value);

            float largoLlama = MegaTurboActivo.Value ? 1.7f : (TurboActivo.Value ? 1.3f : 0.85f);
            largoLlama += Mathf.Sin(Time.time * 42f) * 0.12f;
            if (conoLlamaIzq != null) conoLlamaIzq.localScale = new Vector3(1f, 1f, largoLlama);
            if (conoLlamaDer != null) conoLlamaDer.localScale = new Vector3(1f, 1f, largoLlama);

            AplicarIdentidadColor();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsOwner || !EstaViva.Value) return;
            if (EstadoPartidaRed.Instancia == null || EstadoPartidaRed.Instancia.EstadoActual.Value != EstadoJuego.Jugando) return;

            if (other.TryGetComponent<DetectorNearMiss>(out var detector))
            {
                if (detector.obstaculoPadre != null && detector.obstaculoPadre.NearMissDisponible)
                {
                    detector.obstaculoPadre.MarcarNearMissConsumido();
                    EnergiaMegaTurbo = Mathf.Min(1f, EnergiaMegaTurbo + 0.15f);
                    int bonus = 150 * Combo.Value;
                    OnLocalNearMiss?.Invoke(bonus);
                    SintetizadorSFX.Instancia?.ReproducirNearMiss();
                    SumarPuntajeServerRpc(bonus, true);
                }
                return;
            }

            if (other.TryGetComponent<Obstaculo3D>(out var obs))
            {
                if (iFramesRestantes > 0f) return;

                obs.ConsumirPorImpacto();
                iFramesRestantes = 0.80f;
                SintetizadorSFX.Instancia?.ReproducirImpacto();
                camaraSeguimiento?.ActivarMicroShake(0.32f);

                if (!MegaTurboActivo.Value)
                    ReportarImpactoServerRpc();
            }
        }

        [Rpc(SendTo.Server)]
        private void SumarPuntajeServerRpc(int puntos, bool esNearMiss)
        {
            if (!EstaViva.Value) return;
            Puntaje.Value += puntos;
            if (esNearMiss)
            {
                NearMisses.Value += 1;
                nearMissParaSiguienteCombo++;
                if (nearMissParaSiguienteCombo >= 2)
                {
                    nearMissParaSiguienteCombo = 0;
                    SubirComboInterno();
                }
            }
        }

        [Rpc(SendTo.Server)]
        private void IntentarSubirComboServerRpc()
        {
            if (!EstaViva.Value) return;
            SubirComboInterno();
        }

        private void SubirComboInterno()
        {
            if (Combo.Value < 5)
            {
                Combo.Value += 1;
                if (Combo.Value > ComboMaximo.Value)
                    ComboMaximo.Value = Combo.Value;
            }
        }

        [Rpc(SendTo.Server)]
        private void ReportarImpactoServerRpc()
        {
            if (!EstaViva.Value) return;
            Combo.Value = 1;
            nearMissParaSiguienteCombo = 0;
            Vidas.Value = Mathf.Max(0, Vidas.Value - 1);
            if (Vidas.Value <= 0)
                EstaViva.Value = false;
        }
    }
}
