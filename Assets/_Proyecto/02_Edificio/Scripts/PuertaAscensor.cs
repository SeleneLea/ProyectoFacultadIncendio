using TMPro;
using UnityEngine;

namespace Proyecto.Edificio
{
    /// <summary>Puertas corredizas del ascensor en un piso, con sus indicadores.</summary>
    public class PuertaAscensor : MonoBehaviour
    {
        public int cabina, piso;
        public Transform hojaIzquierda, hojaDerecha;
        public TMP_Text[] indicadores;
        public float recorrido = 0.5f;

        public void Abrir(float t)
        {
            Mover(hojaIzquierda, -1f, t);
            Mover(hojaDerecha, 1f, t);
        }

        void Mover(Transform hoja, float lado, float t)
        {
            if (hoja == null) return;
            var p = hoja.localPosition;
            p.x = lado * (0.25f + recorrido * t);
            hoja.localPosition = p;
        }

        public void Mostrar(string texto)
        {
            foreach (var i in indicadores)
                if (i != null) i.text = texto;
        }
    }
}
