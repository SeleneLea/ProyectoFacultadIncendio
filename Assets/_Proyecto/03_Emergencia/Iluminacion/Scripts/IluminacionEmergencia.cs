using System.Collections.Generic;
using Proyecto.Compartido;
using UnityEngine;
using UnityEngine.Rendering;

namespace Proyecto.Emergencia
{
    /// <summary>
    /// [REQ 4.4] Al empezar la emergencia se cortan las luces normales y quedan solo las de emergencia.
    /// </summary>
    public class IluminacionEmergencia : MonoBehaviour
    {
        [SerializeField] float[] posicionesX = { -26f, -12f, 3f, 18f };
        [SerializeField] float solEnEmergencia = 0.6f;
        [SerializeField] Color ambienteEmergencia = new Color(0.2f, 0.17f, 0.17f);
        public Material lamparaNormal, lamparaEmergencia, lamparaApagada;

        readonly List<Renderer> lamparas = new List<Renderer>();
        readonly List<Light> emergencia = new List<Light>();

        void Awake()
        {
            Simulacro.AlListo += Crear;
            Simulacro.AlAlarma += Cortar;
        }

        void Crear()
        {
            for (int piso = 0; piso < 5; piso++)
                foreach (var x in posicionesX)
                {
                    float y = piso * 3.6f + 3.22f;
                    var l = Utiles.Pieza(PrimitiveType.Cube, transform, new Vector3(x, y, 0f), new Vector3(1.2f, 0.06f, 0.3f), lamparaNormal);
                    lamparas.Add(l.GetComponent<Renderer>());
                    CrearLuz(new Vector3(x, y - 0.35f, 0f));
                }
            // Escalera: una luz por piso para que no quede a oscuras
            for (int piso = 0; piso < 5; piso++) CrearLuz(new Vector3(-23.8f, piso * 3.6f + 2.4f, 4.6f));
        }

        void CrearLuz(Vector3 posicion)
        {
            var go = new GameObject("LuzEmergencia");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = posicion;
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.6f, 0.45f);
            luz.range = 9f;
            luz.intensity = 2f;
            luz.shadows = LightShadows.None;    // optimización
            luz.enabled = false;
            emergencia.Add(luz);
        }

        void Cortar()
        {
            // Luces normales del edificio (ascensores y sol)
            foreach (var luz in FindObjectsByType<Light>())
            {
                if (emergencia.Contains(luz)) continue;
                if (luz.type == LightType.Directional) luz.intensity = solEnEmergencia;
                else if (luz.GetComponentInParent<Proyecto.Incendio.Fuego>() == null) luz.enabled = false;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambienteEmergencia;
            RenderSettings.reflectionIntensity = 0.3f;
            foreach (var l in lamparas) l.sharedMaterial = lamparaApagada;
            for (int i = 0; i < emergencia.Count; i++)
            {
                emergencia[i].enabled = true;
                if (i % 2 == 0 && i < lamparas.Count) lamparas[i].sharedMaterial = lamparaEmergencia;
            }
        }
    }
}
