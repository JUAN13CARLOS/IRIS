using System.Collections.Generic;
using UnityEngine;

namespace Iris.Visuals
{
    /// <summary>
    /// Generador procedural de mallas 3D biseladas y con coordenadas baricéntricas
    /// para renderizado neón HDR de alta precisión sin sprites PNG ni primitivas básicas.
    /// </summary>
    public static class GeneradorMallas3D
    {
        public static Mesh CrearSegmentoTunel(int lados = 16, float radio = 6.2f, float largo = 8.0f, int subAnillos = 4)
        {
            Mesh mesh = new Mesh { name = "Malla_SegmentoTunel" };
            int filas = subAnillos + 1;
            int vertsPorAnillo = lados + 1;

            Vector3[] vertices = new Vector3[filas * vertsPorAnillo];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] tris = new int[subAnillos * lados * 6];

            for (int r = 0; r < filas; r++)
            {
                float tz = (float)r / subAnillos;
                float z = tz * largo;
                for (int s = 0; s <= lados; s++)
                {
                    float ts = (float)s / lados;
                    float ang = ts * Mathf.PI * 2f;
                    int idx = r * vertsPorAnillo + s;

                    // Ligero relieve en las costillas de los anillos extremos
                    float rib = (r == 0 || r == subAnillos) ? 0.985f : 1.0f;
                    vertices[idx] = new Vector3(Mathf.Cos(ang) * radio * rib, Mathf.Sin(ang) * radio * rib, z);
                    uvs[idx] = new Vector2(ts, tz);
                }
            }

            int t = 0;
            for (int r = 0; r < subAnillos; r++)
            {
                for (int s = 0; s < lados; s++)
                {
                    int a = r * vertsPorAnillo + s;
                    int b = a + 1;
                    int c = (r + 1) * vertsPorAnillo + s;
                    int d = c + 1;

                    // Caras orientadas hacia el interior del túnel
                    tris[t++] = a; tris[t++] = b; tris[t++] = d;
                    tris[t++] = a; tris[t++] = d; tris[t++] = c;
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            // Bounds amplios para evitar frustum culling por la curvatura en Vertex Shader
            mesh.bounds = new Bounds(new Vector3(0f, 0f, largo * 0.5f), new Vector3(50f, 50f, largo + 30f));
            return mesh;
        }

        public static Mesh CrearCuboBiselado(float tamano = 0.62f, float bisel = 0.11f)
        {
            float o = tamano;
            float b = tamano - bisel;

            // 24 vértices de un cubo biselado (octágono truncado simplificado / cubo con esquinas biseladas)
            // Usamos un cubo con caras extruidas para bordes biselados marcados y núcleo interior.
            List<Vector3> triVerts = new List<Vector3>();

            // Caras principales reducidas (b) + biseles hacia (o)
            Vector3[] carasNormales =
            {
                Vector3.forward, Vector3.back, Vector3.up, Vector3.down, Vector3.right, Vector3.left
            };

            foreach (Vector3 n in carasNormales)
            {
                Vector3 u = Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized;
                Vector3 v = Vector3.Cross(n, u).normalized;

                Vector3 cOut = n * o;
                Vector3 p0 = cOut - u * b - v * b;
                Vector3 p1 = cOut + u * b - v * b;
                Vector3 p2 = cOut + u * b + v * b;
                Vector3 p3 = cOut - u * b + v * b;

                // Cara frontal plana
                AgregarQuad(triVerts, p0, p1, p2, p3);

                // Biseles laterales conectando hacia la arista intermedia
                Vector3 q0 = (n * b) - u * o - v * b;
                Vector3 q1 = (n * b) + u * o - v * b;
                Vector3 q2 = (n * b) + u * o + v * b;
                Vector3 q3 = (n * b) - u * o + v * b;

                AgregarQuad(triVerts, q0, q1, p1, p0);
                AgregarQuad(triVerts, q2, q3, p3, p2);
            }

            // Cubo interior ligeramente rotado para mayor profundidad visual
            float inner = tamano * 0.45f;
            AgregarCuboSimple(triVerts, inner);

            return ConstruirMallaBaricentrica("Malla_CuboBiselado", triVerts);
        }

        public static Mesh CrearPiramideFacetada(float radio = 0.72f, float altura = 1.25f)
        {
            List<Vector3> triVerts = new List<Vector3>();
            Vector3 punta = new Vector3(0f, altura * 0.6f, 0f);
            Vector3 baseCentro = new Vector3(0f, -altura * 0.4f, 0f);

            int lados = 4;
            Vector3[] basePts = new Vector3[lados];
            for (int i = 0; i < lados; i++)
            {
                float ang = (i / (float)lados) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                basePts[i] = new Vector3(Mathf.Cos(ang) * radio, baseCentro.y, Mathf.Sin(ang) * radio);
            }

            for (int i = 0; i < lados; i++)
            {
                Vector3 a = basePts[i];
                Vector3 b = basePts[(i + 1) % lados];
                Vector3 mid = (a + b + punta) / 3f + Vector3.Cross(b - a, punta - a).normalized * 0.08f;

                // Facetado de 3 sub-triángulos por cara para aristas neón internas
                AgregarTri(triVerts, a, b, mid);
                AgregarTri(triVerts, b, punta, mid);
                AgregarTri(triVerts, punta, a, mid);

                // Tapa de la base
                AgregarTri(triVerts, baseCentro, b, a);
            }

            return ConstruirMallaBaricentrica("Malla_PiramideFacetada", triVerts);
        }

        public static Mesh CrearOctaedroCristalino(float radio = 0.72f)
        {
            List<Vector3> triVerts = new List<Vector3>();
            AgregarOctaedro(triVerts, radio, Quaternion.identity);
            AgregarOctaedro(triVerts, radio * 0.55f, Quaternion.Euler(45f, 45f, 0f));
            return ConstruirMallaBaricentrica("Malla_OctaedroCristalino", triVerts);
        }

        public static Mesh CrearMallaNave()
        {
            List<Vector3> triVerts = new List<Vector3>();

            // Fuselaje central estilizado (eje +Z hacia adelante, -Z hacia cámara)
            Vector3 morro = new Vector3(0f, 0.02f, 1.35f);
            Vector3 colaSup = new Vector3(0f, 0.22f, -0.78f);
            Vector3 colaInf = new Vector3(0f, -0.18f, -0.72f);
            Vector3 hombroIzq = new Vector3(-0.34f, 0.10f, 0.20f);
            Vector3 hombroDer = new Vector3(0.34f, 0.10f, 0.20f);
            Vector3 panzaIzq = new Vector3(-0.28f, -0.16f, 0.15f);
            Vector3 panzaDer = new Vector3(0.28f, -0.16f, 0.15f);

            // Nariz
            AgregarTri(triVerts, morro, hombroDer, hombroIzq);
            AgregarTri(triVerts, morro, panzaDer, hombroDer);
            AgregarTri(triVerts, morro, hombroIzq, panzaIzq);
            AgregarTri(triVerts, morro, panzaIzq, panzaDer);

            // Cuerpo trasero
            AgregarQuad(triVerts, hombroIzq, hombroDer, colaSup, colaSup);
            AgregarTri(triVerts, hombroDer, panzaDer, colaInf);
            AgregarTri(triVerts, hombroDer, colaInf, colaSup);
            AgregarTri(triVerts, hombroIzq, colaSup, colaInf);
            AgregarTri(triVerts, hombroIzq, colaInf, panzaIzq);
            AgregarTri(triVerts, panzaIzq, colaInf, panzaDer);

            // Alas delta barridas (Izquierda y Derecha)
            Vector3 alaIzqRaizDel = new Vector3(-0.26f, 0.02f, 0.45f);
            Vector3 alaIzqRaizTras = new Vector3(-0.28f, 0.00f, -0.62f);
            Vector3 alaIzqPunta = new Vector3(-1.28f, -0.08f, -0.48f);
            Vector3 alaIzqWinglet = new Vector3(-1.38f, 0.24f, -0.68f);

            AgregarTri(triVerts, alaIzqRaizDel, alaIzqRaizTras, alaIzqPunta);
            AgregarTri(triVerts, alaIzqPunta, alaIzqRaizTras, alaIzqRaizDel);
            AgregarTri(triVerts, alaIzqPunta, alaIzqRaizTras, alaIzqWinglet);
            AgregarTri(triVerts, alaIzqWinglet, alaIzqRaizTras, alaIzqPunta);

            Vector3 alaDerRaizDel = new Vector3(0.26f, 0.02f, 0.45f);
            Vector3 alaDerRaizTras = new Vector3(0.28f, 0.00f, -0.62f);
            Vector3 alaDerPunta = new Vector3(1.28f, -0.08f, -0.48f);
            Vector3 alaDerWinglet = new Vector3(1.38f, 0.24f, -0.68f);

            AgregarTri(triVerts, alaDerRaizDel, alaDerPunta, alaDerRaizTras);
            AgregarTri(triVerts, alaDerRaizTras, alaDerPunta, alaDerRaizDel);
            AgregarTri(triVerts, alaDerPunta, alaDerWinglet, alaDerRaizTras);
            AgregarTri(triVerts, alaDerRaizTras, alaDerWinglet, alaDerPunta);

            // Góndolas de propulsores gemelos
            AgregarCaja(triVerts, new Vector3(-0.46f, -0.04f, -0.62f), new Vector3(0.16f, 0.14f, 0.34f));
            AgregarCaja(triVerts, new Vector3(0.46f, -0.04f, -0.62f), new Vector3(0.16f, 0.14f, 0.34f));

            Mesh mesh = new Mesh { name = "Malla_NaveJugador3D" };
            int[] tris = new int[triVerts.Count];
            Vector2[] uvs = new Vector2[triVerts.Count];
            for (int i = 0; i < triVerts.Count; i++)
            {
                tris[i] = i;
                uvs[i] = new Vector2(triVerts[i].x * 0.5f + 0.5f, triVerts[i].z * 0.5f + 0.5f);
            }
            mesh.SetVertices(triVerts);
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CrearMallaCabina()
        {
            List<Vector3> triVerts = new List<Vector3>();
            Vector3 frente = new Vector3(0f, 0.10f, 0.72f);
            Vector3 cima = new Vector3(0f, 0.32f, 0.05f);
            Vector3 atras = new Vector3(0f, 0.18f, -0.45f);
            Vector3 izq = new Vector3(-0.18f, 0.10f, 0.05f);
            Vector3 der = new Vector3(0.18f, 0.10f, 0.05f);

            AgregarTri(triVerts, frente, der, cima);
            AgregarTri(triVerts, frente, cima, izq);
            AgregarTri(triVerts, cima, der, atras);
            AgregarTri(triVerts, cima, atras, izq);

            Mesh mesh = new Mesh { name = "Malla_CabinaNave" };
            int[] tris = new int[triVerts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetVertices(triVerts);
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CrearConoPlasma(float radio = 0.13f, float largo = 0.75f, int lados = 10)
        {
            List<Vector3> triVerts = new List<Vector3>();
            Vector3 punta = new Vector3(0f, 0f, -largo);
            for (int i = 0; i < lados; i++)
            {
                float a0 = (i / (float)lados) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)lados) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radio, Mathf.Sin(a0) * radio, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radio, Mathf.Sin(a1) * radio, 0f);
                AgregarTri(triVerts, p0, p1, punta);
                AgregarTri(triVerts, p1, p0, Vector3.zero);
            }

            Mesh mesh = new Mesh { name = "Malla_ConoPlasma" };
            int[] tris = new int[triVerts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetVertices(triVerts);
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CrearEsferaEscudo(float radio = 1.65f, int segLat = 10, int segLon = 16)
        {
            Mesh mesh = new Mesh { name = "Malla_EsferaEscudo" };
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int lat = 0; lat <= segLat; lat++)
            {
                float v = (float)lat / segLat;
                float phi = v * Mathf.PI;
                for (int lon = 0; lon <= segLon; lon++)
                {
                    float u = (float)lon / segLon;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 pos = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta)
                    ) * radio;
                    verts.Add(pos);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = segLon + 1;
            for (int lat = 0; lat < segLat; lat++)
            {
                for (int lon = 0; lon < segLon; lon++)
                {
                    int a = lat * stride + lon;
                    int b = a + 1;
                    int c = (lat + 1) * stride + lon;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh ConstruirMallaBaricentrica(string nombre, List<Vector3> triVerts)
        {
            Mesh mesh = new Mesh { name = nombre };
            int count = triVerts.Count;
            int[] tris = new int[count];
            List<Vector3> bary = new List<Vector3>(count);

            for (int i = 0; i < count; i += 3)
            {
                tris[i] = i;
                tris[i + 1] = i + 1;
                tris[i + 2] = i + 2;
                bary.Add(new Vector3(1f, 0f, 0f));
                bary.Add(new Vector3(0f, 1f, 0f));
                bary.Add(new Vector3(0f, 0f, 1f));
            }

            mesh.SetVertices(triVerts);
            mesh.SetUVs(1, bary); // TEXCOORD1
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(12f, 12f, 12f));
            return mesh;
        }

        private static void AgregarTri(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c)
        {
            list.Add(a); list.Add(b); list.Add(c);
        }

        private static void AgregarQuad(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AgregarTri(list, a, b, c);
            AgregarTri(list, a, c, d);
        }

        private static void AgregarCuboSimple(List<Vector3> list, float s)
        {
            AgregarCaja(list, Vector3.zero, new Vector3(s, s, s));
        }

        private static void AgregarCaja(List<Vector3> list, Vector3 c, Vector3 e)
        {
            Vector3 p000 = c + new Vector3(-e.x, -e.y, -e.z);
            Vector3 p100 = c + new Vector3( e.x, -e.y, -e.z);
            Vector3 p110 = c + new Vector3( e.x,  e.y, -e.z);
            Vector3 p010 = c + new Vector3(-e.x,  e.y, -e.z);
            Vector3 p001 = c + new Vector3(-e.x, -e.y,  e.z);
            Vector3 p101 = c + new Vector3( e.x, -e.y,  e.z);
            Vector3 p111 = c + new Vector3( e.x,  e.y,  e.z);
            Vector3 p011 = c + new Vector3(-e.x,  e.y,  e.z);

            AgregarQuad(list, p000, p010, p110, p100); // Back
            AgregarQuad(list, p101, p111, p011, p001); // Front
            AgregarQuad(list, p010, p011, p111, p110); // Top
            AgregarQuad(list, p001, p000, p100, p101); // Bottom
            AgregarQuad(list, p100, p110, p111, p101); // Right
            AgregarQuad(list, p001, p011, p010, p000); // Left
        }

        private static void AgregarOctaedro(List<Vector3> list, float s, Quaternion rot)
        {
            Vector3 top = rot * new Vector3(0f, s, 0f);
            Vector3 bot = rot * new Vector3(0f, -s, 0f);
            Vector3 lft = rot * new Vector3(-s, 0f, 0f);
            Vector3 rgt = rot * new Vector3(s, 0f, 0f);
            Vector3 bck = rot * new Vector3(0f, 0f, -s);
            Vector3 fwd = rot * new Vector3(0f, 0f, s);

            AgregarTri(list, top, fwd, rgt);
            AgregarTri(list, top, rgt, bck);
            AgregarTri(list, top, bck, lft);
            AgregarTri(list, top, lft, fwd);

            AgregarTri(list, bot, rgt, fwd);
            AgregarTri(list, bot, bck, rgt);
            AgregarTri(list, bot, lft, bck);
            AgregarTri(list, bot, fwd, lft);
        }
    }
}
