using Proyecto.Compartido;
using Proyecto.Edificio;
using Proyecto.Personajes;
using Proyecto.Personajes.Jugador;
using UnityEngine;

namespace Proyecto.Incendio
{
    /// <summary>
    /// [REQ 4.2 / 4.3] Si la emergencia dura demasiado, el fuego llega al ascensor en un piso al azar
    /// y queda fuera de servicio.
    /// </summary>
    public class AveriaAscensor : MonoBehaviour
    {
        [SerializeField] float segundos = 180f;                                  // tras la alarma
        [SerializeField] Vector3 frenteAscensor = new Vector3(-24f, 0f, -2f);   // en planta baja
        public Material fuego, humo;
        bool averiado;

        void Update()
        {
            if (averiado || Simulacro.Fase != FaseSimulacro.Emergencia || Simulacro.TiempoEmergencia < segundos) return;
            averiado = true;

            var salud = FindAnyObjectByType<SaludJugador>();
            // Cualquier piso menos el del jugador, para que no le aparezca encima
            int suyo = GestorPersonas.Piso(salud.transform.position.y);
            int piso = (suyo + Random.Range(1, 5)) % 5;

            var go = new GameObject("FuegoAscensor");
            go.transform.SetParent(transform);
            go.transform.position = frenteAscensor + Vector3.up * (piso * 3.6f);
            go.AddComponent<Fuego>().Iniciar(true, 0f, fuego, humo, salud, 1.8f);

            foreach (var a in FindObjectsByType<Ascensor>()) a.DejarFueraDeServicio();
            Simulacro.Alerta("EL FUEGO ALCANZÓ EL ASCENSOR (" + (piso == 0 ? "planta baja" : "piso " + piso) + ")\nAscensor fuera de servicio");
        }
    }
}
