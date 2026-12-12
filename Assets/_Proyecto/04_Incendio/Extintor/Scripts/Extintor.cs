using Proyecto.Compartido;
using Proyecto.Personajes.Jugador;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Proyecto.Incendio
{
    /// <summary>
    /// [REQ 4.1] Extintor: se recoge con E y se usa manteniendo clic izquierdo (raycast + partículas).
    /// </summary>
    public class Extintor : MonoBehaviour, IInteractuable
    {
        public float carga = 6f;                 // segundos de uso
        [SerializeField] float alcance = 4.5f;
        [SerializeField] float potencia = 0.7f;  // tamaño de fuego que quita por segundo

        public static Extintor EnMano { get; private set; }
        Camera camara;
        ParticleSystem chorro;
        float contraGrande;                      // segundos rociando un fuego que ya no se puede apagar
        [SerializeField] float segundosParaRendirse = 2.5f;

        public string Indicacion => "E: tomar el extintor (clic para usar)";

        public void Preparar(Material particula)
        {
            chorro = Utiles.Particulas(transform, "Chorro", particula, new Color(0.95f, 0.97f, 1f, 0.7f), 0.5f, 8f, 0.45f, 70f, 45);
            chorro.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void Interactuar()
        {
            if (EnMano != null) { Simulacro.Mensaje("Ya llevas un extintor."); return; }
            EnMano = this;
            camara = FindAnyObjectByType<ControladorJugador>().GetComponentInChildren<Camera>();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            transform.SetParent(camara.transform, false);
            transform.localPosition = new Vector3(0.28f, -0.42f, 0.55f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.55f;
            chorro.transform.localPosition = new Vector3(0f, 0.45f, 0.2f);
            chorro.transform.localRotation = Quaternion.identity;
            Simulacro.Mensaje("Extintor: mantén clic izquierdo apuntando a la base del fuego.");
        }

        void Update()
        {
            if (EnMano != this) return;
            var raton = Mouse.current;
            bool usando = raton != null && raton.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked
                          && !ControladorJugador.ApuntaPuerta
                          && carga > 0f && Simulacro.Fase != FaseSimulacro.Terminado;
            if (usando && !chorro.isEmitting) chorro.Play();
            else if (!usando && chorro.isEmitting) chorro.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var ray = new Ray(camara.transform.position, camara.transform.forward);
            var fuego = Apuntado(ray);
            if (!usando) { contraGrande = 0f; return; }

            carga -= Time.deltaTime;
            if (fuego != null) fuego.Rociar(potencia * Time.deltaTime);
            // Tras un par de segundos sin efecto, el avatar se da cuenta de que no podrá apagarlo
            contraGrande = fuego != null && fuego.Grande ? contraGrande + Time.deltaTime : 0f;
            if (contraGrande >= segundosParaRendirse)
            {
                contraGrande = 0f;
                Simulacro.Alerta("FUEGO DEMASIADO GRANDE\nSe recomienda evacuar");
            }
            if (carga <= 0f)
            {
                Simulacro.Alerta("EL EXTINTOR SE AGOTÓ\nBusca otro o evacúa");
                EnMano = null;
                Destroy(gameObject, 0.6f);
            }
        }

        /// <summary>Primer fuego en la línea de mira. Las paredes tapan; los muebles bajos no.</summary>
        Fuego Apuntado(Ray ray)
        {
            var golpes = Physics.SphereCastAll(ray, 0.45f, alcance, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(golpes, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var g in golpes)
            {
                if (g.collider.TryGetComponent<Fuego>(out var f)) return f;
                if (!g.collider.isTrigger && g.collider.bounds.size.y > 1.8f && !(g.collider is CharacterController)
                    && !(g.collider is CapsuleCollider)) return null;
            }
            return null;
        }

        void OnDestroy() { if (EnMano == this) EnMano = null; }
    }
}
