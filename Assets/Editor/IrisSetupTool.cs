#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Iris.Audio;
using Iris.Core;
using Iris.Gameplay;
using Iris.Network;
using Iris.UI;
using Iris.Visuals;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Iris.Editor
{
    public static class IrisSetupTool
    {
        private const string MeshesDir = "Assets/Prefabs/Meshes";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string ScenePath = "Assets/Scenes/IrisGame.unity";
        private const string VolumeProfilePath = "Assets/Settings/IrisNeonProfile.asset";
        private const string NetworkPrefabsPath = "Assets/DefaultNetworkPrefabs.asset";
        private const string WindowsBuildPath = "Builds/Windows/Iris.exe";

        [MenuItem("Tools/Iris/Construir Proyecto Completo")]
        public static void ConstruirProyectoCompleto()
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(MeshesDir);
            EnsureFolder(MaterialsDir);
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/UI/Sprites");

            ConfigurarAudioDecompressOnLoad();
            ConfigurarURPRenderAssets();
            ConfigurarCapasFisica();

            // 1. Mallas procedurales guardadas en disco
            Mesh meshTunel = GuardarMalla(GeneradorMallas3D.CrearSegmentoTunel(16, 6.2f, 8.0f, 4), "SegmentoTunel.asset");
            Mesh meshNave = GuardarMalla(GeneradorMallas3D.CrearMallaNave(), "NaveJugador3D.asset");
            Mesh meshCabina = GuardarMalla(GeneradorMallas3D.CrearMallaCabina(), "CabinaNave3D.asset");
            Mesh meshCono = GuardarMalla(GeneradorMallas3D.CrearConoPlasma(), "ConoPlasma.asset");
            Mesh meshEscudo = GuardarMalla(GeneradorMallas3D.CrearEsferaEscudo(), "EsferaEscudo.asset");
            Mesh meshCubo = GuardarMalla(GeneradorMallas3D.CrearCuboBiselado(), "CuboBiselado.asset");
            Mesh meshPiramide = GuardarMalla(GeneradorMallas3D.CrearPiramideFacetada(), "PiramideFacetada.asset");
            Mesh meshOctaedro = GuardarMalla(GeneradorMallas3D.CrearOctaedroCristalino(), "OctaedroCristalino.asset");

            // 2. Materiales URP con Shaders HLSL propios
            Material matTunel = CrearMaterial("Mat_TunelNeon.mat", "Iris/TunnelGrid");
            matTunel.SetFloat("_LineWidth", 0.014f);
            Material matNave = CrearMaterial("Mat_NaveJugador.mat", "Iris/ShipHull");
            Material matCabina = CrearMaterial("Mat_CabinaNave.mat", "Iris/HexShield");
            matCabina.SetColor("_ShieldColor", new Color(0.2f, 1.8f, 2.5f, 1f));
            matCabina.SetFloat("_Opacity", 0.55f);

            Material matEscudo = CrearMaterial("Mat_EscudoHex.mat", "Iris/HexShield");
            Material matPlasma = CrearMaterial("Mat_ConoPlasma.mat", "Iris/HexShield");
            matPlasma.SetColor("_ShieldColor", new Color(0.3f, 2.4f, 3.0f, 1f));
            matPlasma.SetFloat("_Opacity", 0.9f);

            Material matCubo = CrearMaterial("Mat_CuboNeon.mat", "Iris/NeonObstacle");
            matCubo.SetColor("_EdgeColor", new Color(2.8f, 0.35f, 2.4f, 1f));
            matCubo.SetColor("_InnerGlowColor", new Color(0.8f, 0.2f, 2.0f, 1f));

            Material matPiramide = CrearMaterial("Mat_PiramideNeon.mat", "Iris/NeonObstacle");
            matPiramide.SetColor("_EdgeColor", new Color(3.0f, 0.85f, 0.15f, 1f));
            matPiramide.SetColor("_InnerGlowColor", new Color(2.4f, 0.2f, 0.9f, 1f));

            Material matOctaedro = CrearMaterial("Mat_OctaedroNeon.mat", "Iris/NeonObstacle");
            matOctaedro.SetColor("_EdgeColor", new Color(0.15f, 2.6f, 3.0f, 1f));
            matOctaedro.SetColor("_InnerGlowColor", new Color(0.2f, 1.2f, 2.8f, 1f));

            Material matSkybox = CrearMaterial("Mat_SkyboxIris.mat", "Iris/SpaceSkybox");

            // 3. Volume Profile Bloom HDR + ACES
            VolumeProfile profile = CrearVolumeProfile();

            // 4. Prefabs
            GameObject prefabNave = CrearPrefabNave(meshNave, meshCabina, meshCono, meshEscudo, matNave, matCabina, matPlasma, matEscudo);
            Obstaculo3D prefabCubo = CrearPrefabObstaculo("CuboNeon3D", TipoObstaculo.Cubo, meshCubo, matCubo, 0.52f);
            Obstaculo3D prefabPiramide = CrearPrefabObstaculo("PiramideNeon3D", TipoObstaculo.Piramide, meshPiramide, matPiramide, 0.52f);
            Obstaculo3D prefabOctaedro = CrearPrefabObstaculo("OctaedroNeon3D", TipoObstaculo.Octaedro, meshOctaedro, matOctaedro, 0.50f);

            // 5. Escena IrisGame.unity
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = matSkybox;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(10f / 255f, 5f / 255f, 20f / 255f, 1f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 120f;

            // Cámara principal con Post-Processing
            GameObject camObj = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 62f;
            camObj.AddComponent<AudioListener>();
            var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camObj.AddComponent<CamaraSeguimiento3D>();

            // Luz direccional suave para realzar biseles
            GameObject dirLightObj = new GameObject("Directional Light");
            Light dirLight = dirLightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 0.65f;
            dirLight.color = new Color(0.55f, 0.75f, 1.0f);
            dirLightObj.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            // Volume global
            GameObject volObj = new GameObject("Global Volume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            // Túnel 3D
            GameObject tunelObj = new GameObject("TunelNeon3D");
            TunelNeon3D tunel = tunelObj.AddComponent<TunelNeon3D>();
            tunel.mallaSegmento = meshTunel;
            tunel.materialTunel = matTunel;

            // Sistemas Core / Audio / Input / Firebase
            GameObject coreObj = new GameObject("SistemasIris");
            var firebase = coreObj.AddComponent<ResultadosFirebaseIris>();
            var catalogo = coreObj.AddComponent<CatalogoMusica>();
            var analizador = coreObj.AddComponent<AnalizadorMusicalAvanzado>();
            coreObj.AddComponent<SintetizadorSFX>();
            coreObj.AddComponent<EntradaJugador>();
            AudioSource fuenteMusica = coreObj.AddComponent<AudioSource>();
            fuenteMusica.playOnAwake = false;
            fuenteMusica.spatialBlend = 0f;
            PoblarCatalogoDesdeAssets(catalogo);

            // NetworkManager
            GameObject netObj = new GameObject("NetworkManager");
            NetworkManager netMgr = netObj.AddComponent<NetworkManager>();
            UnityTransport transport = netObj.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", 7777);

            NetworkPrefabsList netPrefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsPath);
            if (netPrefabs == null)
            {
                netPrefabs = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(netPrefabs, NetworkPrefabsPath);
            }
            bool yaRegistrado = false;
            foreach (var item in netPrefabs.PrefabList)
            {
                if (item.Prefab == prefabNave) { yaRegistrado = true; break; }
            }
            if (!yaRegistrado) netPrefabs.Add(new NetworkPrefab { Prefab = prefabNave });
            EditorUtility.SetDirty(netPrefabs);

            netMgr.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = prefabNave,
                Prefabs = new NetworkPrefabs()
            };
            netMgr.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(netPrefabs);

            // GameNetwork (EstadoPartidaRed + GeneradorObstaculosRed3D)
            GameObject gameNetObj = new GameObject("GameNetworkController");
            gameNetObj.AddComponent<NetworkObject>();
            EstadoPartidaRed estado = gameNetObj.AddComponent<EstadoPartidaRed>();
            GeneradorObstaculosRed3D generador = gameNetObj.AddComponent<GeneradorObstaculosRed3D>();
            generador.prefabCubo = prefabCubo;
            generador.prefabPiramide = prefabPiramide;
            generador.prefabOctaedro = prefabOctaedro;

            estado.catalogoMusica = catalogo;
            estado.analizador = analizador;
            estado.generador = generador;
            estado.tunel = tunel;
            estado.fuenteMusica = fuenteMusica;

            // EventSystem con InputSystemUIInputModule
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // UI Canvas Neón
            ConstruirCanvasUI(firebase, estado, catalogo, fuenteMusica);

            EditorSceneManager.SaveScene(escena, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IrisSetupTool] Proyecto Iris construido y guardado correctamente en " + ScenePath);
        }

        [MenuItem("Tools/Iris/Compilar Windows (.exe)")]
        public static void BuildWindowsStandalone()
        {
            string buildDir = Path.GetDirectoryName(Path.GetFullPath(WindowsBuildPath));
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);

            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WindowsBuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception($"Build Windows falló: {report.summary.result}, errores: {report.summary.totalErrors}");

            string builtJson = Path.Combine(buildDir, "Iris_Data", "StreamingAssets", "google-services-desktop.json");
            if (!File.Exists(builtJson))
                throw new Exception($"Falta google-services-desktop.json en el build: {builtJson}");

            Debug.Log($"[IrisSetupTool] BUILD WINDOWS EXITOSO: {WindowsBuildPath} ({report.summary.totalSize} bytes).");
        }

        public static void VerificarProyectoCompleto()
        {
            if (!File.Exists(ScenePath))
                throw new Exception("No existe la escena " + ScenePath);

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var ui = UnityEngine.Object.FindAnyObjectByType<ControladorUIIris>(FindObjectsInactive.Include);
            var net = UnityEngine.Object.FindAnyObjectByType<NetworkManager>(FindObjectsInactive.Include);
            var cat = UnityEngine.Object.FindAnyObjectByType<CatalogoMusica>(FindObjectsInactive.Include);
            var gen = UnityEngine.Object.FindAnyObjectByType<GeneradorObstaculosRed3D>(FindObjectsInactive.Include);
            var est = UnityEngine.Object.FindAnyObjectByType<EstadoPartidaRed>(FindObjectsInactive.Include);
            var tun = UnityEngine.Object.FindAnyObjectByType<TunelNeon3D>(FindObjectsInactive.Include);
            var ana = UnityEngine.Object.FindAnyObjectByType<AnalizadorMusicalAvanzado>(FindObjectsInactive.Include);

            if (ui == null || net == null || cat == null || gen == null || est == null || tun == null || ana == null)
                throw new Exception("Faltan componentes críticos en IrisGame.unity.");

            if (ui.panelLogin == null || ui.panelLobby == null || ui.overlayConteo == null ||
                ui.hudPartida == null || ui.panelPausa == null || ui.panelResultados == null)
                throw new Exception("Faltan paneles en ControladorUIIris.");

            if (gen.prefabCubo == null || gen.prefabPiramide == null || gen.prefabOctaedro == null)
                throw new Exception("Faltan prefabs de obstáculos 3D en GeneradorObstaculosRed3D.");

            if (net.NetworkConfig.PlayerPrefab == null)
                throw new Exception("Falta PlayerPrefab en NetworkManager.");

            string[] shaders = { "Iris/TunnelGrid", "Iris/NeonObstacle", "Iris/ShipHull", "Iris/HexShield", "Iris/SpaceSkybox" };
            foreach (string sName in shaders)
            {
                Shader s = Shader.Find(sName);
                if (s == null || !s.isSupported)
                    throw new Exception($"Shader inválido o no soportado: {sName}");
            }

            if (!File.Exists("Assets/StreamingAssets/google-services-desktop.json"))
                throw new Exception("Falta Assets/StreamingAssets/google-services-desktop.json");

            if (cat.Cantidad < 1)
                throw new Exception("CatalogoMusica no tiene pistas cargadas desde Assets/Audio.");

            for (int i = 0; i < cat.Cantidad; i++)
            {
                var pista = cat.ObtenerPista(i);
                var mapa = ana.AnalizarClipSincronoParaTest(pista.clip, 1);
                Debug.Log($"[IrisVerify] Pista {i + 1}: '{pista.titulo}' -> Eventos={mapa.eventos.Count} (BOOM/Graves={mapa.totalGraves}, Voz/Medios={mapa.totalMediosVoz}, Agudos={mapa.totalAgudos})");
                if (mapa.eventos.Count < 10)
                    throw new Exception($"Muy pocos eventos detectados en '{pista.titulo}'");
            }

            Debug.Log("[IrisVerify] TODAS LAS VERIFICACIONES PASARON CORRECTAMENTE.");
        }

        private static void ConfigurarAudioDecompressOnLoad()
        {
            if (!Directory.Exists("Assets/Audio")) return;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                var settings = imp.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.DecompressOnLoad || !settings.preloadAudioData)
                {
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.preloadAudioData = true;
                    imp.defaultSampleSettings = settings;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void ConfigurarURPRenderAssets()
        {
            var pcAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pcAsset != null)
            {
                pcAsset.supportsHDR = true;
                pcAsset.msaaSampleCount = 4;
                pcAsset.colorGradingMode = ColorGradingMode.HighDynamicRange;
                EditorUtility.SetDirty(pcAsset);
            }
            var mobAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobAsset != null)
            {
                mobAsset.supportsHDR = true;
                EditorUtility.SetDirty(mobAsset);
            }
        }

        private static void ConfigurarCapasFisica()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            AsignarCapa(layers, 8, "Nave");
            AsignarCapa(layers, 9, "Obstaculo");
            AsignarCapa(layers, 10, "NearMiss");
            tagManager.ApplyModifiedProperties();

            int lNave = LayerMask.NameToLayer("Nave");
            int lObs = LayerMask.NameToLayer("Obstaculo");
            int lNear = LayerMask.NameToLayer("NearMiss");
            for (int a = 8; a <= 10; a++)
                for (int b = 8; b <= 10; b++)
                    Physics.IgnoreLayerCollision(a, b, true);

            Physics.IgnoreLayerCollision(lNave, lObs, false);
            Physics.IgnoreLayerCollision(lNave, lNear, false);
        }

        private static void AsignarCapa(SerializedProperty layers, int index, string nombre)
        {
            var sp = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(sp.stringValue)) sp.stringValue = nombre;
        }

        private static Mesh GuardarMalla(Mesh mesh, string fileName)
        {
            string path = $"{MeshesDir}/{fileName}";
            var existente = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existente != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        private static Material CrearMaterial(string fileName, string shaderName)
        {
            string path = $"{MaterialsDir}/{fileName}";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new Exception($"No se encontró shader {shaderName}");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static VolumeProfile CrearVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            profile.components.Clear();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.85f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.65f;
            bloom.highQualityFiltering.overrideState = true; bloom.highQualityFiltering.value = true;

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true; tone.mode.value = TonemappingMode.ACES;

            var vig = profile.Add<Vignette>(true);
            vig.color.overrideState = true; vig.color.value = new Color(0.02f, 0.01f, 0.04f);
            vig.intensity.overrideState = true; vig.intensity.value = 0.28f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.45f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static GameObject CrearPrefabNave(
            Mesh meshNave, Mesh meshCabina, Mesh meshCono, Mesh meshEscudo,
            Material matNave, Material matCabina, Material matPlasma, Material matEscudo)
        {
            GameObject root = new GameObject("NaveJugador3D");
            root.layer = LayerMask.NameToLayer("Nave");
            root.AddComponent<NetworkObject>();
            var nave = root.AddComponent<NaveJugador3D>();

            var mf = root.AddComponent<MeshFilter>(); mf.sharedMesh = meshNave;
            var mr = root.AddComponent<MeshRenderer>(); mr.sharedMaterial = matNave;
            nave.rendererCasco = mr;

            GameObject cabina = new GameObject("Cabina");
            cabina.transform.SetParent(root.transform, false);
            cabina.AddComponent<MeshFilter>().sharedMesh = meshCabina;
            var mrCab = cabina.AddComponent<MeshRenderer>(); mrCab.sharedMaterial = matCabina;
            nave.rendererCabina = mrCab;

            GameObject llamaIzq = new GameObject("LlamaIzq");
            llamaIzq.transform.SetParent(root.transform, false);
            llamaIzq.transform.localPosition = new Vector3(-0.46f, -0.04f, -0.95f);
            llamaIzq.AddComponent<MeshFilter>().sharedMesh = meshCono;
            llamaIzq.AddComponent<MeshRenderer>().sharedMaterial = matPlasma;
            nave.conoLlamaIzq = llamaIzq.transform;

            GameObject llamaDer = new GameObject("LlamaDer");
            llamaDer.transform.SetParent(root.transform, false);
            llamaDer.transform.localPosition = new Vector3(0.46f, -0.04f, -0.95f);
            llamaDer.AddComponent<MeshFilter>().sharedMesh = meshCono;
            llamaDer.AddComponent<MeshRenderer>().sharedMaterial = matPlasma;
            nave.conoLlamaDer = llamaDer.transform;

            GameObject escudo = new GameObject("EscudoHex");
            escudo.transform.SetParent(root.transform, false);
            escudo.AddComponent<MeshFilter>().sharedMesh = meshEscudo;
            escudo.AddComponent<MeshRenderer>().sharedMaterial = matEscudo;
            escudo.SetActive(false);
            nave.escudoHexagonal = escudo;

            GameObject luzObj = new GameObject("LuzNave");
            luzObj.transform.SetParent(root.transform, false);
            luzObj.transform.localPosition = new Vector3(0f, 0.35f, 0.2f);
            Light luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = 9f;
            luz.intensity = 3.5f;
            nave.luzNave = luz;

            Material matTrail = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(matTrail, $"{MaterialsDir}/Mat_TrailAla.mat");

            GameObject tIzq = new GameObject("TrailIzq");
            tIzq.transform.SetParent(root.transform, false);
            tIzq.transform.localPosition = new Vector3(-1.32f, 0.1f, -0.6f);
            TrailRenderer trIzq = tIzq.AddComponent<TrailRenderer>();
            trIzq.time = 0.25f; trIzq.startWidth = 0.08f; trIzq.endWidth = 0f; trIzq.sharedMaterial = matTrail;
            nave.estelaIzq = trIzq;

            GameObject tDer = new GameObject("TrailDer");
            tDer.transform.SetParent(root.transform, false);
            tDer.transform.localPosition = new Vector3(1.32f, 0.1f, -0.6f);
            TrailRenderer trDer = tDer.AddComponent<TrailRenderer>();
            trDer.time = 0.25f; trDer.startWidth = 0.08f; trDer.endWidth = 0f; trDer.sharedMaterial = matTrail;
            nave.estelaDer = trDer;

            root.transform.localScale = Vector3.one * 0.56f;
            string path = $"{PrefabsDir}/NaveJugador3D.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Obstaculo3D CrearPrefabObstaculo(string nombre, TipoObstaculo tipo, Mesh mesh, Material mat, float radioCol)
        {
            GameObject root = new GameObject(nombre);
            root.layer = LayerMask.NameToLayer("Obstaculo");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radioCol;

            var obs = root.AddComponent<Obstaculo3D>();
            obs.tipo = tipo;

            GameObject nearObj = new GameObject("ZonaNearMiss");
            nearObj.layer = LayerMask.NameToLayer("NearMiss");
            nearObj.transform.SetParent(root.transform, false);
            var nearCol = nearObj.AddComponent<SphereCollider>();
            nearCol.isTrigger = true;
            nearCol.radius = radioCol * 2.15f;
            var det = nearObj.AddComponent<DetectorNearMiss>();
            det.obstaculoPadre = obs;

            string path = $"{PrefabsDir}/{nombre}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<Obstaculo3D>();
        }

        private static void PoblarCatalogoDesdeAssets(CatalogoMusica catalogo)
        {
            catalogo.pistas.Clear();
            if (!Directory.Exists("Assets/Audio")) return;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                {
                    catalogo.pistas.Add(new PistaMusical
                    {
                        titulo = Path.GetFileNameWithoutExtension(path),
                        clip = clip
                    });
                }
            }
        }

        private static Sprite GuardarSpriteUI(Texture2D tex, string nombre, Vector4 border)
        {
            string path = $"Assets/UI/Sprites/{nombre}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = border;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void ConstruirCanvasUI(
            ResultadosFirebaseIris firebase,
            EstadoPartidaRed estado,
            CatalogoMusica catalogo,
            AudioSource fuenteMusica)
        {
            Sprite sprPanel = GuardarSpriteUI(GeneradorSpritesUI.CrearTexturaPanelNeon(), "PanelNeon", new Vector4(24, 24, 24, 24));
            Sprite sprBoton = GuardarSpriteUI(GeneradorSpritesUI.CrearTexturaBotonNeon(), "BotonNeon", new Vector4(20, 20, 20, 20));
            Sprite sprInput = GuardarSpriteUI(GeneradorSpritesUI.CrearTexturaInputNeon(), "InputNeon", new Vector4(12, 12, 12, 12));
            Sprite sprBarra = GuardarSpriteUI(GeneradorSpritesUI.CrearTexturaBarraNeon(), "BarraNeon", new Vector4(14, 4, 14, 4));
            Sprite sprLinea = GuardarSpriteUI(GeneradorSpritesUI.CrearTexturaLineaDivisora(), "LineaDivisora", Vector4.zero);

            GameObject canvasObj = new GameObject("CanvasIris");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            var ctrl = canvasObj.AddComponent<ControladorUIIris>();
            ctrl.servicioFirebase = firebase;
            ctrl.estadoPartida = estado;
            ctrl.catalogoMusica = catalogo;
            ctrl.fuenteMusica = fuenteMusica;

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            Color panelTint = new Color(0.06f, 0.14f, 0.28f, 0.96f);
            Color subCardTint = new Color(0.04f, 0.08f, 0.18f, 0.90f);
            Color cian = new Color(0f, 0.94f, 1f, 1f);
            Color magenta = new Color(1f, 0.22f, 0.72f, 1f);
            Color oro = new Color(1f, 0.85f, 0.2f, 1f);

            // 1. Panel Login (Limpio: solo autenticación)
            GameObject pLogin = CrearPanel(canvasObj.transform, "PanelLogin", Vector2.zero, new Vector2(640, 480), sprPanel, panelTint, true);
            ctrl.panelLogin = pLogin;
            var tTitLogin = CrearTexto(pLogin.transform, "NEON VORTEX", new Vector2(0, 178), new Vector2(560, 56), 44, cian, font, FontStyles.Bold);
            tTitLogin.characterSpacing = 10f;
            CrearTexto(pLogin.transform, "I R I S   •   3 D   R H Y T H M   M U L T I P L A Y E R", new Vector2(0, 134), new Vector2(560, 26), 14, new Color(0.75f, 0.88f, 1f, 0.85f), font);
            CrearLineaDivisora(pLogin.transform, new Vector2(0, 112), new Vector2(460, 4), sprLinea, cian);

            CrearTexto(pLogin.transform, "CORREO ELECTRÓNICO", new Vector2(-125, 76), new Vector2(260, 24), 13, new Color(0.65f, 0.85f, 1f), font, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            ctrl.inputCorreo = CrearInput(pLogin.transform, "jugador@iris.com", new Vector2(0, 40), new Vector2(500, 48), sprInput, font, false);
            CrearTexto(pLogin.transform, "CONTRASEÑA", new Vector2(-125, -8), new Vector2(260, 24), 13, new Color(0.65f, 0.85f, 1f), font, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            ctrl.inputClave = CrearInput(pLogin.transform, "••••••••", new Vector2(0, -44), new Vector2(500, 48), sprInput, font, true);

            ctrl.btnIniciarSesion = CrearBoton(pLogin.transform, "INICIAR SESIÓN", new Vector2(-130, -122), new Vector2(240, 52), sprBoton, cian, font);
            ctrl.btnRegistrarCuenta = CrearBoton(pLogin.transform, "CREAR CUENTA", new Vector2(130, -122), new Vector2(240, 52), sprBoton, magenta, font);
            ctrl.txtEstadoLogin = CrearTexto(pLogin.transform, "", new Vector2(0, -190), new Vector2(520, 48), 16, new Color(0.85f, 0.92f, 1f), font);

            // 2. Panel Lobby (Barra de perfil + récord + 2 columnas)
            GameObject pLobby = CrearPanel(canvasObj.transform, "PanelLobby", Vector2.zero, new Vector2(1080, 740), sprPanel, panelTint, true);
            ctrl.panelLobby = pLobby;
            var tTitLobby = CrearTexto(pLobby.transform, "SALA MULTIJUGADOR", new Vector2(0, 322), new Vector2(800, 50), 35, cian, font, FontStyles.Bold);
            tTitLobby.characterSpacing = 8f;
            CrearLineaDivisora(pLobby.transform, new Vector2(0, 288), new Vector2(920, 4), sprLinea, magenta);

            // Barra de Perfil, Récord y Cerrar Sesión
            GameObject cardPerfil = CrearPanel(pLobby.transform, "CardPerfil", new Vector2(0, 242), new Vector2(960, 58), sprPanel, subCardTint, false);
            ctrl.txtPerfilLobby = CrearTexto(cardPerfil.transform, "Perfil: —", new Vector2(-180, 0), new Vector2(570, 42), 16, oro, font, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            ctrl.btnConsultarRecord = CrearBoton(cardPerfil.transform, "CONSULTAR RÉCORD", new Vector2(205, 0), new Vector2(185, 40), sprBoton, cian, font);
            ctrl.btnCerrarSesion = CrearBoton(cardPerfil.transform, "CERRAR SESIÓN", new Vector2(390, 0), new Vector2(155, 40), sprBoton, magenta, font);

            // Columna Izquierda: Conexión y Jugadores
            GameObject colIzq = CrearPanel(pLobby.transform, "CardConexion", new Vector2(-245, -14), new Vector2(470, 415), sprPanel, subCardTint, false);
            CrearTexto(colIzq.transform, "CONEXIÓN DE RED", new Vector2(0, 174), new Vector2(420, 30), 18, cian, font, FontStyles.Bold);
            CrearLineaDivisora(colIzq.transform, new Vector2(0, 152), new Vector2(360, 3), sprLinea, cian);
            ctrl.inputIP = CrearInput(colIzq.transform, "IP Host (127.0.0.1)", new Vector2(0, 110), new Vector2(410, 46), sprInput, font, false);
            ctrl.btnHost = CrearBoton(colIzq.transform, "CREAR SALA (HOST)", new Vector2(-104, 46), new Vector2(198, 50), sprBoton, cian, font);
            ctrl.btnCliente = CrearBoton(colIzq.transform, "UNIRSE (CLIENTE)", new Vector2(104, 46), new Vector2(198, 50), sprBoton, magenta, font);
            ctrl.txtJugadoresLobby = CrearTexto(colIzq.transform, "Esperando conexión...", new Vector2(0, -68), new Vector2(410, 130), 19, Color.white, font);
            ctrl.txtEstadoLobby = CrearTexto(colIzq.transform, "", new Vector2(0, -166), new Vector2(410, 44), 16, oro, font);

            // Columna Derecha: Configuración de Partida
            GameObject colDer = CrearPanel(pLobby.transform, "CardConfig", new Vector2(245, -14), new Vector2(470, 415), sprPanel, subCardTint, false);
            CrearTexto(colDer.transform, "CONFIGURACIÓN (HOST)", new Vector2(0, 174), new Vector2(420, 30), 18, magenta, font, FontStyles.Bold);
            CrearLineaDivisora(colDer.transform, new Vector2(0, 152), new Vector2(360, 3), sprLinea, magenta);
            CrearTexto(colDer.transform, "PISTA MUSICAL", new Vector2(-105, 110), new Vector2(200, 26), 14, new Color(0.75f, 0.9f, 1f), font, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            ctrl.dropdownCancion = CrearDropdown(colDer.transform, new Vector2(0, 74), new Vector2(410, 46), sprInput, font);
            CrearTexto(colDer.transform, "DIFICULTAD", new Vector2(-105, 18), new Vector2(200, 26), 14, new Color(0.75f, 0.9f, 1f), font, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            ctrl.dropdownDificultad = CrearDropdown(colDer.transform, new Vector2(0, -18), new Vector2(410, 46), sprInput, font);
            ctrl.txtSeleccionHostMirror = CrearTexto(colDer.transform, "Selección del Host: —", new Vector2(0, -125), new Vector2(410, 105), 18, new Color(0.75f, 1f, 1f), font);

            ctrl.btnIniciarPartida = CrearBoton(pLobby.transform, "INICIAR PARTIDA", new Vector2(0, -295), new Vector2(420, 60), sprBoton, cian, font);

            // 3. Overlay Conteo 3-2-1
            GameObject pConteo = new GameObject("OverlayConteo");
            pConteo.transform.SetParent(canvasObj.transform, false);
            var rtConteo = pConteo.AddComponent<RectTransform>();
            rtConteo.sizeDelta = new Vector2(820, 360);
            pConteo.AddComponent<CanvasGroup>();
            ctrl.overlayConteo = pConteo;
            ctrl.txtConteoNumero = CrearTexto(pConteo.transform, "3", new Vector2(0, 45), new Vector2(500, 180), 155, cian, font, FontStyles.Bold);
            GameObject pillConteo = CrearPanel(pConteo.transform, "PillSubtitulo", new Vector2(0, -105), new Vector2(680, 52), sprPanel, subCardTint, false);
            ctrl.txtConteoSubtitulo = CrearTexto(pillConteo.transform, "", Vector2.zero, new Vector2(640, 40), 20, Color.white, font, FontStyles.Bold);

            // 4. HUD en Partida (Pods de esquina limpios)
            GameObject pHud = new GameObject("HUDPartida");
            pHud.transform.SetParent(canvasObj.transform, false);
            var rtHud = pHud.AddComponent<RectTransform>();
            rtHud.anchorMin = Vector2.zero; rtHud.anchorMax = Vector2.one; rtHud.sizeDelta = Vector2.zero;
            pHud.AddComponent<CanvasGroup>();
            ctrl.hudPartida = pHud;

            // Pod Izquierdo (Vidas + Mega Turbo)
            GameObject podIzq = CrearPanel(pHud.transform, "PodIzq", new Vector2(-735, 435), new Vector2(360, 128), sprPanel, subCardTint, false);
            ctrl.txtVidas = CrearTexto(podIzq.transform, "VIDAS: 20 / 20", new Vector2(0, 34), new Vector2(320, 32), 21, Color.white, font, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            ctrl.barraVidas = CrearBarra(podIzq.transform, new Vector2(0, -2), new Vector2(320, 18), sprBarra, cian);
            ctrl.barraMegaTurbo = CrearBarra(podIzq.transform, new Vector2(0, -32), new Vector2(320, 10), sprBarra, oro);

            // Centro Superior (Progreso de canción)
            ctrl.barraProgresoCancion = CrearBarra(pHud.transform, new Vector2(0, 496), new Vector2(720, 10), sprBarra, magenta);

            // Pod Derecho (Puntaje, Combo, Rival)
            GameObject podDer = CrearPanel(pHud.transform, "PodDer", new Vector2(735, 415), new Vector2(360, 168), sprPanel, subCardTint, false);
            ctrl.txtPuntaje = CrearTexto(podDer.transform, "0", new Vector2(0, 46), new Vector2(320, 48), 36, cian, font, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            ctrl.txtCombo = CrearTexto(podDer.transform, "COMBO  x1", new Vector2(0, 4), new Vector2(320, 32), 22, oro, font, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            ctrl.txtRivalInfo = CrearTexto(podDer.transform, "", new Vector2(0, -44), new Vector2(320, 52), 16, new Color(0.85f, 0.9f, 1f), font, FontStyles.Normal, TextAlignmentOptions.MidlineRight);

            ctrl.txtNearMissPopup = CrearTexto(pHud.transform, "¡ESQUIVE +150!", new Vector2(0, 185), new Vector2(480, 60), 34, oro, font, FontStyles.Bold);
            GameObject pillEspec = CrearPanel(pHud.transform, "BannerEspectador", new Vector2(0, -435), new Vector2(680, 52), sprPanel, subCardTint, false);
            CrearTexto(pillEspec.transform, "MODO ESPECTADOR — OBSERVANDO AL RIVAL", Vector2.zero, new Vector2(650, 40), 21, magenta, font, FontStyles.Bold);
            ctrl.bannerEspectador = pillEspec;
            ctrl.bannerEspectador.SetActive(false);

            // 5. Panel Pausa Local
            GameObject pPausa = CrearPanel(canvasObj.transform, "PanelPausa", Vector2.zero, new Vector2(560, 460), sprPanel, panelTint, true);
            ctrl.panelPausa = pPausa;
            CrearTexto(pPausa.transform, "PAUSA", new Vector2(0, 175), new Vector2(420, 50), 36, cian, font, FontStyles.Bold).characterSpacing = 8f;
            CrearLineaDivisora(pPausa.transform, new Vector2(0, 142), new Vector2(380, 4), sprLinea, cian);
            CrearTexto(pPausa.transform, "VOLUMEN MÚSICA", new Vector2(0, 100), new Vector2(400, 28), 16, new Color(0.75f, 0.9f, 1f), font, FontStyles.Bold);
            ctrl.sliderVolumenMusica = CrearSlider(pPausa.transform, new Vector2(0, 62), new Vector2(400, 28), sprBarra, cian);
            CrearTexto(pPausa.transform, "VOLUMEN SFX", new Vector2(0, 10), new Vector2(400, 28), 16, new Color(0.75f, 0.9f, 1f), font, FontStyles.Bold);
            ctrl.sliderVolumenSFX = CrearSlider(pPausa.transform, new Vector2(0, -28), new Vector2(400, 28), sprBarra, magenta);
            ctrl.btnContinuarPausa = CrearBoton(pPausa.transform, "CONTINUAR", new Vector2(0, -104), new Vector2(300, 50), sprBoton, cian, font);
            ctrl.btnSalirLobbyPausa = CrearBoton(pPausa.transform, "SALIR AL LOBBY", new Vector2(0, -168), new Vector2(300, 50), sprBoton, magenta, font);

            // 6. Panel Resultados
            GameObject pRes = CrearPanel(canvasObj.transform, "PanelResultados", Vector2.zero, new Vector2(840, 580), sprPanel, panelTint, true);
            ctrl.panelResultados = pRes;
            ctrl.txtGanador = CrearTexto(pRes.transform, "PARTIDA FINALIZADA", new Vector2(0, 222), new Vector2(760, 56), 32, cian, font, FontStyles.Bold);
            CrearLineaDivisora(pRes.transform, new Vector2(0, 184), new Vector2(680, 4), sprLinea, oro);
            GameObject cardResumen = CrearPanel(pRes.transform, "CardResumen", new Vector2(0, 75), new Vector2(740, 175), sprPanel, subCardTint, false);
            ctrl.txtResumenJugadores = CrearTexto(cardResumen.transform, "", Vector2.zero, new Vector2(700, 150), 21, Color.white, font);
            ctrl.btnGuardarFirebase = CrearBoton(pRes.transform, "GUARDAR RESULTADO EN FIREBASE", new Vector2(0, -68), new Vector2(480, 54), sprBoton, cian, font);
            ctrl.txtEstadoGuardado = CrearTexto(pRes.transform, "", new Vector2(0, -128), new Vector2(720, 40), 18, new Color(0.7f, 1f, 0.8f), font);
            ctrl.btnJugarDeNuevo = CrearBoton(pRes.transform, "JUGAR DE NUEVO", new Vector2(-165, -200), new Vector2(280, 54), sprBoton, cian, font);
            ctrl.btnVolverLobbyResultados = CrearBoton(pRes.transform, "VOLVER AL LOBBY", new Vector2(165, -200), new Vector2(280, 54), sprBoton, magenta, font);
        }

        private static GameObject CrearPanel(Transform padre, string nombre, Vector2 pos, Vector2 size, Sprite sprite, Color color, bool conCanvasGroup)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            if (conCanvasGroup) go.AddComponent<CanvasGroup>();
            return go;
        }

        private static void CrearLineaDivisora(Transform padre, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            GameObject go = new GameObject("LineaDivisora");
            go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static TMP_Text CrearTexto(
            Transform padre, string texto, Vector2 pos, Vector2 size, float fontSize, Color color,
            TMP_FontAsset font, FontStyles estilo = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            GameObject go = new GameObject("Txt");
            go.transform.SetParent(padre, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = texto;
            tmp.fontSize = fontSize;
            tmp.fontStyle = estilo;
            tmp.color = color;
            tmp.alignment = align;
            if (font != null) tmp.font = font;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return tmp;
        }

        private static Button CrearBoton(Transform padre, string texto, Vector2 pos, Vector2 size, Sprite sprite, Color color, TMP_FontAsset font)
        {
            GameObject go = new GameObject("Btn_" + texto);
            go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 0.96f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            go.AddComponent<BotonNeonAnimado>();
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = CrearTexto(go.transform, texto, Vector2.zero, size, 18, Color.white, font, FontStyles.Bold);
            txt.characterSpacing = 3f;
            return btn;
        }

        private static TMP_InputField CrearInput(Transform padre, string placeholder, Vector2 pos, Vector2 size, Sprite sprite, TMP_FontAsset font, bool password)
        {
            GameObject go = new GameObject("Input");
            go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.22f, 0.35f, 0.55f, 0.95f);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var input = go.AddComponent<TMP_InputField>();
            var textArea = new GameObject("TextArea");
            textArea.transform.SetParent(go.transform, false);
            var rtArea = textArea.AddComponent<RectTransform>();
            rtArea.anchorMin = Vector2.zero; rtArea.anchorMax = Vector2.one;
            rtArea.offsetMin = new Vector2(14, 4); rtArea.offsetMax = new Vector2(-14, -4);
            textArea.AddComponent<RectMask2D>();

            var ph = CrearTexto(textArea.transform, placeholder, Vector2.zero, size, 18, new Color(0.6f, 0.72f, 0.85f, 0.65f), font, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            ph.rectTransform.anchorMin = Vector2.zero; ph.rectTransform.anchorMax = Vector2.one; ph.rectTransform.sizeDelta = Vector2.zero;

            var txt = CrearTexto(textArea.transform, "", Vector2.zero, size, 18, Color.white, font, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one; txt.rectTransform.sizeDelta = Vector2.zero;

            input.textViewport = rtArea;
            input.textComponent = txt;
            input.placeholder = ph;
            if (password) input.contentType = TMP_InputField.ContentType.Password;
            return input;
        }

        private static TMP_Dropdown CrearDropdown(Transform padre, Vector2 pos, Vector2 size, Sprite sprite, TMP_FontAsset font)
        {
            var res = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            res.transform.SetParent(padre, false);
            var rt = res.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bgImg = res.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = sprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = new Color(0.22f, 0.35f, 0.55f, 0.96f);
            }

            var dd = res.GetComponent<TMP_Dropdown>();
            if (dd.captionText != null)
            {
                if (font != null) dd.captionText.font = font;
                dd.captionText.color = Color.white;
                dd.captionText.fontSize = 17;
            }
            if (dd.itemText != null)
            {
                if (font != null) dd.itemText.font = font;
                dd.itemText.color = Color.white;
                dd.itemText.fontSize = 16;
            }
            if (dd.template != null)
            {
                var tmplImg = dd.template.GetComponent<Image>();
                if (tmplImg != null) tmplImg.color = new Color(0.05f, 0.08f, 0.16f, 0.98f);
                var itemBg = dd.template.GetComponentInChildren<Toggle>()?.GetComponentInChildren<Image>();
                if (itemBg != null) itemBg.color = new Color(0.09f, 0.14f, 0.28f, 0.95f);
            }
            return dd;
        }

        private static Image CrearBarra(Transform padre, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            GameObject bg = new GameObject("BarraBG");
            bg.transform.SetParent(padre, false);
            var imgBg = bg.AddComponent<Image>();
            imgBg.sprite = sprite;
            imgBg.type = Image.Type.Sliced;
            imgBg.color = new Color(0.08f, 0.1f, 0.18f, 0.88f);
            var rtBg = bg.GetComponent<RectTransform>();
            rtBg.anchoredPosition = pos;
            rtBg.sizeDelta = size;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(bg.transform, false);
            var imgFill = fill.AddComponent<Image>();
            imgFill.sprite = sprite;
            imgFill.color = color;
            imgFill.type = Image.Type.Filled;
            imgFill.fillMethod = Image.FillMethod.Horizontal;
            var rtFill = fill.GetComponent<RectTransform>();
            rtFill.anchorMin = Vector2.zero; rtFill.anchorMax = Vector2.one; rtFill.sizeDelta = Vector2.zero;
            return imgFill;
        }

        private static Slider CrearSlider(Transform padre, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.transform.SetParent(padre, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var slider = go.GetComponent<Slider>();
            var bg = go.transform.Find("Background")?.GetComponent<Image>();
            if (bg != null) { bg.sprite = sprite; bg.type = Image.Type.Sliced; bg.color = new Color(0.1f, 0.14f, 0.25f, 0.95f); }
            var fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
            if (fill != null) { fill.sprite = sprite; fill.type = Image.Type.Sliced; fill.color = color; }
            var handle = slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null;
            if (handle != null) { handle.color = Color.white; }
            return slider;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
