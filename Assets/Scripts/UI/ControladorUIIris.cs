using System;
using System.Collections;
using System.Text;
using System.Threading.Tasks;
using Iris.Audio;
using Iris.Core;
using Iris.Gameplay;
using Iris.Network;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.UI;

namespace Iris.UI
{
    /// <summary>
    /// Controlador integral de la UI neón en Canvas + TextMeshPro (cero OnGUI).
    /// Gestiona Login Firebase, Lobby Host/Cliente, Conteo 3-2-1-¡YA!, HUD en vivo,
    /// Pausa local (sin congelar Time.timeScale) y Resultados.
    /// </summary>
    public class ControladorUIIris : MonoBehaviour
    {
        private const float TimeoutSegundos = 15f;
        private static readonly string[] NombresDificultad = { "FÁCIL", "NORMAL", "DIFÍCIL", "MUY DIFÍCIL" };

        [Header("Servicios")]
        public ResultadosFirebaseIris servicioFirebase;
        public EstadoPartidaRed estadoPartida;
        public CatalogoMusica catalogoMusica;
        public AudioSource fuenteMusica;

        [Header("Paneles")]
        public GameObject panelLogin;
        public GameObject panelLobby;
        public GameObject overlayConteo;
        public GameObject hudPartida;
        public GameObject panelPausa;
        public GameObject panelResultados;

        [Header("Login Firebase")]
        public TMP_InputField inputCorreo;
        public TMP_InputField inputClave;
        public Button btnIniciarSesion;
        public Button btnRegistrarCuenta;
        public TMP_Text txtEstadoLogin;

        [Header("Lobby Multijugador")]
        public TMP_Text txtPerfilLobby;
        public Button btnConsultarRecord;
        public Button btnCerrarSesion;
        public TMP_InputField inputIP;
        public Button btnHost;
        public Button btnCliente;
        public TMP_Dropdown dropdownCancion;
        public TMP_Dropdown dropdownDificultad;
        public TMP_Text txtSeleccionHostMirror;
        public TMP_Text txtJugadoresLobby;
        public TMP_Text txtEstadoLobby;
        public Button btnIniciarPartida;

        [Header("Conteo 3-2-1")]
        public TMP_Text txtConteoNumero;
        public TMP_Text txtConteoSubtitulo;

        [Header("HUD en Partida")]
        public TMP_Text txtVidas;
        public Image barraVidas;
        public Image barraMegaTurbo;
        public TMP_Text txtPuntaje;
        public TMP_Text txtCombo;
        public TMP_Text txtNearMissPopup;
        public Image barraProgresoCancion;
        public TMP_Text txtRivalInfo;
        public GameObject bannerEspectador;

        [Header("Pausa Local")]
        public Slider sliderVolumenMusica;
        public Slider sliderVolumenSFX;
        public Button btnContinuarPausa;
        public Button btnSalirLobbyPausa;

        [Header("Resultados")]
        public TMP_Text txtGanador;
        public TMP_Text txtResumenJugadores;
        public TMP_Text txtEstadoGuardado;
        public Button btnGuardarFirebase;
        public Button btnJugarDeNuevo;
        public Button btnVolverLobbyResultados;

        private bool sesionIniciada;
        private bool pausaAbierta;
        private bool callbacksRedRegistrados;
        private float timerNearMissPopup;
        private float escalaConteoAnim = 1f;
        private readonly StringBuilder sb = new StringBuilder(256);

        private void Start()
        {
            MostrarSoloPanel(panelLogin);

            if (inputIP != null && string.IsNullOrWhiteSpace(inputIP.text))
                inputIP.text = "127.0.0.1";

            PoblarSelectoresLobby();
            SuscribirEventos();
            ActualizarEstadoLogin("Inicie sesión con su cuenta de prueba (o cree una nueva).");
        }

        private void OnDestroy()
        {
            NaveJugador3D.OnLocalNearMiss -= AlOcurrirNearMiss;
            DesregistrarCallbacksRed();
        }

        private void PoblarSelectoresLobby()
        {
            if (dropdownCancion != null && catalogoMusica != null)
            {
                dropdownCancion.ClearOptions();
                var opts = new System.Collections.Generic.List<string>();
                for (int i = 0; i < catalogoMusica.Cantidad; i++)
                    opts.Add(catalogoMusica.ObtenerTitulo(i));
                if (opts.Count == 0) opts.Add("Pista Sintetizada (Respaldo)");
                dropdownCancion.AddOptions(opts);
            }

            if (dropdownDificultad != null)
            {
                dropdownDificultad.ClearOptions();
                dropdownDificultad.AddOptions(new System.Collections.Generic.List<string>(NombresDificultad));
                dropdownDificultad.value = 1;
            }
        }

        private void SuscribirEventos()
        {
            if (btnIniciarSesion != null) btnIniciarSesion.onClick.AddListener(AlPulsarIniciarSesion);
            if (btnRegistrarCuenta != null) btnRegistrarCuenta.onClick.AddListener(AlPulsarRegistrarCuenta);
            if (btnConsultarRecord != null) btnConsultarRecord.onClick.AddListener(AlPulsarConsultarRecord);
            if (btnCerrarSesion != null) btnCerrarSesion.onClick.AddListener(AlPulsarCerrarSesion);

            if (btnHost != null) btnHost.onClick.AddListener(AlPulsarHost);
            if (btnCliente != null) btnCliente.onClick.AddListener(AlPulsarCliente);
            if (btnIniciarPartida != null) btnIniciarPartida.onClick.AddListener(AlPulsarIniciarPartida);

            if (dropdownCancion != null) dropdownCancion.onValueChanged.AddListener(_ => NotificarConfigHost());
            if (dropdownDificultad != null) dropdownDificultad.onValueChanged.AddListener(_ => NotificarConfigHost());

            if (sliderVolumenMusica != null)
            {
                sliderVolumenMusica.value = fuenteMusica != null ? fuenteMusica.volume : 0.85f;
                sliderVolumenMusica.onValueChanged.AddListener(v => { if (fuenteMusica != null) fuenteMusica.volume = v; });
            }
            if (sliderVolumenSFX != null)
            {
                sliderVolumenSFX.value = SintetizadorSFX.Instancia != null ? SintetizadorSFX.Instancia.Volumen : 0.8f;
                sliderVolumenSFX.onValueChanged.AddListener(v => { if (SintetizadorSFX.Instancia != null) SintetizadorSFX.Instancia.Volumen = v; });
            }

            if (btnContinuarPausa != null) btnContinuarPausa.onClick.AddListener(() => AlternarPausa(false));
            if (btnSalirLobbyPausa != null) btnSalirLobbyPausa.onClick.AddListener(AlPulsarSalirAlLobby);

            if (btnGuardarFirebase != null) btnGuardarFirebase.onClick.AddListener(AlPulsarGuardarFirebase);
            if (btnJugarDeNuevo != null) btnJugarDeNuevo.onClick.AddListener(AlPulsarIniciarPartida);
            if (btnVolverLobbyResultados != null) btnVolverLobbyResultados.onClick.AddListener(AlPulsarSalirAlLobby);

            if (estadoPartida != null)
            {
                estadoPartida.OnEstadoCambiado += AlCambiarEstadoJuego;
                estadoPartida.OnConfiguracionCambiada += ActualizarMirrorConfiguracion;
                estadoPartida.OnConteoTexto += AlCambiarTextoConteo;
            }

            NaveJugador3D.OnLocalNearMiss += AlOcurrirNearMiss;
        }

        private void MostrarSoloPanel(GameObject panelActivo)
        {
            GameObject[] todos = { panelLogin, panelLobby, overlayConteo, hudPartida, panelResultados };
            foreach (var p in todos)
            {
                if (p == null) continue;
                bool activo = p == panelActivo;
                p.SetActive(activo);
                if (activo && p.TryGetComponent<CanvasGroup>(out var cg))
                    StartCoroutine(AnimarFadePanel(cg));
            }
            if (panelPausa != null) panelPausa.SetActive(false);
            pausaAbierta = false;
        }

        private static IEnumerator AnimarFadePanel(CanvasGroup cg)
        {
            cg.alpha = 0f;
            float t = 0f;
            while (t < 1f && cg != null)
            {
                t += Time.unscaledDeltaTime * 5.5f;
                cg.alpha = Mathf.Clamp01(t);
                yield return null;
            }
            if (cg != null) cg.alpha = 1f;
        }

        // ==================== LOGIN FIREBASE ====================

        private async void AlPulsarIniciarSesion()
        {
            await AutenticarAsync(false);
        }

        private async void AlPulsarRegistrarCuenta()
        {
            await AutenticarAsync(true);
        }

        private async Task AutenticarAsync(bool registrar)
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            if (servicioFirebase == null)
            {
                ActualizarEstadoLogin("Error: falta ResultadosFirebaseIris en escena.");
                return;
            }

            string correo = inputCorreo != null ? inputCorreo.text : string.Empty;
            string clave = inputClave != null ? inputClave.text : string.Empty;
            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
            {
                ActualizarEstadoLogin("Ingrese correo y contraseña.");
                return;
            }

            SetBotonesLoginInteractivos(false);
            ActualizarEstadoLogin(registrar ? "Creando cuenta..." : "Iniciando sesión...");

            try
            {
                Task t = registrar
                    ? servicioFirebase.RegistrarCuentaAsync(correo, clave)
                    : servicioFirebase.IniciarSesionAsync(correo, clave);

                await ConTimeout(t, TimeoutSegundos);
                sesionIniciada = true;
                MostrarSoloPanel(panelLobby);
                ActualizarLobbyUI();
                _ = CargarResumenLobbyAsync();
            }
            catch (Exception ex)
            {
                ActualizarEstadoLogin($"Error: {ex.Message}");
                SetBotonesLoginInteractivos(true);
            }
        }

        private async void AlPulsarConsultarRecord()
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            await CargarResumenLobbyAsync();
        }

        private async Task CargarResumenLobbyAsync()
        {
            if (servicioFirebase == null || !servicioFirebase.SesionActiva) return;

            string correo = servicioFirebase.CorreoActual;
            if (txtPerfilLobby != null)
                txtPerfilLobby.text = $"{correo}  |  Consultando Firestore...";

            try
            {
                var resumen = await ConTimeout(servicioFirebase.CargarResumenAsync(), TimeoutSegundos);
                if (txtPerfilLobby != null)
                {
                    if (resumen.tieneDatos)
                        txtPerfilLobby.text = $"{correo}  |  Mejor Récord: {resumen.mejorPuntaje:N0} pts  |  Último: {resumen.ultimoPuntaje:N0} pts (x{resumen.comboMax})";
                    else
                        txtPerfilLobby.text = $"{correo}  |  Sin puntaje guardado aún";
                }
            }
            catch (Exception ex)
            {
                if (txtPerfilLobby != null)
                    txtPerfilLobby.text = $"{correo}  |  Error al consultar: {ex.Message}";
            }
        }

        private void AlPulsarCerrarSesion()
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();

            servicioFirebase?.CerrarSesion();
            sesionIniciada = false;
            SetBotonesLoginInteractivos(true);
            if (inputClave != null) inputClave.text = string.Empty;
            MostrarSoloPanel(panelLogin);
            ActualizarEstadoLogin("Sesión cerrada. Puede ingresar con otra cuenta.");
        }

        private void SetBotonesLoginInteractivos(bool v)
        {
            if (btnIniciarSesion != null) btnIniciarSesion.interactable = v;
            if (btnRegistrarCuenta != null) btnRegistrarCuenta.interactable = v;
        }

        private void ActualizarEstadoLogin(string msg)
        {
            if (txtEstadoLogin != null) txtEstadoLogin.text = msg;
        }

        // ==================== LOBBY MULTIJUGADOR ====================

        private void AlPulsarHost()
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            if (NetworkManager.Singleton == null) return;

            RegistrarCallbacksRed();
            ConfigurarTransporteIP("0.0.0.0");

            if (NetworkManager.Singleton.StartHost())
            {
                if (txtEstadoLobby != null) txtEstadoLobby.text = "Sala creada (Host). Elige canción y dificultad.";
                NotificarConfigHost();
                ActualizarLobbyUI();
            }
            else if (txtEstadoLobby != null)
            {
                txtEstadoLobby.text = "No se pudo iniciar el Host.";
            }
        }

        private void AlPulsarCliente()
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            if (NetworkManager.Singleton == null) return;

            RegistrarCallbacksRed();
            string ip = inputIP != null && !string.IsNullOrWhiteSpace(inputIP.text) ? inputIP.text.Trim() : "127.0.0.1";
            ConfigurarTransporteIP(ip);

            if (NetworkManager.Singleton.StartClient())
            {
                if (txtEstadoLobby != null) txtEstadoLobby.text = $"Conectando a {ip}:7777...";
                ActualizarLobbyUI();
            }
            else if (txtEstadoLobby != null)
            {
                txtEstadoLobby.text = "No se pudo iniciar conexión como Cliente.";
            }
        }

        private static void ConfigurarTransporteIP(string ip)
        {
            var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (utp != null)
                utp.SetConnectionData(ip, 7777);
        }

        private void NotificarConfigHost()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || estadoPartida == null) return;
            int idxCancion = dropdownCancion != null ? dropdownCancion.value : 0;
            int dif = dropdownDificultad != null ? dropdownDificultad.value : 1;
            estadoPartida.HostCambiarConfiguracion(idxCancion, dif);
        }

        private void AlPulsarIniciarPartida()
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && estadoPartida != null)
                estadoPartida.HostIniciarPartida();
        }

        private void AlPulsarSalirAlLobby()
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && estadoPartida != null)
                estadoPartida.HostVolverALobby();
            else
                MostrarSoloPanel(panelLobby);
        }

        private void ActualizarLobbyUI()
        {
            bool conectado = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
            bool esHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

            if (btnHost != null) btnHost.interactable = !conectado;
            if (btnCliente != null) btnCliente.interactable = !conectado;
            if (inputIP != null) inputIP.interactable = !conectado;

            if (dropdownCancion != null) dropdownCancion.interactable = esHost;
            if (dropdownDificultad != null) dropdownDificultad.interactable = esHost;
            if (btnIniciarPartida != null) btnIniciarPartida.interactable = esHost;

            ActualizarMirrorConfiguracion();
            ActualizarListaJugadoresLobby();
        }

        private void ActualizarMirrorConfiguracion()
        {
            if (estadoPartida == null) return;
            int idxC = estadoPartida.IndiceCancion.Value;
            int dif = estadoPartida.Dificultad.Value;
            string titulo = catalogoMusica != null ? catalogoMusica.ObtenerTitulo(idxC) : "Pista";
            string nomDif = NombresDificultad[Mathf.Clamp(dif, 0, NombresDificultad.Length - 1)];

            if (txtSeleccionHostMirror != null)
                txtSeleccionHostMirror.text = $"Selección del Host:\nCanción: {titulo}\nDificultad: {nomDif}";

            if (NetworkManager.Singleton != null && !NetworkManager.Singleton.IsServer)
            {
                if (dropdownCancion != null) dropdownCancion.SetValueWithoutNotify(idxC);
                if (dropdownDificultad != null) dropdownDificultad.SetValueWithoutNotify(dif);
            }
        }

        private void ActualizarListaJugadoresLobby()
        {
            if (txtJugadoresLobby == null) return;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                txtJugadoresLobby.text = "Desconectado — Elige Crear Sala (Host) o Unirse (Cliente).";
                return;
            }

            var naves = FindObjectsByType<NaveJugador3D>(FindObjectsSortMode.None);
            sb.Clear();
            sb.AppendLine($"Jugadores conectados ({naves.Length}/2):");
            foreach (var n in naves)
            {
                string rol = n.OwnerClientId == 0 ? "Host" : "Cliente";
                string tu = n.IsOwner ? " (Tú)" : "";
                sb.AppendLine($"• Jugador {n.OwnerClientId + 1} [{rol}]{tu}");
            }
            txtJugadoresLobby.text = sb.ToString();
        }

        // ==================== ESTADOS Y HUD ====================

        private void AlCambiarEstadoJuego(EstadoJuego nuevo)
        {
            switch (nuevo)
            {
                case EstadoJuego.EsperandoEnLobby:
                    MostrarSoloPanel(panelLobby);
                    ActualizarLobbyUI();
                    if (sesionIniciada) _ = CargarResumenLobbyAsync();
                    break;
                case EstadoJuego.AnalizandoYConteo:
                    MostrarSoloPanel(overlayConteo);
                    if (txtConteoSubtitulo != null && estadoPartida != null)
                    {
                        string titulo = catalogoMusica != null ? catalogoMusica.ObtenerTitulo(estadoPartida.IndiceCancion.Value) : "";
                        string dif = NombresDificultad[Mathf.Clamp(estadoPartida.Dificultad.Value, 0, 3)];
                        txtConteoSubtitulo.text = $"{titulo}  •  {dif}";
                    }
                    break;
                case EstadoJuego.Jugando:
                    MostrarSoloPanel(hudPartida);
                    if (txtNearMissPopup != null) txtNearMissPopup.gameObject.SetActive(false);
                    break;
                case EstadoJuego.Finalizada:
                    MostrarSoloPanel(panelResultados);
                    MostrarResultados();
                    break;
            }
        }

        private void AlCambiarTextoConteo(string texto)
        {
            if (txtConteoNumero != null)
            {
                txtConteoNumero.text = texto;
                escalaConteoAnim = 1.45f;
                txtConteoNumero.transform.localScale = Vector3.one * escalaConteoAnim;
            }
        }

        private void AlOcurrirNearMiss(int bonus)
        {
            if (txtNearMissPopup == null) return;
            txtNearMissPopup.text = $"¡ESQUIVE +{bonus}!";
            txtNearMissPopup.gameObject.SetActive(true);
            txtNearMissPopup.transform.localScale = Vector3.one * 1.35f;
            timerNearMissPopup = 0.85f;
        }

        private void Update()
        {
            if (txtConteoNumero != null && escalaConteoAnim > 1.001f)
            {
                escalaConteoAnim = Mathf.Lerp(escalaConteoAnim, 1f, Time.unscaledDeltaTime * 8f);
                txtConteoNumero.transform.localScale = Vector3.one * escalaConteoAnim;
            }

            if (panelLobby != null && panelLobby.activeSelf)
                ActualizarListaJugadoresLobby();

            if (estadoPartida == null) return;

            if (estadoPartida.EstadoActual.Value == EstadoJuego.Jugando)
            {
                if (EntradaJugador.Instancia != null && EntradaJugador.Instancia.PausaPresionada)
                    AlternarPausa(!pausaAbierta);

                ActualizarHUDEnVivo();
            }
        }

        private void AlternarPausa(bool abrir)
        {
            pausaAbierta = abrir;
            if (panelPausa != null) panelPausa.SetActive(pausaAbierta);
        }

        private void ActualizarHUDEnVivo()
        {
            if (barraProgresoCancion != null)
                barraProgresoCancion.fillAmount = estadoPartida.ProgresoCancion;

            if (timerNearMissPopup > 0f)
            {
                timerNearMissPopup -= Time.deltaTime;
                if (txtNearMissPopup != null)
                    txtNearMissPopup.transform.localScale = Vector3.Lerp(txtNearMissPopup.transform.localScale, Vector3.one, Time.deltaTime * 10f);
                if (timerNearMissPopup <= 0f && txtNearMissPopup != null)
                    txtNearMissPopup.gameObject.SetActive(false);
            }

            NaveJugador3D local = null;
            NaveJugador3D rival = null;
            var naves = FindObjectsByType<NaveJugador3D>(FindObjectsSortMode.None);
            foreach (var n in naves)
            {
                if (!n.IsSpawned) continue;
                if (n.IsOwner) local = n;
                else rival = n;
            }

            if (local != null)
            {
                if (txtVidas != null) txtVidas.text = $"VIDAS: {local.Vidas.Value} / {local.vidasMaximas}";
                if (barraVidas != null) barraVidas.fillAmount = local.Vidas.Value / (float)Mathf.Max(1, local.vidasMaximas);
                if (barraMegaTurbo != null) barraMegaTurbo.fillAmount = local.EnergiaMegaTurbo;
                if (txtPuntaje != null) txtPuntaje.text = local.Puntaje.Value.ToString("N0");
                if (txtCombo != null)
                {
                    int c = local.Combo.Value;
                    txtCombo.text = c >= 5 ? "FEVER  x5" : $"COMBO  x{c}";
                    txtCombo.color = c >= 5 ? new Color(1f, 0.85f, 0.15f)
                        : (c == 4 ? new Color(1f, 0.25f, 0.75f)
                        : (c == 3 ? new Color(0.25f, 0.65f, 1f)
                        : (c == 2 ? Color.cyan : Color.white)));
                }
                if (bannerEspectador != null) bannerEspectador.SetActive(!local.EstaViva.Value);
            }

            if (txtRivalInfo != null)
            {
                if (rival != null)
                    txtRivalInfo.text = $"RIVAL (J{rival.OwnerClientId + 1})\nVidas: {rival.Vidas.Value}  |  Pts: {rival.Puntaje.Value:N0}";
                else
                    txtRivalInfo.text = "MODO SOLITARIO";
            }
        }

        private void MostrarResultados()
        {
            if (txtGanador != null && estadoPartida != null)
                txtGanador.text = estadoPartida.GanadorTexto.Value.ToString();

            var naves = FindObjectsByType<NaveJugador3D>(FindObjectsSortMode.None);
            sb.Clear();
            foreach (var n in naves)
            {
                if (!n.IsSpawned) continue;
                string tu = n.IsOwner ? " (Tú)" : "";
                sb.AppendLine($"Jugador {n.OwnerClientId + 1}{tu}:  {n.Puntaje.Value:N0} pts  |  Combo Max x{n.ComboMaximo.Value}  |  Esquives: {n.NearMisses.Value}");
            }
            if (txtResumenJugadores != null) txtResumenJugadores.text = sb.ToString();

            bool esHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
            if (btnJugarDeNuevo != null) btnJugarDeNuevo.interactable = esHost;
            if (btnGuardarFirebase != null) btnGuardarFirebase.interactable = sesionIniciada;
            if (txtEstadoGuardado != null) txtEstadoGuardado.text = "";
        }

        private async void AlPulsarGuardarFirebase()
        {
            SintetizadorSFX.Instancia?.ReproducirClick();
            if (servicioFirebase == null || !servicioFirebase.SesionActiva) return;

            NaveJugador3D local = null;
            if (NetworkManager.Singleton?.LocalClient?.PlayerObject != null)
                local = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<NaveJugador3D>();

            if (local == null) return;

            if (btnGuardarFirebase != null) btnGuardarFirebase.interactable = false;
            if (txtEstadoGuardado != null) txtEstadoGuardado.text = "Guardando en Firestore...";

            try
            {
                string titulo = catalogoMusica != null && estadoPartida != null
                    ? catalogoMusica.ObtenerTitulo(estadoPartida.IndiceCancion.Value)
                    : "Iris";
                string dif = estadoPartida != null
                    ? NombresDificultad[Mathf.Clamp(estadoPartida.Dificultad.Value, 0, 3)]
                    : "NORMAL";

                long nuevoMejor = await ConTimeout(
                    servicioFirebase.GuardarResultadoAsync(local.Puntaje.Value, local.ComboMaximo.Value, dif, titulo),
                    TimeoutSegundos);

                if (txtEstadoGuardado != null)
                    txtEstadoGuardado.text = $"¡Guardado! Mejor récord Iris: {nuevoMejor:N0} pts";
            }
            catch (Exception ex)
            {
                if (txtEstadoGuardado != null) txtEstadoGuardado.text = $"Error al guardar: {ex.Message}";
                if (btnGuardarFirebase != null) btnGuardarFirebase.interactable = true;
            }
        }

        // ==================== CALLBACKS RED ====================

        private void RegistrarCallbacksRed()
        {
            if (callbacksRedRegistrados || NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientConnectedCallback += AlConectarRed;
            NetworkManager.Singleton.OnClientDisconnectCallback += AlDesconectarRed;
            callbacksRedRegistrados = true;
        }

        private void DesregistrarCallbacksRed()
        {
            if (!callbacksRedRegistrados || NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientConnectedCallback -= AlConectarRed;
            NetworkManager.Singleton.OnClientDisconnectCallback -= AlDesconectarRed;
            callbacksRedRegistrados = false;
        }

        private void AlConectarRed(ulong clientId)
        {
            ActualizarLobbyUI();
            if (NetworkManager.Singleton != null && clientId == NetworkManager.Singleton.LocalClientId && !NetworkManager.Singleton.IsServer)
            {
                if (txtEstadoLobby != null) txtEstadoLobby.text = "Conectado como Cliente. Esperando al Host...";
            }
        }

        private void AlDesconectarRed(ulong clientId)
        {
            if (NetworkManager.Singleton != null && clientId == NetworkManager.Singleton.LocalClientId)
            {
                MostrarSoloPanel(panelLobby);
                if (txtEstadoLobby != null) txtEstadoLobby.text = "Desconectado de la sala.";
            }
            ActualizarLobbyUI();
        }

        private static async Task ConTimeout(Task tarea, float seg)
        {
            Task done = await Task.WhenAny(tarea, Task.Delay(TimeSpan.FromSeconds(seg)));
            if (done != tarea) throw new TimeoutException("Tiempo de espera agotado.");
            await tarea;
        }

        private static async Task<T> ConTimeout<T>(Task<T> tarea, float seg)
        {
            Task done = await Task.WhenAny(tarea, Task.Delay(TimeSpan.FromSeconds(seg)));
            if (done != tarea) throw new TimeoutException("Tiempo de espera agotado.");
            return await tarea;
        }
    }
}
