using System.Collections.Generic;
using Proyecto.Compartido;
using UnityEngine;

namespace Proyecto.Emergencia
{
    /// <summary>
    /// [REQ 4.4] Señales de salida con material de Shader Graph (Shaders/SenalSalida.shadergraph).
    /// Estados: normal (verde fijo), emergencia (verde parpadeando), salida bloqueada (rojo rápido).
    /// </summary>
    public class Senalizacion : MonoBehaviour
    {
        [System.Serializable]
        public struct Senal
        {
            public Vector3 posicion;
            public float giro;          // 0: se lee mirando hacia +Z
            public string texto;
            public bool haciaLateral;   // conduce a la salida que se bloquea
        }

        public Material material;
        public Material placa;       // fondo negro de los letreros de piso
        [SerializeField] float parpadeoEmergencia = 3.5f, parpadeoBloqueada = 6f;   // veces por segundo
        [SerializeField] Color verde = new Color(0.05f, 0.75f, 0.25f), rojo = new Color(0.9f, 0.08f, 0.05f);
        [SerializeField] List<Senal> senales = new List<Senal>();

        readonly List<(Renderer r, TMPro.TextMeshPro t, bool lateral)> creadas = new List<(Renderer, TMPro.TextMeshPro, bool)>();

        void Reset() => senales = PorDefecto();

        /// <summary>Posiciones de las señales. Giro 90/270: paredes perpendiculares al pasillo.</summary>
        public static List<Senal> PorDefecto()
        {
            var lista = new List<Senal>();
            // Una por pasillo: en el muro sobre el paso hacia la escalera
            for (int piso = 0; piso < 5; piso++)
                lista.Add(new Senal { posicion = new Vector3(-19.86f, piso * 3.6f + 2.85f, 0f), giro = 90f, texto = "SALIDA DE EMERGENCIA" });
            // Planta baja: las dos salidas
            lista.Add(new Senal { posicion = new Vector3(-28f, 2.75f, -4.6f), giro = 0f, texto = "SALIDA DE EMERGENCIA", haciaLateral = true });
            lista.Add(new Senal { posicion = new Vector3(-37.6f, 2.9f, 0f), giro = 90f, texto = "SALIDA PRINCIPAL" });
            return lista;
        }

        void Awake()
        {
            if (senales.Count == 0) senales = PorDefecto();
            Simulacro.AlListo += Crear;
            Simulacro.AlAlarma += () => Pintar(false);
            Simulacro.AlRutaBloqueada += () => Pintar(true);
        }

        /// <summary>
        /// Número de cada piso en el muro del hall de la escalera, igual al "PISO #4" que ya trae el modelo.
        /// </summary>
        void LetrerosDePiso()
        {
            for (int piso = 0; piso < 4; piso++)
            {
                string texto = piso == 0 ? "PLANTA BAJA" : "PISO #" + piso;
                float ancho = 0.085f * texto.Length + 0.14f;
                var raiz = new GameObject("LetreroPiso_" + piso).transform;
                raiz.SetParent(transform, false);
                // En planta baja se corre para no tapar la ventanilla de Cajas
                raiz.position = new Vector3(-20.11f, piso * 3.6f + 2f, piso == 0 ? 2.65f : 1.8f);
                raiz.rotation = Quaternion.Euler(0f, 90f, 0f);
                Utiles.Pieza(PrimitiveType.Cube, raiz, Vector3.zero, new Vector3(ancho, 0.2f, 0.015f), placa);
                Utiles.Letrero(raiz, texto, new Vector3(0f, 0f, -0.012f), 1.3f, Color.white);
            }
        }

        void Crear()
        {
            LetrerosDePiso();
            foreach (var s in senales)
            {
                var raiz = new GameObject("Senal").transform;
                raiz.SetParent(transform, false);
                raiz.localPosition = s.posicion;
                raiz.localRotation = Quaternion.Euler(0f, s.giro - 180f, 0f);
                var panel = Utiles.Pieza(PrimitiveType.Cube, raiz, Vector3.zero, new Vector3(2.1f, 0.38f, 0.05f), material);
                var frente = Utiles.Letrero(raiz, s.texto, new Vector3(0f, 0f, -0.03f), 1.3f, Color.white);
                var dorso = Utiles.Letrero(raiz, "SALIDA", new Vector3(0f, 0f, 0.03f), 1.3f, Color.white);
                dorso.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                creadas.Add((panel.GetComponent<Renderer>(), frente, s.haciaLateral));
                Estado(panel.GetComponent<Renderer>(), verde, 0f);
            }
        }

        void Pintar(bool bloqueada)
        {
            foreach (var (r, t, lateral) in creadas)
            {
                bool roja = bloqueada && lateral;
                Estado(r, roja ? rojo : verde, roja ? parpadeoBloqueada : parpadeoEmergencia);
                if (roja) t.text = "SALIDA BLOQUEADA";
            }
        }

        static void Estado(Renderer r, Color color, float parpadeos)
        {
            var bloque = new MaterialPropertyBlock();
            bloque.SetColor("_Color", color);
            bloque.SetFloat("_Frecuencia", parpadeos);
            r.SetPropertyBlock(bloque);
        }
    }
}
