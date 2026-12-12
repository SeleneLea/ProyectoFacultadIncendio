using Proyecto.Compartido;
using UnityEngine;
using UnityEngine.AI;

namespace Proyecto.Incendio
{
    /// <summary>
    /// [REQ 4.3] A los pocos segundos de la alarma un derrumbe bloquea la salida de emergencia del hall.
    /// Usa NavMeshObstacle con carve: las personas recalculan y salen por la puerta principal.
    /// </summary>
    public class RutaBloqueada : MonoBehaviour
    {
        [SerializeField] float segundos = 35f;
        [Header("Derrumbes: centro y tamaño de cada uno")]
        [SerializeField] Vector3[] centros = { new Vector3(-25.2f, 0f, -5.5f), new Vector3(-32.3f, 0f, -7.3f) };
        [SerializeField] Vector3[] tamanos = { new Vector3(10.4f, 2.6f, 0.9f), new Vector3(4.8f, 2.6f, 0.9f) };
        public Material escombro, humo, fuego;
        bool bloqueada;

        void Update()
        {
            if (bloqueada || Simulacro.Fase != FaseSimulacro.Emergencia || Simulacro.TiempoEmergencia < segundos) return;
            bloqueada = true;

            for (int i = 0; i < centros.Length; i++) Derrumbar(centros[i], tamanos[i]);

            Simulacro.Mensaje("¡DERRUMBE! La salida de emergencia quedó bloqueada. Usa la salida principal.");
            Simulacro.BloquearRuta();
        }

        void Derrumbar(Vector3 centro, Vector3 tamano)
        {
            var raiz = new GameObject("Derrumbe");
            raiz.transform.SetParent(transform, false);
            raiz.transform.position = centro;

            // Colisionador único: el jugador tampoco puede pasar
            var muro = raiz.AddComponent<BoxCollider>();
            muro.size = tamano;
            muro.center = Vector3.up * tamano.y / 2f;
            var obstaculo = raiz.AddComponent<NavMeshObstacle>();
            obstaculo.shape = NavMeshObstacleShape.Box;
            obstaculo.size = tamano;
            obstaculo.center = muro.center;
            obstaculo.carving = true;

            var azar = new System.Random(7);
            for (int i = 0; i < tamano.x * 3.3f; i++)
            {
                float x = (float)(azar.NextDouble() - 0.5) * tamano.x;
                float y = (float)azar.NextDouble() * 1.6f;
                var t = Utiles.Pieza(PrimitiveType.Cube, raiz.transform, new Vector3(x, y, (float)(azar.NextDouble() - 0.5) * 0.5f),
                    new Vector3(0.5f + (float)azar.NextDouble() * 0.9f, 0.25f + (float)azar.NextDouble() * 0.4f, 0.5f), escombro);
                t.transform.localRotation = Quaternion.Euler(azar.Next(-25, 25), azar.Next(0, 180), azar.Next(-25, 25));
            }
            var nube = Utiles.Particulas(raiz.transform, "Polvo", humo, new Color(0.25f, 0.23f, 0.2f, 0.6f), 3f, 0.5f, 1.8f, 8f, 30);
            nube.transform.localPosition = Vector3.up;
        }
    }
}
