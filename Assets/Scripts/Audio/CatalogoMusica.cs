using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iris.Audio
{
    [Serializable]
    public class PistaMusical
    {
        public string titulo;
        public AudioClip clip;
    }

    /// <summary>
    /// Catálogo de canciones integradas en Assets/Audio/.
    /// </summary>
    public class CatalogoMusica : MonoBehaviour
    {
        public List<PistaMusical> pistas = new List<PistaMusical>();

        public int Cantidad => pistas != null ? pistas.Count : 0;

        public PistaMusical ObtenerPista(int indice)
        {
            if (pistas == null || pistas.Count == 0) return null;
            int idx = Mathf.Clamp(indice, 0, pistas.Count - 1);
            return pistas[idx];
        }

        public string ObtenerTitulo(int indice)
        {
            var p = ObtenerPista(indice);
            return p != null && !string.IsNullOrEmpty(p.titulo) ? p.titulo : $"Pista {indice + 1}";
        }
    }
}
