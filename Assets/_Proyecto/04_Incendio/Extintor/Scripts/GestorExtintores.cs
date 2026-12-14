using Proyecto.Compartido;
using UnityEngine;

namespace Proyecto.Incendio
{
    /// <summary>[REQ 4.1] Coloca los extintores en las paredes.</summary>
    public class GestorExtintores : MonoBehaviour
    {
        // x, altura del piso y z: el extintor queda pegado a la pared (pasillo: z = ±1.28)
        [SerializeField] Vector3[] posiciones =
        {
            new Vector3(-28.8f, 0.3f, 1.58f),     // hall planta baja (un poco más arriba)
            new Vector3(-18.2f, 3.6f, -1.28f),    // piso 1, al principio del pasillo
            new Vector3(-18.2f, 7.2f, -1.28f),    // piso 2
            new Vector3(-18.2f, 10.8f, -1.28f),   // piso 3
            new Vector3(-18.2f, 14.4f, -1.28f),   // piso 4
        };
        public Material rojo, negro, chorro;

        void Awake() => Simulacro.AlListo += Crear;

        void Crear()
        {
            foreach (var p in posiciones)
            {
                // Placa de soporte en la pared
                Utiles.Pieza(PrimitiveType.Cube, transform, p + new Vector3(0f, 0.82f, Mathf.Sign(p.z) * 0.11f), new Vector3(0.36f, 0.85f, 0.02f), negro);
                var raiz = new GameObject("Extintor");
                raiz.transform.SetParent(transform, false);
                raiz.transform.localPosition = p + Vector3.up * 0.75f;
                Utiles.Pieza(PrimitiveType.Cylinder, raiz.transform, Vector3.zero, new Vector3(0.22f, 0.3f, 0.22f), rojo);
                Utiles.Pieza(PrimitiveType.Cube, raiz.transform, new Vector3(0f, 0.36f, 0.04f), new Vector3(0.08f, 0.12f, 0.16f), negro);
                var col = raiz.AddComponent<BoxCollider>();
                col.size = new Vector3(0.3f, 0.8f, 0.3f);
                raiz.AddComponent<Extintor>().Preparar(chorro);
            }
        }
    }
}
