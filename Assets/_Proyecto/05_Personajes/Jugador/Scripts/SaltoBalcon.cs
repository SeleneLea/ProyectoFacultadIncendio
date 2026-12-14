using System.Collections.Generic;
using UnityEngine;

namespace Proyecto.Personajes.Jugador
{
    /// <summary>
    /// [REQ 1] Tercera vía de salida: saltar desde el balcón (terraza del piso 1). Quita algo de vida.
    /// Es una zona invisible a lo largo de cada baranda: estando cerca, se salta con Espacio sin apuntar.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class SaltoBalcon : MonoBehaviour
    {
        const float Alcance = 1.1f;        // distancia máxima a la baranda

        public Vector3 haciaAfuera;

        static readonly List<SaltoBalcon> todos = new List<SaltoBalcon>();
        void OnEnable() => todos.Add(this);
        void OnDisable() => todos.Remove(this);

        /// <summary>La baranda que el jugador tiene enfrente o al costado (null si no está junto a ninguna).</summary>
        public static SaltoBalcon AlAlcance(Vector3 pies)
        {
            var punto = pies + Vector3.up * 0.5f;
            foreach (var s in todos)
            {
                var d = s.GetComponent<BoxCollider>().ClosestPoint(punto) - punto;
                if (Mathf.Abs(d.y) > 0.6f) continue;                        // otro piso
                d.y = 0f;
                float alFrente = Vector3.Dot(d, s.haciaAfuera);
                float alCostado = (d - s.haciaAfuera * alFrente).magnitude;  // evita saltar a través de una pared
                if (alFrente > 0f && alFrente < Alcance && alCostado < 0.2f) return s;
            }
            return null;
        }

        public void Saltar(ControladorJugador jugador)
        {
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
