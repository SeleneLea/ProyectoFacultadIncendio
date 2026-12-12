using Proyecto.Compartido;
using UnityEngine;

namespace Proyecto.Personajes.Jugador
{
    /// <summary>
    /// [REQ 1] Tercera vía de salida: saltar desde el balcón (terraza del piso 1). Quita algo de vida.
    /// Es una zona invisible a lo largo de cada baranda: se puede saltar desde cualquier punto.
    /// </summary>
    public class SaltoBalcon : MonoBehaviour, IInteractuable
    {
        public Vector3 haciaAfuera;

        public string Indicacion => "E: saltar a planta baja (te lastimarás)";

        public void Interactuar()
        {
            var jugador = FindAnyObjectByType<ControladorJugador>();
            var control = jugador.GetComponent<CharacterController>();
            control.enabled = false;
            // Pasa por encima de la baranda desde donde esté parado; la gravedad hace el resto
            var p = jugador.transform.position;
            float hasta = Vector3.Dot(transform.position - p, haciaAfuera) + 0.9f;
            jugador.transform.position = p + haciaAfuera * hasta + Vector3.up * 1.25f;
            control.enabled = true;
        }
    }
}
