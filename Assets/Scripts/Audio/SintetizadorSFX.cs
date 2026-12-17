using UnityEngine;

namespace Iris.Audio
{
    /// <summary>
    /// Sintetizador procedural de efectos de sonido arcade/synthwave.
    /// </summary>
    public class SintetizadorSFX : MonoBehaviour
    {
        public static SintetizadorSFX Instancia { get; private set; }

        private AudioSource fuenteSFX;
        private AudioClip clipConteo;
        private AudioClip clipYa;
        private AudioClip clipNearMiss;
        private AudioClip clipCombo;
        private AudioClip clipImpacto;
        private AudioClip clipTurbo;
        private AudioClip clipClick;

        public float Volumen { get; set; } = 0.8f;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;

            fuenteSFX = gameObject.AddComponent<AudioSource>();
            fuenteSFX.playOnAwake = false;
            fuenteSFX.spatialBlend = 0f;

            clipConteo = CrearTono("SFX_Conteo", 523.25f, 523.25f, 0.14f, 0.45f, false);
            clipYa = CrearTono("SFX_Ya", 659.25f, 987.77f, 0.28f, 0.55f, false);
            clipNearMiss = CrearWhoosh("SFX_NearMiss", 0.22f);
            clipCombo = CrearTono("SFX_Combo", 784f, 1174f, 0.18f, 0.42f, false);
            clipImpacto = CrearExplosion("SFX_Impacto", 0.34f);
            clipTurbo = CrearTono("SFX_Turbo", 140f, 420f, 0.22f, 0.35f, true);
            clipClick = CrearTono("SFX_Click", 920f, 680f, 0.05f, 0.28f, false);
        }

        public void ReproducirConteo(bool esYa) => Tocar(esYa ? clipYa : clipConteo, esYa ? 0.75f : 0.6f);
        public void ReproducirNearMiss() => Tocar(clipNearMiss, 0.65f);
        public void ReproducirComboUp() => Tocar(clipCombo, 0.55f);
        public void ReproducirImpacto() => Tocar(clipImpacto, 0.85f);
        public void ReproducirTurbo() => Tocar(clipTurbo, 0.5f);
        public void ReproducirClick() => Tocar(clipClick, 0.45f);

        private void Tocar(AudioClip clip, float escala)
        {
            if (fuenteSFX != null && clip != null)
                fuenteSFX.PlayOneShot(clip, Mathf.Clamp01(Volumen * escala));
        }

        private static AudioClip CrearTono(string nombre, float fIni, float fFin, float dur, float amp, bool dienteSierra)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(fIni, fFin, t);
                fase += freq / sr;
                float onda = dienteSierra ? (2f * (fase - Mathf.Floor(fase + 0.5f))) : Mathf.Sin(fase * Mathf.PI * 2f);
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 8f)) * Mathf.Pow(1f - t, 1.5f);
                data[i] = Mathf.Clamp(onda * env * amp, -1f, 1f);
            }
            AudioClip c = AudioClip.Create(nombre, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip CrearWhoosh(string nombre, float dur)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float filtro = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float ruido = Random.Range(-1f, 1f);
                float alpha = Mathf.Lerp(0.12f, 0.65f, Mathf.Sin(t * Mathf.PI));
                filtro = Mathf.Lerp(filtro, ruido, alpha);
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Clamp(filtro * env * 0.6f, -1f, 1f);
            }
            AudioClip c = AudioClip.Create(nombre, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip CrearExplosion(string nombre, float dur)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                fase += Mathf.Lerp(150f, 34f, t) / sr;
                float tono = Mathf.Sin(fase * Mathf.PI * 2f) * 0.55f;
                float ruido = Random.Range(-1f, 1f) * 0.65f;
                float env = Mathf.Pow(1f - t, 2.2f);
                data[i] = Mathf.Clamp((tono + ruido) * env, -1f, 1f);
            }
            AudioClip c = AudioClip.Create(nombre, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
