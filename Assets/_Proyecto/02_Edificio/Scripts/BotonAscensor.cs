using Proyecto.Compartido;
using UnityEngine;

namespace Proyecto.Edificio
{
    /// <summary>Botón de llamada (en el pasillo) o de destino (dentro de la cabina).</summary>
    public class BotonAscensor : MonoBehaviour, IInteractuable
    {
        public int cabina, piso;
        public bool deLlamada;

        public string Indicacion => Averiado ? "Ascensor fuera de servicio" : deLlamada ? "E: llamar al ascensor" : "E: ir a " + (piso == 0 ? "planta baja" : "piso " + piso);

        bool Averiado
        {
            get
            {
                foreach (var a in FindObjectsByType<Ascensor>())
                    if (a.cabina == cabina) return a.FueraDeServicio;
                return false;
            }
        }

        public void Interactuar()
        {
            foreach (var a in FindObjectsByType<Ascensor>())
                if (a.cabina == cabina) a.Pedir(piso);
        }
    }
}
