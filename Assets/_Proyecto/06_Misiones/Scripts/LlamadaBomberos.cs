using Proyecto.Compartido;
using UnityEngine;

namespace Proyecto.Misiones
{
    /// <summary>
    /// [REQ 3] Misión extra: llamar a los bomberos desde una computadora de la biblioteca (planta baja).
    /// </summary>
    public class LlamadaBomberos : MonoBehaviour
    {
        [SerializeField] Vector3[] computadoras = { new Vector3(-8.67f, 0.75f, 0.2f), new Vector3(-8.67f, 0.75f, 4.5f) };

        void Awake() => Simulacro.AlListo += Crear;

        void Crear()
        {
            foreach (var p in computadoras)
            {
                // Zona para apuntar sobre la PC del modelo (la PC no trae colisionador)
                var go = new GameObject("TelefonoBomberos");
                go.transform.SetParent(transform);
                go.transform.position = p + Vector3.up * 0.3f;
                go.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.6f, 0.8f);
                var telefono = go.AddComponent<TelefonoBomberos>();
                var t = Utiles.Letrero(go.transform, "BOMBEROS [E]", Vector3.up * 0.55f, 1.3f, new Color(1f, 0.3f, 0.2f));
                telefono.letrero = t.transform;
            }
        }
    }

    public class TelefonoBomberos : MonoBehaviour, IInteractuable
    {
        public Transform letrero;

        // El letrero gira para leerse desde cualquier lado del escritorio
        void LateUpdate()
        {
            var cam = Camera.main;
            if (letrero == null || cam == null) return;
            var d = letrero.position - cam.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) letrero.rotation = Quaternion.LookRotation(d);
        }

        public string Indicacion => Simulacro.BomberosLlamados ? "Los bomberos ya vienen en camino"
            : Simulacro.Fase == FaseSimulacro.Emergencia ? "E: llamar a los bomberos" : "Computadora de la biblioteca";

        public void Interactuar() => Simulacro.LlamarBomberos();
    }
}
