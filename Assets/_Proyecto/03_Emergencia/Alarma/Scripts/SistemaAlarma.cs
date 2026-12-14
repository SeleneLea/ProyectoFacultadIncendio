using Proyecto.Compartido;
using Proyecto.Personajes.Jugador;
using UnityEngine;

namespace Proyecto.Emergencia
{
    /// <summary>
    /// [REQ 3] Pulsadores de alarma (misión extra) y sirena. Si nadie la activa, suena sola.
    /// </summary>
    public class SistemaAlarma : MonoBehaviour
    {
        [SerializeField] float alarmaAutomatica = 90f;      // segundos
        [Header("Posiciones de los pulsadores (z = 1.34: pegados a la pared del pasillo)")]
        [SerializeField] Vector3[] pulsadores =
        {
            new Vector3(-31f, 1.35f, 1.64f),     // hall planta baja
            new Vector3(-16f, 4.9f, 1.34f),      // piso 1, lejos de las puertas y sus letreros
            new Vector3(-16f, 8.5f, 1.34f),      // piso 2
            new Vector3(-16f, 12.1f, 1.34f),     // piso 3
            new Vector3(-16f, 15.7f, 1.34f),     // piso 4
        };
        public Material rojo;

        public bool ActivadaPorElJugador { get; private set; }
        AudioSource sirena;
        float listo;

        void Awake()
        {
            Simulacro.AlListo += Crear;
            Simulacro.AlAlarma += Sonar;
            Simulacro.AlTerminar += () => sirena.Stop();
            sirena = gameObject.AddComponent<AudioSource>();
            sirena.loop = true;
            sirena.volume = 0.12f;
            sirena.clip = Utiles.Tono("sirena", 1f, t => Mathf.Sin(2f * Mathf.PI * (t < 0.5f ? 760f : 580f) * t) * 0.8f);
        }

        void Crear()
        {
            listo = Time.time;
            foreach (var p in pulsadores)
            {
                var caja = Utiles.Pieza(PrimitiveType.Cube, transform, p, new Vector3(0.3f, 0.3f, 0.12f), rojo, true);
                caja.name = "PulsadorAlarma";
                caja.AddComponent<PulsadorAlarma>().sistema = this;
                var t = Utiles.Letrero(transform, "ALARMA\n[E]", p + new Vector3(0f, 0.42f, 0.05f), 1.3f, Color.red);
                t.name = "Rotulo_Alarma";
            }
            Simulacro.Mensaje("Busca el pulsador de alarma (caja roja) o explora. Algo huele a quemado...");
        }

        void Update()
        {
            if (Simulacro.Fase == FaseSimulacro.Normal && Time.time - listo > alarmaAutomatica) Simulacro.ActivarAlarma();
        }

        public void Pulsar()
        {
            if (Simulacro.Fase != FaseSimulacro.Normal) return;
            ActivadaPorElJugador = true;
            Simulacro.ActivarAlarma();
        }

        void Sonar()
        {
            sirena.Play();
            Simulacro.Mensaje("¡INCENDIO! Evacúa, rescata a los heridos y ve al punto de encuentro.");
        }
    }

    public class PulsadorAlarma : MonoBehaviour, IInteractuable
    {
        public SistemaAlarma sistema;
        public string Indicacion => Simulacro.Fase == FaseSimulacro.Normal ? "E: activar la alarma" : "La alarma ya está sonando";
        public void Interactuar() => sistema.Pulsar();
    }
}
