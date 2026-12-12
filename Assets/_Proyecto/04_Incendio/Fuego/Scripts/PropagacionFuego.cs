using System.Collections;
using System.Collections.Generic;
using Proyecto.Compartido;
using Proyecto.Edificio;
using Proyecto.Personajes.Jugador;
using UnityEngine;

namespace Proyecto.Incendio
{
    /// <summary>
    /// [REQ 4.2] Propagación: con una corrutina aparecen focos en zonas nuevas a medida que pasa el tiempo.
    /// Cada foco define: segundos tras la alarma, posición y si nace grande.
    /// Regla de diseño: no poner focos en la escalera ni el hall de los pisos altos (es la única bajada).
    /// </summary>
    public class PropagacionFuego : MonoBehaviour
    {
        [System.Serializable]
        public struct Foco
        {
            public float segundos;
            public Vector3 posicion;
            public bool grande;
            [Tooltip("Si el foco está dentro de un aula: nombre de su puerta y X del centro del aula")]
            public string puerta;
            public float aulaX;
        }

        [SerializeField] float crecimiento = 0.015f;     // tamaño por segundo (un foco pequeño tarda ~65 s en ser grande)
        [SerializeField] Foco[] focos =
        {
            new Foco { segundos = 0f,   posicion = new Vector3(9.2f, 14.4f, -5f),  grande = true, puerta = "Puerta_236-44", aulaX = 9.15f },   // Laboratorio 236-44 (origen)
            new Foco { segundos = 0f,   posicion = new Vector3(-6f, 7.2f, 0.9f) },                    // pasillo piso 2
            new Foco { segundos = 0f,   posicion = new Vector3(0.5f, 7.2f, 5f),     puerta = "Puerta_236-28", aulaX = 0.85f },    // Aula 236-28
            new Foco { segundos = 10f,  posicion = new Vector3(0.5f, 3.6f, -5.5f),  puerta = "Puerta_236-13", aulaX = 0.85f },    // Aula 236-13
            new Foco { segundos = 15f,  posicion = new Vector3(-8f, 10.8f, -5f),    puerta = "Puerta_236-32", aulaX = -7.45f },   // Aula 236-32
            new Foco { segundos = 40f,  posicion = new Vector3(9.5f, 10.8f, 5f),    puerta = "Puerta_236-39", aulaX = 9.15f },    // Aula 236-39
            new Foco { segundos = 20f,  posicion = new Vector3(-13f, 3.6f, -0.9f) },                  // pasillo piso 1
            new Foco { segundos = 35f,  posicion = new Vector3(-24f, 0f, 1.5f) },                     // hall planta baja
            new Foco { segundos = 50f,  posicion = new Vector3(21f, 10.8f, 0f),    grande = true },   // fondo pasillo piso 3
            new Foco { segundos = 75f,  posicion = new Vector3(18f, 7.2f, 0f),     grande = true },   // fondo pasillo piso 2
            new Foco { segundos = 110f, posicion = new Vector3(16f, 3.6f, 0.5f),   grande = true },   // fondo pasillo piso 1
            new Foco { segundos = 150f, posicion = new Vector3(-1f, 14.4f, 0.8f),  grande = true },   // pasillo piso 4
        };
        public Material fuego, humo;
        public static int Apagados;

        void Awake()
        {
            Apagados = 0;
            Simulacro.AlAlarma += () => StartCoroutine(Propagar());
        }

        IEnumerator Propagar()
        {
            var salud = FindAnyObjectByType<SaludJugador>();
            var pendientes = new List<Foco>(focos);
            pendientes.Sort((a, b) => a.segundos.CompareTo(b.segundos));
            var humos = GetComponent<GestorHumo>();
            foreach (var f in pendientes)
            {
                while (Simulacro.TiempoEmergencia < f.segundos) yield return null;
                if (Simulacro.Fase != FaseSimulacro.Emergencia) yield break;
                var go = new GameObject("Fuego");
                go.transform.SetParent(transform);
                go.transform.position = f.posicion;
                var foco = go.AddComponent<Fuego>();
                foco.Iniciar(f.grande, crecimiento, fuego, humo, salud);
                int piso = Mathf.RoundToInt(f.posicion.y / 3.6f);
                if (string.IsNullOrEmpty(f.puerta)) humos.LlenarPiso(piso);
                else humos.LlenarAula(piso, f.aulaX, Mathf.Sign(f.posicion.z), foco, Puerta.Buscar(f.puerta));
            }
        }
    }
}
