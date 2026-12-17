using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Iris.Audio
{
    public enum BandaMusical : byte
    {
        GravesBoom = 0,   // 20 - 180 Hz -> Cubo 3D Neón
        MediosVoz = 1,    // 300 - 3000 Hz -> Pirámide 3D Neón (palabras/gritos)
        AgudosSynth = 2   // 3000 - 12000 Hz -> Octaedro 3D Neón
    }

    [Serializable]
    public struct EventoMusical
    {
        public float tiempo;
        public BandaMusical banda;
        public float intensidad;
    }

    public class MapaMusical
    {
        public List<EventoMusical> eventos = new List<EventoMusical>();
        public float duracionTotal;
        public int totalGraves;
        public int totalMediosVoz;
        public int totalAgudos;
    }

    /// <summary>
    /// Analizador musical multibanda con FFT Cooley-Tukey (1024 muestras) y Spectral Flux
    /// en hilo secundario, más reactividad espectral en tiempo real para shaders.
    /// </summary>
    public class AnalizadorMusicalAvanzado : MonoBehaviour
    {
        private static readonly int IdBassEnergy = Shader.PropertyToID("_IrisBassEnergy");
        private static readonly int IdVocalEnergy = Shader.PropertyToID("_IrisVocalEnergy");
        private static readonly int IdHighEnergy = Shader.PropertyToID("_IrisHighEnergy");

        private const int FFT_SIZE = 1024;
        private const int HOP_SIZE = 512;

        private readonly float[] espectroVivo = new float[512];
        private readonly Dictionary<string, MapaMusical> cacheMapas = new Dictionary<string, MapaMusical>();

        private float energiaGravesSuave;
        private float energiaVozSuave;
        private float energiaAgudosSuave;

        public float EnergiaGraves => energiaGravesSuave;
        public float EnergiaVoz => energiaVozSuave;
        public float EnergiaAgudos => energiaAgudosSuave;

        public void ActualizarReactividadEnVivo(AudioSource fuente)
        {
            if (fuente == null || !fuente.isPlaying)
            {
                energiaGravesSuave = Mathf.Lerp(energiaGravesSuave, 0f, Time.deltaTime * 6f);
                energiaVozSuave = Mathf.Lerp(energiaVozSuave, 0f, Time.deltaTime * 6f);
                energiaAgudosSuave = Mathf.Lerp(energiaAgudosSuave, 0f, Time.deltaTime * 6f);
            }
            else
            {
                fuente.GetSpectrumData(espectroVivo, 0, FFTWindow.BlackmanHarris);

                float graves = SumarRango(espectroVivo, 1, 6) * 4.5f;
                float voz = SumarRango(espectroVivo, 7, 55) * 3.5f;
                float agudos = SumarRango(espectroVivo, 56, 220) * 5.0f;

                energiaGravesSuave = Mathf.Lerp(energiaGravesSuave, Mathf.Clamp01(graves), Time.deltaTime * 18f);
                energiaVozSuave = Mathf.Lerp(energiaVozSuave, Mathf.Clamp01(voz), Time.deltaTime * 15f);
                energiaAgudosSuave = Mathf.Lerp(energiaAgudosSuave, Mathf.Clamp01(agudos), Time.deltaTime * 15f);
            }

            Shader.SetGlobalFloat(IdBassEnergy, energiaGravesSuave);
            Shader.SetGlobalFloat(IdVocalEnergy, energiaVozSuave);
            Shader.SetGlobalFloat(IdHighEnergy, energiaAgudosSuave);
        }

        private static float SumarRango(float[] spec, int inicio, int fin)
        {
            float suma = 0f;
            int max = Mathf.Min(fin, spec.Length - 1);
            for (int i = inicio; i <= max; i++) suma += spec[i];
            return suma;
        }

        public async Task<MapaMusical> AnalizarClipAsync(AudioClip clip, int dificultad)
        {
            if (clip == null)
                return GenerarMapaRespaldoBPM(120f, dificultad);

            string key = $"{clip.GetEntityId()}_{dificultad}";
            if (cacheMapas.TryGetValue(key, out MapaMusical cacheado))
                return cacheado;

            // Lectura PCM obligatoria en el hilo principal (requiere DecompressOnLoad)
            int totalMuestras = clip.samples;
            int canales = Mathf.Max(1, clip.channels);
            int sampleRate = Mathf.Max(22050, clip.frequency);
            float duracion = clip.length;

            float[] raw = new float[totalMuestras * canales];
            bool ok = clip.GetData(raw, 0);
            if (!ok || raw.Length == 0)
            {
                Debug.LogWarning($"[AnalizadorMusical] No se pudo leer PCM de '{clip.name}', usando respaldo BPM.");
                return GenerarMapaRespaldoBPM(duracion > 1f ? duracion : 120f, dificultad);
            }

            MapaMusical mapa = await Task.Run(() => AnalizarPCMOffline(raw, canales, sampleRate, duracion, dificultad));
            cacheMapas[key] = mapa;
            return mapa;
        }

        public MapaMusical AnalizarClipSincronoParaTest(AudioClip clip, int dificultad)
        {
            if (clip == null) return GenerarMapaRespaldoBPM(120f, dificultad);
            int totalMuestras = clip.samples;
            int canales = Mathf.Max(1, clip.channels);
            int sampleRate = Mathf.Max(22050, clip.frequency);
            float[] raw = new float[totalMuestras * canales];
            if (!clip.GetData(raw, 0)) return GenerarMapaRespaldoBPM(clip.length, dificultad);
            return AnalizarPCMOffline(raw, canales, sampleRate, clip.length, dificultad);
        }

        private static MapaMusical AnalizarPCMOffline(float[] raw, int canales, int sampleRate, float duracion, int dificultad)
        {
            int monoLen = raw.Length / canales;
            float[] mono = new float[monoLen];
            if (canales == 1)
            {
                Array.Copy(raw, mono, monoLen);
            }
            else
            {
                float invCanales = 1f / canales;
                for (int i = 0; i < monoLen; i++)
                {
                    float s = 0f;
                    int baseIdx = i * canales;
                    for (int c = 0; c < canales; c++) s += raw[baseIdx + c];
                    mono[i] = s * invCanales;
                }
            }

            int numFrames = Math.Max(0, (monoLen - FFT_SIZE) / HOP_SIZE);
            float[] fluxBass = new float[numFrames];
            float[] fluxVocal = new float[numFrames];
            float[] fluxHigh = new float[numFrames];

            float[] ventana = new float[FFT_SIZE];
            for (int i = 0; i < FFT_SIZE; i++)
                ventana[i] = 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * i / (FFT_SIZE - 1)));

            float hzPerBin = (float)sampleRate / FFT_SIZE;
            int bBassIni = Math.Max(1, (int)(20f / hzPerBin));
            int bBassFin = Math.Max(bBassIni + 1, (int)(180f / hzPerBin));
            int bVocIni = Math.Max(bBassFin + 1, (int)(300f / hzPerBin));
            int bVocFin = Math.Max(bVocIni + 1, (int)(3000f / hzPerBin));
            int bHighIni = Math.Max(bVocFin + 1, (int)(3000f / hzPerBin));
            int bHighFin = Math.Min(FFT_SIZE / 2 - 1, (int)(12000f / hzPerBin));

            double[] real = new double[FFT_SIZE];
            double[] imag = new double[FFT_SIZE];
            float[] prevMag = new float[FFT_SIZE / 2];

            for (int f = 0; f < numFrames; f++)
            {
                int offset = f * HOP_SIZE;
                for (int i = 0; i < FFT_SIZE; i++)
                {
                    real[i] = mono[offset + i] * ventana[i];
                    imag[i] = 0.0;
                }

                FFTIterativa(real, imag);

                float fb = 0f, fv = 0f, fh = 0f;
                for (int k = 1; k < FFT_SIZE / 2; k++)
                {
                    float mag = (float)Math.Sqrt(real[k] * real[k] + imag[k] * imag[k]);
                    float diff = mag - prevMag[k];
                    if (diff > 0f)
                    {
                        if (k >= bBassIni && k <= bBassFin) fb += diff;
                        else if (k >= bVocIni && k <= bVocFin) fv += diff;
                        else if (k >= bHighIni && k <= bHighFin) fh += diff;
                    }
                    prevMag[k] = mag;
                }

                fluxBass[f] = fb;
                fluxVocal[f] = fv;
                fluxHigh[f] = fh;
            }

            // Parámetros por dificultad (0 Fácil, 1 Normal, 2 Difícil, 3 Muy Difícil)
            float multUmbral = dificultad == 0 ? 1.85f : (dificultad == 1 ? 1.55f : (dificultad == 2 ? 1.32f : 1.15f));
            float cooldownBass = dificultad == 0 ? 0.55f : (dificultad == 1 ? 0.38f : (dificultad == 2 ? 0.28f : 0.20f));
            float cooldownVoz = dificultad == 0 ? 0.65f : (dificultad == 1 ? 0.45f : (dificultad == 2 ? 0.32f : 0.24f));
            float cooldownHigh = dificultad == 0 ? 0.90f : (dificultad == 1 ? 0.60f : (dificultad == 2 ? 0.40f : 0.28f));

            MapaMusical mapa = new MapaMusical { duracionTotal = duracion };
            float frameDt = (float)HOP_SIZE / sampleRate;

            ExtraerPicos(fluxBass, frameDt, BandaMusical.GravesBoom, multUmbral, cooldownBass, mapa.eventos);
            ExtraerPicos(fluxVocal, frameDt, BandaMusical.MediosVoz, multUmbral * 1.05f, cooldownVoz, mapa.eventos);
            ExtraerPicos(fluxHigh, frameDt, BandaMusical.AgudosSynth, multUmbral * 1.15f, cooldownHigh, mapa.eventos);

            mapa.eventos.Sort((a, b) => a.tiempo.CompareTo(b.tiempo));

            // Evitar congestión imposible manteniendo separación mínima global entre oleadas
            float sepMinGlobal = dificultad == 0 ? 0.38f : (dificultad == 1 ? 0.26f : (dificultad == 2 ? 0.19f : 0.14f));
            List<EventoMusical> filtrados = new List<EventoMusical>(mapa.eventos.Count);
            float ultimoT = -10f;
            for (int i = 0; i < mapa.eventos.Count; i++)
            {
                var ev = mapa.eventos[i];
                if (ev.tiempo < 0.8f) continue; // Margen inicial tras el ¡YA!
                if (ev.tiempo - ultimoT >= sepMinGlobal)
                {
                    filtrados.Add(ev);
                    ultimoT = ev.tiempo;
                    if (ev.banda == BandaMusical.GravesBoom) mapa.totalGraves++;
                    else if (ev.banda == BandaMusical.MediosVoz) mapa.totalMediosVoz++;
                    else mapa.totalAgudos++;
                }
            }

            mapa.eventos = filtrados;
            return mapa;
        }

        private static void ExtraerPicos(float[] flux, float frameDt, BandaMusical banda, float multUmbral, float cooldown, List<EventoMusical> salida)
        {
            const int radioVentana = 14;
            float ultimoPico = -10f;

            for (int i = 1; i < flux.Length - 1; i++)
            {
                float val = flux[i];
                if (val <= 0.05f) continue;
                if (val < flux[i - 1] || val < flux[i + 1]) continue;

                int ini = Math.Max(0, i - radioVentana);
                int fin = Math.Min(flux.Length - 1, i + radioVentana);
                float suma = 0f;
                for (int j = ini; j <= fin; j++) suma += flux[j];
                float media = suma / (fin - ini + 1);

                float umbral = Math.Max(0.25f, media * multUmbral);
                float t = i * frameDt;
                if (val > umbral && (t - ultimoPico) >= cooldown)
                {
                    ultimoPico = t;
                    salida.Add(new EventoMusical
                    {
                        tiempo = t,
                        banda = banda,
                        intensidad = Mathf.Clamp(val / Math.Max(0.01f, media), 1f, 3f)
                    });
                }
            }
        }

        private static void FFTIterativa(double[] real, double[] imag)
        {
            int n = real.Length;
            int bits = 0;
            while ((1 << bits) < n) bits++;

            for (int i = 0; i < n; i++)
            {
                int j = 0;
                for (int b = 0; b < bits; b++)
                    if ((i & (1 << b)) != 0) j |= 1 << (bits - 1 - b);
                if (j > i)
                {
                    (real[i], real[j]) = (real[j], real[i]);
                    (imag[i], imag[j]) = (imag[j], imag[i]);
                }
            }

            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = -2.0 * Math.PI / len;
                double wlenR = Math.Cos(ang);
                double wlenI = Math.Sin(ang);
                int half = len >> 1;

                for (int i = 0; i < n; i += len)
                {
                    double wR = 1.0, wI = 0.0;
                    for (int j = 0; j < half; j++)
                    {
                        int u = i + j;
                        int v = u + half;
                        double tR = real[v] * wR - imag[v] * wI;
                        double tI = real[v] * wI + imag[v] * wR;
                        real[v] = real[u] - tR;
                        imag[v] = imag[u] - tI;
                        real[u] += tR;
                        imag[u] += tI;

                        double nextR = wR * wlenR - wI * wlenI;
                        wI = wR * wlenI + wI * wlenR;
                        wR = nextR;
                    }
                }
            }
        }

        public static MapaMusical GenerarMapaRespaldoBPM(float duracion, int dificultad)
        {
            MapaMusical mapa = new MapaMusical { duracionTotal = duracion };
            float paso = dificultad == 0 ? 0.85f : (dificultad == 1 ? 0.58f : (dificultad == 2 ? 0.42f : 0.30f));
            int idx = 0;
            for (float t = 1.0f; t < duracion - 1.0f; t += paso)
            {
                BandaMusical banda = (BandaMusical)(idx % 3);
                mapa.eventos.Add(new EventoMusical { tiempo = t, banda = banda, intensidad = 1.5f });
                if (banda == BandaMusical.GravesBoom) mapa.totalGraves++;
                else if (banda == BandaMusical.MediosVoz) mapa.totalMediosVoz++;
                else mapa.totalAgudos++;
                idx++;
            }
            return mapa;
        }
    }
}
