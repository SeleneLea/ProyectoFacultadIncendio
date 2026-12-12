using Proyecto.Personajes.Jugador;
using UnityEngine;
using Proyecto.Compartido;

namespace Proyecto.Incendio
{
    /// <summary>
    /// [REQ 4.1 / 4.2] Un foco de fuego. Crece con el tiempo. Mientras es pequeño se apaga con el extintor;
    /// cuando es grande ya no se puede apagar y obliga a evacuar.
    /// </summary>
    public class Fuego : MonoBehaviour
    {
        public const float TamGrande = 1.6f;
        public float Tam { get; private set; } = 0.6f;
        public bool Grande => Tam >= TamGrande;

        /// <summary>Focos encendidos; GestorHumo los usa para el humo que rodea a los grandes.</summary>
        public static readonly System.Collections.Generic.List<Fuego> Todos = new System.Collections.Generic.List<Fuego>();

        void OnEnable() => Todos.Add(this);
        void OnDisable() => Todos.Remove(this);

        float maximo, crecimiento, danoPorSegundo = 18f;
        Material materialHumo;
        bool conNube;
        ParticleSystem llamas, humo;
        Light luz;
        SphereCollider zona;
        SaludJugador salud;

        public void Iniciar(bool grande, float velocidadCrecimiento, Material matFuego, Material matHumo, SaludJugador s, float tamMaximo = 2.2f, bool ligero = false, bool conLuz = true)
        {
            salud = s;
            materialHumo = matHumo;
            conNube = !ligero;
            Tam = grande ? TamGrande + 0.2f : 0.6f;
            maximo = tamMaximo;
            crecimiento = velocidadCrecimiento;
            llamas = Utiles.Particulas(transform, "Llamas", matFuego, new Color(1f, 0.32f, 0.02f), 0.75f, 1.5f, 0.55f, ligero ? 14f : 55f, ligero ? 18 : 60);
            // Los focos "ligeros" del incendio total no llevan núcleo ni humo propio, para no bajar los FPS
            if (!ligero)
            {
            var centro = Utiles.Particulas(llamas.transform, "Nucleo", matFuego, new Color(1f, 0.85f, 0.15f), 0.5f, 1.1f, 0.3f, 35f, 30);
            centro.transform.localRotation = Quaternion.identity;
            var modo = centro.main; modo.scalingMode = ParticleSystemScalingMode.Hierarchy;
            humo = Utiles.Particulas(transform, "HumoFuego", matHumo, new Color(0.18f, 0.18f, 0.18f, 0.5f), 2.5f, 0.7f, 1.1f, 5f, 16);
            }
            if (conLuz)
            {
            var go = new GameObject("Resplandor");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.8f;
            luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.5f, 0.15f);
            luz.range = 6f;
            luz.shadows = LightShadows.None;
            }
            // Trigger: el raycast del extintor lo detecta, pero no bloquea el paso
            zona = gameObject.AddComponent<SphereCollider>();
            zona.isTrigger = true;
            Aplicar();
        }

        /// <summary>El extintor reduce el fuego. Devuelve false si ya es demasiado grande.</summary>
        public bool Rociar(float cantidad)
        {
            if (Grande) return false;
            Tam -= cantidad;
            if (Tam <= 0.15f)
            {
                Simulacro.Mensaje("¡Fuego apagado!");
                PropagacionFuego.Apagados++;
                Destroy(gameObject);
            }
            else Aplicar();
            return true;
        }

        void Update()
        {
            if (Simulacro.Fase != FaseSimulacro.Emergencia) return;
            if (Tam < maximo)
            {
                Tam = Mathf.Min(maximo, Tam + crecimiento * Time.deltaTime);
                Aplicar();
            }
            if (conNube && Grande) Nube();
            if (luz != null) luz.intensity = 0.8f + Mathf.PerlinNoise(Time.time * 8f, transform.position.x) * 1.2f;

            var d = salud.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 1.8f && new Vector2(d.x, d.z).magnitude < 0.45f * Tam + 0.2f)
                salud.Quemar(danoPorSegundo * Time.deltaTime);
        }

        /// <summary>[REQ 4.2] Un fuego grande se rodea de humo: más espeso cuanto más cerca.</summary>
        void Nube()
        {
            conNube = false;
            Capa("HumoAlrededor", new Vector3(7f, 1.2f, 3.2f), 2.2f, 0.24f, 13f);
            Capa("HumoDenso", new Vector3(3f, 1.6f, 2.2f), 1.7f, 0.42f, 14f);
        }

        void Capa(string nombre, Vector3 volumen, float tam, float opacidad, float porSegundo)
        {
            var ps = Utiles.Particulas(transform, nombre, materialHumo, new Color(0.27f, 0.27f, 0.28f, opacidad), 5f, 0.08f, tam, porSegundo, 80);
            ps.transform.position = transform.position + Vector3.up * 1.5f;
            ps.transform.rotation = Quaternion.identity;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Box;
            forma.scale = volumen;
        }

        void Aplicar()
        {
            llamas.transform.localScale = Vector3.one * Tam;
            var m = llamas.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            if (humo != null)
            {
                humo.transform.localScale = Vector3.one * Tam;
                var h = humo.main; h.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            zona.radius = 0.4f * Tam;
            zona.center = Vector3.up * 0.4f * Tam;
        }
    }
}
