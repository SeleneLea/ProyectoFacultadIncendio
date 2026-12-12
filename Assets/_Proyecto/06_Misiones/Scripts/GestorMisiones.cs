using Proyecto.Compartido;
using Proyecto.Emergencia;
using Proyecto.Personajes;
using Proyecto.Personajes.Jugador;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Proyecto.Misiones
{
    /// <summary>
    /// [REQ 3] Misiones, cronómetro y condiciones de éxito o fracaso.
    /// </summary>
    public class GestorMisiones : MonoBehaviour
    {
        [SerializeField] float tiempoLimite = 330f;       // a los 5:30 el edificio está en llamas
        [SerializeField] Vector3 puntoEncuentro = new Vector3(-26.7f, 0f, -21.3f);
        [SerializeField] float radioEncuentro = 6f;

        public int Rescatadas { get; private set; }
        public int TotalHeridas { get; private set; }
        public int Guiadas { get; private set; }
        public int Evacuadas { get; private set; }
        public int TotalPersonas { get; private set; }
        public int Puntos { get; private set; }             // [REQ 3] por funcionarios salvados
        public int PuntosPosibles { get; private set; }
        public bool AlarmaActivada => alarma != null && alarma.ActivadaPorElJugador;
        public bool EnEncuentro { get; private set; }
        public bool Exito { get; private set; }
        public string Motivo { get; private set; }
        public float TiempoFinal { get; private set; }
        /// <summary>Personas que quedaron dentro cuando el edificio se quemó o el jugador cayó (-1: no aplica).</summary>
        public int Victimas { get; private set; } = -1;
        public float Restante => Mathf.Max(0f, tiempoLimite - Simulacro.TiempoEmergencia);

        GestorPersonas personas;
        SistemaAlarma alarma;
        SaludJugador salud;

        void Awake() => Simulacro.AlListo += () =>
        {
            personas = FindAnyObjectByType<GestorPersonas>();
            alarma = FindAnyObjectByType<SistemaAlarma>();
            salud = FindAnyObjectByType<SaludJugador>();
        };

        void Update()
        {
            if (salud == null || Simulacro.Fase == FaseSimulacro.Terminado) return;
            Contar();
            if (salud.Vida <= 0f)
            {
                Victimas = 1;
                Finalizar(false, "Te desmayaste por el fuego, el humo o las heridas.");
                return;
            }
            if (Simulacro.Fase != FaseSimulacro.Emergencia) return;

            var d = salud.transform.position - puntoEncuentro;
            EnEncuentro = Mathf.Abs(d.y) < 2f && new Vector2(d.x, d.z).magnitude < radioEncuentro;
            bool todas = Rescatadas >= TotalHeridas;
            if (EnEncuentro && todas) Finalizar(true, "Evacuaste y rescataste a todas las personas heridas.");
            else if (EnEncuentro && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                Finalizar(false, $"Terminaste con {TotalHeridas - Rescatadas} persona(s) herida(s) sin rescatar.");
            else if (Simulacro.TiempoEmergencia >= tiempoLimite) TiempoAgotado();
        }

        void TiempoAgotado()
        {
            if (Simulacro.BomberosLlamados)
            {
                Finalizar(false, $"Se acabó el tiempo. Los bomberos salvaron el edificio; quedaron {TotalPersonas - Evacuadas} persona(s) dentro.");
                return;
            }
            var j = salud.transform.position;
            bool jugadorFuera = j.y < 1f && (j.x < -39f || j.z < -9.5f);
            Victimas = TotalPersonas - Evacuadas + (jugadorFuera ? 0 : 1);
            Finalizar(false, Victimas > 0 ? "El incendio consumió todo el edificio."
                : "El edificio se quemó, pero no quedó nadie dentro.");
        }

        void Contar()
        {
            Rescatadas = Guiadas = Evacuadas = Puntos = PuntosPosibles = 0;
            TotalHeridas = personas.Heridas.Count;
            TotalPersonas = personas.Todas.Count;
            foreach (var p in personas.Todas)
            {
                PuntosPosibles += p.puntos;
                if (!p.Fuera) continue;
                Puntos += p.puntos;
                Evacuadas++;
                if (p.conducta == Conducta.Herida) Rescatadas++;
                if (p.conducta == Conducta.Desorientada) Guiadas++;
            }
        }

        void Finalizar(bool exito, string motivo)
        {
            Exito = exito;
            Motivo = motivo;
            TiempoFinal = Simulacro.TiempoEmergencia;
            Simulacro.Terminar();
        }
    }
}
