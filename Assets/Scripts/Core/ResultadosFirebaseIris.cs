using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using UnityEngine;

namespace Iris.Core
{
    /// <summary>
    /// Servicio de autenticación y persistencia en Firestore para NeonVortex 3D (Iris).
    /// Reutiliza el proyecto Firebase de Lab3 sin sobrescribir el campo 'puntos' de Lab3.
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

        public async Task<long?> CargarMejorPuntajeAsync()
        {
            await AsegurarInicializadoAsync();
            var doc = await DocumentoPropio().GetSnapshotAsync(Source.Server);
            if (!doc.Exists) return null;

            if (doc.TryGetValue<long>("mejorPuntajeIris", out long mejor))
                return mejor;

            return null;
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

            long nuevoMejor = Math.Max(mejorPrevio, (long)puntos);

            var datos = new Dictionary<string, object>
            {
                ["puntosIris"] = puntos,
                ["mejorPuntajeIris"] = nuevoMejor,
                ["comboMaxIris"] = comboMax,
                ["dificultadIris"] = dificultad ?? "NORMAL",
                ["cancionIris"] = cancion ?? "Desconocida",
                ["actualizadoIrisEn"] = FieldValue.ServerTimestamp
            };

            // SetOptions.MergeAll preserva el campo 'puntos' de Lab3 intacto.
            await docRef.SetAsync(datos, SetOptions.MergeAll);
            return nuevoMejor;
        }

        private DocumentReference DocumentoPropio()
        {
            if (auth?.CurrentUser == null)
                throw new InvalidOperationException("Inicie sesión primero.");

            return baseDatos.Collection("resultados").Document(auth.CurrentUser.UserId);
        }
    }
}
