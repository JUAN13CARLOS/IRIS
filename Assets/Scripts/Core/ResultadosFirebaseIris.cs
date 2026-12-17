using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using UnityEngine;

namespace Iris.Core
{
    public struct ResumenFirebaseIris
    {
        public bool tieneDatos;
        public long ultimoPuntaje;
        public long mejorPuntaje;
        public long comboMax;
    }

    /// <summary>
    /// Servicio de autenticación y persistencia en Firestore para NeonVortex 3D (Iris).
    /// </summary>
    public class ResultadosFirebaseIris : MonoBehaviour
    {
        private FirebaseAuth auth;
        private FirebaseFirestore baseDatos;
        private bool inicializado;

        public string CorreoActual => auth?.CurrentUser != null ? auth.CurrentUser.Email : string.Empty;
        public string UidActual => auth?.CurrentUser != null ? auth.CurrentUser.UserId : string.Empty;
        public bool SesionActiva => auth?.CurrentUser != null;

        private async Task AsegurarInicializadoAsync()
        {
            if (inicializado && auth != null && baseDatos != null) return;

            var estado = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (estado != DependencyStatus.Available)
                throw new InvalidOperationException($"Dependencias de Firebase no disponibles: {estado}");

            auth = FirebaseAuth.DefaultInstance;
            baseDatos = FirebaseFirestore.DefaultInstance;

            try
            {
                baseDatos.Settings.PersistenceEnabled = false;
            }
            catch
            {
                // Firestore ya inicializado en esta sesión; ignoramos ajuste de persistencia.
            }

            inicializado = true;
        }

        public async Task IniciarSesionAsync(string correo, string clave)
        {
            await AsegurarInicializadoAsync();
            await auth.SignInWithEmailAndPasswordAsync(correo.Trim(), clave);
        }

        public async Task RegistrarCuentaAsync(string correo, string clave)
        {
            await AsegurarInicializadoAsync();
            await auth.CreateUserWithEmailAndPasswordAsync(correo.Trim(), clave);
        }

        public void CerrarSesion()
        {
            auth?.SignOut();
        }

        public async Task<ResumenFirebaseIris> CargarResumenAsync()
        {
            await AsegurarInicializadoAsync();
            var doc = await DocumentoPropio().GetSnapshotAsync(Source.Server);
            if (!doc.Exists) return new ResumenFirebaseIris { tieneDatos = false };

            var res = new ResumenFirebaseIris { tieneDatos = true };
            if (doc.TryGetValue<long>("puntosIris", out long ult)) res.ultimoPuntaje = ult;
            if (doc.TryGetValue<long>("mejorPuntajeIris", out long mejor)) res.mejorPuntaje = mejor;
            if (doc.TryGetValue<long>("comboMaxIris", out long combo)) res.comboMax = combo;
            return res;
        }

        public async Task<long?> CargarMejorPuntajeAsync()
        {
            var res = await CargarResumenAsync();
            return res.tieneDatos ? res.mejorPuntaje : (long?)null;
        }

        public async Task<long> GuardarResultadoAsync(int puntos, int comboMax, string dificultad, string cancion)
        {
            await AsegurarInicializadoAsync();
            DocumentReference docRef = DocumentoPropio();

            long mejorPrevio = 0;
            try
            {
                var snap = await docRef.GetSnapshotAsync(Source.Server);
                if (snap.Exists && snap.TryGetValue<long>("mejorPuntajeIris", out long previo))
                    mejorPrevio = previo;
            }
            catch
            {
                // Si falla la lectura previa, continuamos con el guardado no destructivo.
            }

            int puntosSeguros = Mathf.Max(0, puntos);
            int comboSeguro = Mathf.Clamp(comboMax, 1, 5);
            long nuevoMejor = Math.Max(mejorPrevio, (long)puntosSeguros);

            var datos = new Dictionary<string, object>
            {
                ["puntosIris"] = puntosSeguros,
                ["mejorPuntajeIris"] = nuevoMejor,
                ["comboMaxIris"] = comboSeguro,
                ["dificultadIris"] = string.IsNullOrWhiteSpace(dificultad) ? "NORMAL" : dificultad,
                ["cancionIris"] = string.IsNullOrWhiteSpace(cancion) ? "Desconocida" : cancion,
                ["actualizadoIrisEn"] = FieldValue.ServerTimestamp
            };

            // Colección dedicada resultados_iris para respetar las reglas de Firestore sin tocar Lab3.
            await docRef.SetAsync(datos, SetOptions.MergeAll);
            return nuevoMejor;
        }

        private DocumentReference DocumentoPropio()
        {
            if (auth?.CurrentUser == null)
                throw new InvalidOperationException("Inicie sesión primero.");

            return baseDatos.Collection("resultados_iris").Document(auth.CurrentUser.UserId);
        }
    }
}
