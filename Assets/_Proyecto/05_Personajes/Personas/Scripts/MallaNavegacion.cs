using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Proyecto.Personajes
{
    /// <summary>
    /// [REQ 2] NavMesh construida al iniciar con los colisionadores del edificio y el patio (tarda ~0,1 s).
    /// Así nunca queda desactualizada si se modifica el modelo.
    /// </summary>
    public static class MallaNavegacion
    {
        public const float RadioAgente = 0.25f, AlturaAgente = 1.7f, Escalon = 0.4f, Pendiente = 45f;
        static NavMeshData datos;
        static NavMeshDataInstance instancia;
        public static int TipoAgente { get; private set; }

        public static void Construir()
        {
            Quitar();
            var conf = NavMesh.CreateSettings();
            conf.agentRadius = RadioAgente;
            conf.agentHeight = AlturaAgente;
            conf.agentClimb = Escalon;
            conf.agentSlope = Pendiente;
            conf.overrideVoxelSize = true;
            conf.voxelSize = 0.1f;
            TipoAgente = conf.agentTypeID;

            var limites = new Bounds(new Vector3(-11f, 10f, 9f), new Vector3(126f, 26f, 78f));
            var fuentes = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(limites, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), fuentes);
            fuentes.RemoveAll(f => f.component is Collider c && (c.isTrigger || c is CharacterController));
            datos = NavMeshBuilder.BuildNavMeshData(conf, fuentes, limites, Vector3.zero, Quaternion.identity);
            instancia = NavMesh.AddNavMeshData(datos);
        }

        public static void Quitar()
        {
            if (datos == null) return;
            instancia.Remove();
            NavMesh.RemoveSettings(TipoAgente);
            datos = null;
        }

        /// <summary>Punto caminable más cercano, en el mismo piso.</summary>
        public static bool Buscar(Vector3 cerca, out Vector3 punto, float radio = 1.5f)
        {
            var filtro = new NavMeshQueryFilter { agentTypeID = TipoAgente, areaMask = NavMesh.AllAreas };
            if (NavMesh.SamplePosition(cerca + Vector3.up * 0.2f, out var h, radio, filtro) && Mathf.Abs(h.position.y - cerca.y) < 1.2f)
            {
                punto = h.position;
                return true;
            }
            punto = cerca;
            return false;
        }
    }
}
