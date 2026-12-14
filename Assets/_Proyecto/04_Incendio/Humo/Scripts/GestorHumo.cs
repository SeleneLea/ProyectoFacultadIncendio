using System.Collections.Generic;
using Proyecto.Compartido;
using Proyecto.Edificio;
using Proyecto.Personajes.Jugador;
using UnityEngine;

namespace Proyecto.Incendio
{
    /// <summary>
    /// [REQ 4.2] Humo por piso y por aula. Quita más vida de pie que agachado. El humo de un aula incendiada
    /// pasa al pasillo solo si su puerta está abierta: cerrarla reduce el humo (y el daño) del pasillo.
    /// </summary>
    public class GestorHumo : MonoBehaviour
    {
        [SerializeField] float danoDePie = 4f;            // vida por segundo con humo al máximo
        [SerializeField] float danoAgachado = 1f;
        [SerializeField] float humoDeFocoEnPasillo = 0.45f;   // densidad que alcanza el pasillo por su propio fuego
        [SerializeField] float humoDeAulasAbiertas = 0.55f;   // lo que suman las aulas incendiadas con la puerta abierta
        [SerializeField] float alcanceHumoFuego = 7f;       // hasta dónde llega el humo que rodea a un fuego grande
        [SerializeField] float segundosHastaDenso = 45f;
        [SerializeField] float segundosEnDisiparse = 20f;
        [SerializeField] float desdeX = -18f, hastaX = 24f, mediaAnchura = 1.4f;
        public Material material;

        class Zona { public int piso; public bool focoPasillo; public float densidad; public ParticleSystem ps; }
        class Aula { public int piso; public float x, lado, densidad; public Fuego fuego; public Puerta puerta; public bool avisada; public ParticleSystem ps; }
        readonly List<Zona> zonas = new List<Zona>();
        readonly List<Aula> aulas = new List<Aula>();
        SaludJugador salud;

        /// <summary>Densidad del humo que rodea la cabeza del jugador (0 a 1); la usa el HUD.</summary>
        public float DensidadEnJugador { get; private set; }

        /// <summary>Hay un fuego en el pasillo (o hall) de este piso.</summary>
        public void LlenarPiso(int piso) => Pasillo(piso).focoPasillo = true;

        /// <summary>Hay un fuego dentro de un aula. lado: -1 si está en z negativa, 1 si en z positiva.</summary>
        public void LlenarAula(int piso, float x, float lado, Fuego fuego, Puerta puerta)
        {
            Pasillo(piso);
            var ps = Nube("Humo_Aula_P" + piso + "_" + x, new Vector3(x, piso * 3.6f + 2.2f, lado * 4.7f), new Vector3(9.5f, 0.8f, 5f));
            aulas.Add(new Aula { piso = piso, x = x, lado = lado, fuego = fuego, puerta = puerta, ps = ps });
        }

        Zona Pasillo(int piso)
        {
            var z = zonas.Find(o => o.piso == piso);
            if (z != null) return z;
            float xa = DesdeX(piso), xb = HastaX(piso);
            var ps = Nube("Humo_P" + piso, new Vector3((xa + xb) / 2f, piso * 3.6f + 2.2f, 0f), new Vector3(xb - xa, 0.8f, mediaAnchura * 1.6f));
            z = new Zona { piso = piso, ps = ps };
            zonas.Add(z);
            return z;
        }

        // En planta baja el humo queda en el hall
        float DesdeX(int piso) => piso == 0 ? -30f : desdeX;
        float HastaX(int piso) => piso == 0 ? -20f : hastaX;

        ParticleSystem Nube(string nombre, Vector3 centro, Vector3 tamano)
        {
            var ps = Utiles.Particulas(transform, nombre, material, new Color(0.35f, 0.35f, 0.36f, 0.28f), 7f, 0.05f, 2.4f, 0f, 90);
            ps.transform.position = centro;
            ps.transform.rotation = Quaternion.identity;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Box;
            forma.scale = tamano;
            return ps;
        }

        void Update()
        {
            if (Simulacro.Fase != FaseSimulacro.Emergencia) { DensidadEnJugador = 0f; return; }
            if (salud == null) salud = FindAnyObjectByType<SaludJugador>();
            var p = salud.transform.position;
            DensidadEnJugador = 0f;

            foreach (var a in aulas)
            {
                bool ardiendo = a.fuego != null;
                bool cerrada = a.puerta != null && a.puerta.Cerrada;
                // Cerrada, el aula se llena antes porque el humo no escapa
                Mover(ref a.densidad, ardiendo ? 1f : 0f, ardiendo && cerrada ? 15f : 25f);
                Emitir(a.ps, a.densidad);
                if (ardiendo && cerrada && !a.avisada)
                {
                    a.avisada = true;
                    Simulacro.Mensaje("Puerta cerrada: el humo de esa aula ya no pasa al pasillo.");
                }
                if (EnPiso(p, a.piso) && Mathf.Abs(p.x - a.x) < 5.4f && p.z * a.lado > 1.6f && Mathf.Abs(p.z) < 7.8f)
                    DensidadEnJugador = Mathf.Max(DensidadEnJugador, a.densidad);
            }

            foreach (var z in zonas)
            {
                float deAulas = 0f;
                foreach (var a in aulas)
                    if (a.piso == z.piso && (a.puerta == null || !a.puerta.Cerrada)) deAulas += a.densidad;
                float meta = (z.focoPasillo ? (z.piso == 0 ? 0.8f : humoDeFocoEnPasillo) : 0f) + humoDeAulasAbiertas * Mathf.Min(1f, deAulas);
                meta = Mathf.Min(1f, meta);
                Mover(ref z.densidad, meta, meta > z.densidad ? segundosHastaDenso : segundosEnDisiparse);
                Emitir(z.ps, z.densidad);

                bool dentro = EnPiso(p, z.piso) && p.x > DesdeX(z.piso) && p.x < HastaX(z.piso) && Mathf.Abs(p.z) < (z.piso == 0 ? 5f : mediaAnchura + 0.2f);
                if (dentro) DensidadEnJugador = Mathf.Max(DensidadEnJugador, z.densidad);
            }
            // Humo alrededor de los fuegos grandes: cuanto más cerca, más denso
            foreach (var f in Fuego.Todos)
            {
                if (!f.Grande) continue;
                var d = p - f.transform.position;
                if (d.y < -0.5f || d.y > 2.5f) continue;
                if (SeparadoPorPuerta(f, p)) continue;
                float cerca = Mathf.Clamp01((alcanceHumoFuego - new Vector2(d.x, d.z).magnitude) / (alcanceHumoFuego - 1f));
                DensidadEnJugador = Mathf.Max(DensidadEnJugador, cerca);
            }
            salud.DanarPorHumo((salud.Agachado ? danoAgachado : danoDePie) * DensidadEnJugador * Time.deltaTime);
        }

        // El humo de un aula con la puerta cerrada no alcanza a quien está fuera de ella
        bool SeparadoPorPuerta(Fuego f, Vector3 p)
        {
            foreach (var a in aulas)
                if (a.fuego == f) return a.puerta != null && a.puerta.Cerrada && p.z * a.lado <= 1.6f;
            return false;
        }

        static bool EnPiso(Vector3 p, int piso) => p.y > piso * 3.6f - 0.5f && p.y < piso * 3.6f + 2.5f;

        static void Mover(ref float valor, float meta, float segundos) =>
            valor = Mathf.MoveTowards(valor, meta, Time.deltaTime / segundos);

        static void Emitir(ParticleSystem ps, float densidad)
        {
            var emision = ps.emission;
            emision.rateOverTime = densidad < 0.02f ? 0f : 1f + densidad * 11f;
        }
    }
}
