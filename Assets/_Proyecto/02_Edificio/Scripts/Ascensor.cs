using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Proyecto.Edificio
{
    /// <summary>
    /// Una cabina de ascensor. Cada piso tiene su propia cabina fija, una encima de otra: al viajar se cierran las puertas,
    /// se espera y se traslada a los ocupantes al piso de destino. Con más personas que la capacidad no se mueve.
    /// </summary>
    public class Ascensor : MonoBehaviour
    {
        public int cabina;
        public int capacidad = 4;
        public float alturaPiso = 3.6f;
        public Vector3 interior = new Vector3(1.8f, 2f, 2.5f);   // volumen donde se cuentan los ocupantes
        public float segundosPorPiso = 1.5f;
        public float segundosPuertaAbierta = 6f;

        public static readonly List<Ascensor> Todos = new List<Ascensor>();
        float retenidaHasta;       // alguien está entrando o saliendo: no cerrar

        /// <summary>Lugares para quienes siguen al jugador (con él suman la capacidad).</summary>
        public readonly object[] Lugares = new object[3];
        /// <summary>Quién está cruzando la puerta: pasan de a uno para no atravesarse.</summary>
        public object EnPuerta;

        public int PisoActual { get; private set; }
        public bool Sobrecargado { get; private set; }
        public bool FueraDeServicio { get; private set; }
        int llamada = -1;          // piso que pidió el jugador, para avisarle en pantalla
        float llegadaHasta;

        enum Estado { Quieto, Cerrando, Viajando }
        Estado estado = Estado.Quieto;
        readonly List<int> pedidos = new List<int>();
        readonly Dictionary<int, PuertaAscensor> puertas = new Dictionary<int, PuertaAscensor>();
        float apertura, espera;     // apertura de la puerta del piso actual: 0 cerrada, 1 abierta
        bool quiereAbierta;

        void Start() => Preparar();
        void OnEnable() => Todos.Add(this);
        void OnDisable() => Todos.Remove(this);

        /// <summary>Si un punto (a la altura de los pies) está dentro de la cabina del piso actual.</summary>
        public bool Contiene(Vector3 pies)
        {
            var l = Quaternion.Inverse(transform.rotation) * (pies - Centro);
            return Mathf.Abs(l.x) < interior.x / 2f && Mathf.Abs(l.z) < interior.z / 2f && l.y > -0.5f && l.y < interior.y;
        }

        /// <summary>Centro del suelo de la cabina en el piso actual.</summary>
        public Vector3 Centro => transform.position + Vector3.up * (PisoActual * alturaPiso);
        public bool Abierto => estado != Estado.Viajando && apertura >= 0.8f;
        public Vector3 PosicionPuerta => puertas.TryGetValue(PisoActual, out var p) ? p.transform.position : Centro;
        public void Retener() => retenidaHasta = Time.time + 0.5f;

        public void Preparar()
        {
            puertas.Clear();
            foreach (var p in FindObjectsByType<PuertaAscensor>())
                if (p.cabina == cabina) { puertas[p.piso] = p; p.Abrir(0f); }
            Indicar();
        }

        /// <summary>Llamada desde un piso o botón de destino dentro de la cabina.</summary>
        public void Pedir(int piso)
        {
            if (FueraDeServicio)
            {
                Proyecto.Compartido.Simulacro.Alerta("ASCENSOR FUERA DE SERVICIO\nUsa las escaleras");
                return;
            }
            llamada = piso;
            llegadaHasta = 0f;
            if (piso == PisoActual && estado != Estado.Viajando)
            {
                estado = Estado.Quieto;
                quiereAbierta = true;
                espera = segundosPuertaAbierta;
            }
            else if (!pedidos.Contains(piso)) pedidos.Add(piso);
        }

        /// <summary>El fuego dañó el ascensor. Si está viajando, primero termina el viaje.</summary>
        public void DejarFueraDeServicio()
        {
            FueraDeServicio = true;
            llamada = -1;
            Indicar();
        }

        /// <summary>Texto para la pantalla mientras el jugador espera el ascensor (null si no hay nada que avisar).</summary>
        public string Aviso()
        {
            if (llamada < 0) return null;
            string donde = llamada == 0 ? "planta baja" : "piso " + llamada;
            if (PisoActual == llamada && estado != Estado.Viajando && apertura >= 0.9f)
            {
                if (llegadaHasta == 0f) llegadaHasta = Time.time + 3f;
                if (Time.time > llegadaHasta) { llamada = -1; return null; }
                return "El ascensor llegó (" + donde + ")";
            }
            if (estado == Estado.Viajando && pedidos.Count > 0 && pedidos[0] == llamada)
                return espera < 1.8f ? "El ascensor está por llegar..."
                    : "Ascensor en camino a " + donde + " · " + Mathf.CeilToInt(espera) + " s";
            return "Ascensor solicitado (" + donde + ")...";
        }

        void Update() => Avanzar(Time.deltaTime);

        public void Avanzar(float dt)
        {
            int personas = Ocupantes().Count;
            bool sobrecarga = personas > capacidad;
            if (sobrecarga != Sobrecargado) { Sobrecargado = sobrecarga; Indicar(); }

            switch (estado)
            {
                case Estado.Quieto:
                    if (FueraDeServicio && pedidos.Count == 0) { quiereAbierta = personas > 0; break; }
                    if (pedidos.Count > 0 && Time.time >= retenidaHasta)
                    {
                        if (sobrecarga)
                        {
                            // Se queda con la puerta abierta hasta que bajen
                            pedidos.Clear();
                            quiereAbierta = true;
                        }
                        else if (apertura < 1f || espera <= segundosPuertaAbierta - 1.5f || !quiereAbierta)
                        {
                            estado = Estado.Cerrando;
                            quiereAbierta = false;
                        }
                    }
                    if (quiereAbierta && apertura >= 1f)
                    {
                        espera -= dt;
                        // Solo se cierra sola cuando está vacía
                        if (espera <= 0f && personas == 0) quiereAbierta = false;
                    }
                    break;

                case Estado.Cerrando:
                    if (sobrecarga || HayAlguienEnLaPuerta() || Time.time < retenidaHasta)
                    {
                        if (sobrecarga) pedidos.Clear();
                        estado = Estado.Quieto;
                        quiereAbierta = true;
                        espera = segundosPuertaAbierta;
                    }
                    else if (apertura <= 0f)
                    {
                        estado = Estado.Viajando;
                        espera = Mathf.Abs(pedidos[0] - PisoActual) * segundosPorPiso;
                    }
                    break;

                case Estado.Viajando:
                    espera -= dt;
                    if (espera <= 0f) Llegar();
                    break;
            }

            apertura = Mathf.MoveTowards(apertura, quiereAbierta ? 1f : 0f, dt * 1.5f);
            if (puertas.TryGetValue(PisoActual, out var puerta)) puerta.Abrir(apertura);
        }

        void Llegar()
        {
            int destino = pedidos[0];
            pedidos.RemoveAt(0);
            Vector3 salto = Vector3.up * ((destino - PisoActual) * alturaPiso);
            foreach (var t in Ocupantes()) Trasladar(t, salto);
            Physics.SyncTransforms();
            PisoActual = destino;
            estado = Estado.Quieto;
            quiereAbierta = true;
            espera = segundosPuertaAbierta;
            Indicar();
        }

        static void Trasladar(Transform t, Vector3 salto)
        {
            var agente = t.GetComponent<NavMeshAgent>();
            if (agente != null && agente.enabled) { agente.Warp(t.position + salto); return; }
            var control = t.GetComponent<CharacterController>();
            if (control != null) control.enabled = false;
            t.position += salto;
            if (control != null) control.enabled = true;
        }

        // Personas dentro de la cabina del piso actual: el jugador (CharacterController) o agentes con collider
        public List<Transform> Ocupantes()
        {
            var lista = new List<Transform>();
            Vector3 centro = transform.position + Vector3.up * (PisoActual * alturaPiso + 0.05f + interior.y / 2f);
            foreach (var c in Physics.OverlapBox(centro, interior / 2f, transform.rotation, ~0, QueryTriggerInteraction.Collide))
            {
                Transform persona = null;
                var control = c.GetComponentInParent<CharacterController>();
                if (control != null) persona = control.transform;
                else
                {
                    var agente = c.GetComponentInParent<NavMeshAgent>();
                    if (agente != null) persona = agente.transform;
                }
                if (persona != null && !lista.Contains(persona)) lista.Add(persona);
            }
            return lista;
        }

        bool HayAlguienEnLaPuerta()
        {
            if (!puertas.TryGetValue(PisoActual, out var puerta)) return false;
            foreach (var c in Physics.OverlapBox(puerta.transform.position + Vector3.up * 1.1f, new Vector3(0.45f, 0.9f, 0.12f)))
                if (c.GetComponentInParent<CharacterController>() != null || c.GetComponentInParent<NavMeshAgent>() != null)
                    return true;
            return false;
        }

        void Indicar()
        {
            string texto = FueraDeServicio ? "FUERA DE\nSERVICIO" : Sobrecargado ? $"SOBRECARGA\nmáx. {capacidad}" : PisoActual == 0 ? "PB" : PisoActual.ToString();
            foreach (var p in puertas.Values) p.Mostrar(texto);
        }
    }
}
