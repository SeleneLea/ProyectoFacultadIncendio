using System.Collections.Generic;
using Proyecto.Compartido;
using Proyecto.Personajes.Jugador;
using UnityEngine;
using UnityEngine.AI;

namespace Proyecto.Personajes
{
    /// <summary>
    /// [REQ 2] Crea las personas repartidas en pisos y aulas, con velocidades y conductas distintas.
    /// [REQ 3] Crea las personas atrapadas o heridas que hay que rescatar.
    /// Todas las cantidades y posiciones se editan aquí o en el Inspector (escena Personajes).
    /// </summary>
    public class GestorPersonas : MonoBehaviour
    {
        [Header("[REQ 2] Personas en movimiento")]
        [SerializeField] int[] personasPorPiso = { 4, 5, 5, 5, 5 };        // PB, 1, 2, 3, 4
        [SerializeField] int desorientadas = 2;
        public Vector3 puntoEncuentro = new Vector3(-26.7f, 0f, -21.3f);
        public Vector3 salidaPrincipal = new Vector3(-42f, 0f, 0f);

        [Header("[REQ 3] Personas atrapadas o heridas (posición en el mundo)")]
        [SerializeField] Vector3[] heridas =
        {
            new Vector3(-7.5f, 3.6f, 3.2f),     // Aula 236-17 (piso 1)
            new Vector3(0.8f, 7.2f, -3.2f),     // Aula 236-23 (piso 2)
            new Vector3(-2.4f, 14.4f, 5f),      // Laboratorio 236-48 (piso 4)
        };

        [System.Serializable]
        public struct Funcionario
        {
            public string cargo;
            public int puntos;
            public Vector3 posicion;
        }

        [Header("[REQ 3] Funcionarios encerrados en las oficinas del piso 3 (puntos por salvarlos)")]
        [SerializeField] Funcionario[] funcionarios =
        {
            new Funcionario { cargo = "Decano Miguel Peinado", puntos = 50, posicion = new Vector3(-35.4f, 10.8f, 0.1f) },  // cuarto del fondo, al centro
            new Funcionario { cargo = "Director de carrera", puntos = 20, posicion = new Vector3(-35.2f, 10.8f, -4.4f) },
            new Funcionario { cargo = "Director de carrera", puntos = 20, posicion = new Vector3(-35.2f, 10.8f, 4.4f) },
            new Funcionario { cargo = "Administrativo", puntos = 10, posicion = new Vector3(-29.8f, 10.8f, -5.2f) },
            new Funcionario { cargo = "Administrativo", puntos = 10, posicion = new Vector3(-29.8f, 10.8f, 5.2f) },
        };

        [Header("Materiales")]
        public Material piel;
        public Material pantalon;
        public Material[] ropa;

        [Header("Resaltado de personas por rescatar (mismo piso que el jugador)")]
        public Material resalteMascara;
        public Material resalteBorde;

        readonly Dictionary<Persona, bool> resaltadas = new Dictionary<Persona, bool>();

        public Transform Jugador { get; private set; }

        public static int Piso(float y) => Mathf.FloorToInt((y + 0.6f) / 3.6f);
        public bool PorRescatar(Persona p) => p.NecesitaAyuda && !p.Siguiendo && !p.Fuera;
        public Vector3 PuntoEncuentro => puntoEncuentro;
        public readonly List<Persona> Todas = new List<Persona>();
        public readonly List<Persona> Heridas = new List<Persona>();

        // Puertas de las aulas: lado z<0 y lado z>0
        static readonly float[] PUERTAS_OESTE = { -13.1f, -4.7f, 3.6f, 11.9f, 22.6f };
        static readonly float[] PUERTAS_ESTE = { -18.6f, -10.3f, -1.9f, 6.4f, 14.7f };
        static readonly Vector3[] PUNTOS_PB =
        {
            new Vector3(-28f, 0f, 0f), new Vector3(-33.3f, 0f, 3f), new Vector3(-1.2f, 0f, 1f),
            new Vector3(-8.7f, 0f, 2.5f), new Vector3(-12f, 0f, -6.5f), new Vector3(8f, 0f, -6.5f), new Vector3(-40f, 0f, 2f)
        };

        void Awake()
        {
            Simulacro.AlListo += Crear;
            Simulacro.AlAlarma += () => { foreach (var p in Todas) p.Alarmar(); };
        }

        void Crear()
        {
            var controlador = FindAnyObjectByType<ControladorJugador>();
            Jugador = controlador.transform;

            int creadas = 0;
            for (int piso = 0; piso < personasPorPiso.Length; piso++)
            {
                var puntos = PuntosDelPiso(piso);
                for (int i = 0; i < personasPorPiso[piso]; i++, creadas++)
                {
                    var conducta = i == 0 && piso > 0 && desorientadas-- > 0 ? Conducta.Desorientada
                        : (Conducta)(creadas % 3);     // normal, apurada, lenta
                    var inicio = puntos[(i * 3 + 1) % puntos.Length];
                    Todas.Add(CrearPersona("Persona_P" + piso + "_" + i, inicio, puntos, conducta, controlador));
                }
            }
            foreach (var pos in heridas)
            {
                MallaNavegacion.Buscar(pos, out var p, 2.5f);
                var herida = CrearPersona("Herida_" + Heridas.Count, p, new[] { p }, Conducta.Herida, controlador);
                Heridas.Add(herida);
                Todas.Add(herida);
            }
            // [REQ 3] Esperan en su oficina hasta que el jugador abre la puerta y los guía (tecla E)
            for (int i = 0; i < funcionarios.Length; i++)
            {
                var f = funcionarios[i];
                MallaNavegacion.Buscar(f.posicion, out var p, 1.5f);
                var persona = CrearPersona("Funcionario_" + i, p, new[] { p }, Conducta.Funcionario, controlador);
                persona.cargo = f.cargo;
                persona.puntos = f.puntos;
                persona.transform.Find("Letrero").GetComponent<TMPro.TextMeshPro>().text = $"{f.cargo}\n{f.puntos} puntos";
                Todas.Add(persona);
            }
        }

        Vector3[] PuntosDelPiso(int piso)
        {
            var crudos = new List<Vector3>();
            if (piso == 0) crudos.AddRange(PUNTOS_PB);
            else
                for (int i = 0; i < 5; i++)
                {
                    float y = piso * 3.6f;
                    crudos.Add(new Vector3(PUERTAS_OESTE[i], y, -4f));    // dentro del aula
                    crudos.Add(new Vector3(PUERTAS_ESTE[i], y, 4f));
                    crudos.Add(new Vector3(PUERTAS_ESTE[i], y, 0f));      // pasillo
                }
            var buenos = new List<Vector3>();
            foreach (var c in crudos)
                if (MallaNavegacion.Buscar(c, out var p) && TieneSalida(p)) buenos.Add(p);
            return buenos.ToArray();
        }

        /// <summary>Descarta huecos entre muebles desde los que no se puede llegar afuera.</summary>
        public bool TieneSalida(Vector3 desde)
        {
            MallaNavegacion.Buscar(puntoEncuentro, out var meta, 3f);
            var filtro = new NavMeshQueryFilter { agentTypeID = MallaNavegacion.TipoAgente, areaMask = NavMesh.AllAreas };
            var ruta = new NavMeshPath();
            return NavMesh.CalculatePath(desde, meta, filtro, ruta) && ruta.status == NavMeshPathStatus.PathComplete;
        }

        Persona CrearPersona(string nombre, Vector3 pos, Vector3[] puntos, Conducta conducta, ControladorJugador controlador)
        {
            var go = new GameObject(nombre);
            go.SetActive(false);
            go.transform.SetParent(transform);
            go.transform.position = pos;

            var cuerpo = new GameObject("Visual").transform;
            cuerpo.SetParent(go.transform, false);
            var camisa = ropa[Random.Range(0, ropa.Length)];
            Utiles.Pieza(PrimitiveType.Cube, cuerpo, new Vector3(-0.1f, 0.4f, 0f), new Vector3(0.15f, 0.8f, 0.17f), pantalon);
            Utiles.Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0.1f, 0.4f, 0f), new Vector3(0.15f, 0.8f, 0.17f), pantalon);
            Utiles.Pieza(PrimitiveType.Capsule, cuerpo, new Vector3(0f, 1.12f, 0f), new Vector3(0.42f, 0.36f, 0.3f), camisa);
            Utiles.Pieza(PrimitiveType.Sphere, cuerpo, new Vector3(0f, 1.62f, 0f), Vector3.one * 0.27f, piel);

            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.28f; col.height = 1.75f; col.center = Vector3.up * 0.88f;
            // Colisiona con el jugador; si la empuja, la persona cede el paso (ver Persona.ApartarseDelJugador)

            var a = go.AddComponent<NavMeshAgent>();
            a.agentTypeID = MallaNavegacion.TipoAgente;
            a.radius = MallaNavegacion.RadioAgente;
            a.height = MallaNavegacion.AlturaAgente;
            a.speed = conducta == Conducta.Apurada ? Random.Range(2.8f, 3.4f)
                    : conducta == Conducta.Lenta ? Random.Range(1.1f, 1.5f)
                    : conducta == Conducta.Herida ? 2.2f : Random.Range(1.8f, 2.4f);
            a.acceleration = 10f;
            a.angularSpeed = 360f;
            a.avoidancePriority = Random.Range(20, 80);
            a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            var letrero = Utiles.Letrero(go.transform, "", Vector3.up * 2.05f, 2.2f, new Color(1f, 0.25f, 0.2f));
            var persona = go.AddComponent<Persona>();
            persona.conducta = conducta;
            go.SetActive(true);
            persona.Iniciar(this, a, cuerpo, puntos, letrero);
            return persona;
        }

        List<Bounds> muebles;

        /// <summary>
        /// Posición y giro para una persona que se desmaya: el cuerpo (1,75 m hacia atrás) no debe tocar muebles
        /// ni paredes. Primero prueba donde está y luego cada vez más lejos.
        /// </summary>
        public void LugarParaCaer(Persona p, out Vector3 pos, out Quaternion giro)
        {
            if (muebles == null)
            {
                // Se usa la forma visible porque las sillas y las PC no tienen colisionador
                muebles = new List<Bounds>();
                foreach (var r in FindObjectsByType<MeshRenderer>())
                    if (r.gameObject.scene.name == "Edificio") muebles.Add(r.bounds);
            }
            var origen = p.transform.position;
            for (float radio = 0f; radio <= 3.2f; radio += 0.4f)
                for (int k = 0; k < (radio == 0f ? 1 : 16); k++)
                {
                    var c = origen + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * radio;
                    if (!MallaNavegacion.Buscar(c, out var punto, 0.4f) || !TieneSalida(punto)) continue;
                    for (int a = 0; a < 24; a++)
                    {
                        var rot = Quaternion.Euler(0f, a * 15f, 0f);
                        if (!CuerpoLibre(punto, rot)) continue;
                        pos = punto; giro = rot;
                        return;
                    }
                }
            pos = origen; giro = p.transform.rotation;
        }

        bool CuerpoLibre(Vector3 pos, Quaternion rot)
        {
            for (float z = 0.05f; z >= -1.8f; z -= 0.2f)
            {
                var c = pos + rot * new Vector3(0f, 0.5f, z);
                var zona = new Bounds(c, new Vector3(0.5f, 0.76f, 0.5f));
                foreach (var m in muebles)
                    if (m.Intersects(zona)) return false;
                if (!Physics.Raycast(c, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore)) return false;   // sin piso debajo
            }
            return true;
        }

        /// <summary>Añade o quita el borde brillante, visible a través de las paredes.</summary>
        void Resaltar(Persona p, bool si)
        {
            if (resaltadas.TryGetValue(p, out var ya) && ya == si) return;
            resaltadas[p] = si;
            foreach (var r in p.transform.Find("Visual").GetComponentsInChildren<MeshRenderer>())
            {
                var original = r.sharedMaterials[0];
                r.sharedMaterials = si ? new[] { original, resalteMascara, resalteBorde } : new[] { original };
            }
        }

        void LateUpdate()
        {
            // Los letreros miran siempre a la cámara
            var cam = Camera.main != null ? Camera.main.transform : Jugador;
            if (cam == null) return;
            foreach (var p in Todas)
                if (p.NecesitaAyuda)
                {
                    Resaltar(p, Simulacro.Fase == FaseSimulacro.Emergencia && PorRescatar(p)
                                && Piso(p.transform.position.y) == Piso(Jugador.position.y));
                    var t = p.transform.Find("Letrero");
                    t.rotation = Quaternion.LookRotation(t.position - cam.position);
                }
        }
    }
}
