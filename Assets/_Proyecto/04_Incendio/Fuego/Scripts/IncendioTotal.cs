using System.Collections.Generic;
using Proyecto.Compartido;
using Proyecto.Personajes.Jugador;
using UnityEngine;

namespace Proyecto.Incendio
{
    /// <summary>
    /// [REQ 4.2] Si nadie lo detiene, a los 4 minutos el incendio se descontrola: los focos crecen de forma
    /// exponencial desde el laboratorio de origen y a los 5 minutos y medio todo el edificio está en llamas.
    /// Se evita (o se detiene) llamando a los bomberos.
    /// </summary>
    public class IncendioTotal : MonoBehaviour
    {
        [SerializeField] float segundosInicio = 240f;
        [SerializeField] float segundosTotal = 328f;     // un poco antes de que termine el simulacro
        [SerializeField] float aceleracion = 6f;         // cuánto más rápido crece al final que al principio
        [SerializeField] float pasoX = 7f;               // separación entre focos
        [SerializeField] Vector3 origen = new Vector3(9.2f, 14.4f, -5f);
        [SerializeField] float fachadaZ = 8.3f;          // llamas visibles desde fuera
        [SerializeField] float alturaAzotea = 18.4f;
        public Material fuego, humo;

        List<Vector3> puntos, fachada;
        int enFachada;
        SaludJugador salud;
        GestorHumo humos;
        bool avisado;

        public int Encendidos { get; private set; }
        public int Total => puntos == null ? 0 : puntos.Count;

        void Update()
        {
            if (Simulacro.Fase != FaseSimulacro.Emergencia || Simulacro.BomberosLlamados) return;
            float t = Simulacro.TiempoEmergencia;
            if (t < segundosInicio) return;
            if (!avisado)
            {
                avisado = true;
                salud = FindAnyObjectByType<SaludJugador>();
                humos = GetComponent<GestorHumo>();
                Preparar();
                Simulacro.Alerta("EL INCENDIO SE DESCONTROLA\nEn un minuto y medio arderá todo el edificio");
            }

            // Cantidad exponencial: (e^(k·x) - 1) / (e^k - 1), con x de 0 a 1
            float x = Mathf.Clamp01((t - segundosInicio) / (segundosTotal - segundosInicio));
            int quiero = Mathf.CeilToInt(puntos.Count * (Mathf.Exp(aceleracion * x) - 1f) / (Mathf.Exp(aceleracion) - 1f));
            // Como mucho 6 por fotograma, para que no haya tirones
            for (int n = 0; n < 6 && Encendidos < quiero; n++) Encender(puntos[Encendidos]);

            // Las llamas que se ven desde fuera siguen la misma curva
            int afuera = Mathf.CeilToInt(fachada.Count * (float)Encendidos / Mathf.Max(1, puntos.Count));
            for (int n = 0; n < 6 && enFachada < afuera; n++) Llamarada(fachada[enFachada++]);
        }

        void Preparar()
        {
            puntos = new List<Vector3>();
            for (int piso = 0; piso < 5; piso++)
                for (float px = -35f; px <= 28f; px += pasoX)
                    foreach (var pz in new[] { -4.8f, 0f, 4.8f })
                    {
                        // Solo dentro del edificio: con suelo debajo y techo encima
                        var p = new Vector3(px, piso * 3.6f, pz);
                        var alto = p + Vector3.up * 1.2f;
                        if (Physics.Raycast(alto, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore)
                            && Physics.Raycast(alto, Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore))
                            puntos.Add(p);
                    }
            puntos.Sort((a, b) => (a - origen).sqrMagnitude.CompareTo((b - origen).sqrMagnitude));

            // Ventanas de las dos fachadas (pisos 1 a 4) y la azotea
            fachada = new List<Vector3>();
            for (float px = -36f; px <= 28f; px += 4f)
            {
                for (int piso = 1; piso < 5; piso++)
                {
                    fachada.Add(new Vector3(px, piso * 3.6f + 0.9f, -fachadaZ));
                    // La torre de la escalera sobresale 2 m en este lado
                    bool torre = px > -27f && px < -19f;
                    fachada.Add(new Vector3(px == -28f ? -29f : px, piso * 3.6f + 0.9f, torre ? fachadaZ + 2f : fachadaZ));
                }
                fachada.Add(new Vector3(px, alturaAzotea, -4f));
                fachada.Add(new Vector3(px, alturaAzotea, 4f));
            }
            fachada.Sort((a, b) => (a - origen).sqrMagnitude.CompareTo((b - origen).sqrMagnitude));
        }

        // Solo partículas (sin daño ni luz): es lo que se ve desde el patio
        void Llamarada(Vector3 p)
        {
            var ps = Utiles.Particulas(transform, "Llamarada", fuego, new Color(1f, 0.38f, 0.03f), 1.1f, 1.8f, 2.6f, 14f, 20);
            ps.transform.position = p;
            var forma = ps.shape;
            forma.radius = 1.1f;
        }

        void Encender(Vector3 p)
        {
            var go = new GameObject("FuegoTotal");
            go.transform.SetParent(transform);
            go.transform.position = p;
            go.AddComponent<Fuego>().Iniciar(true, 0.05f, fuego, humo, salud, 2.4f, true, Encendidos % 8 == 0);
            humos.LlenarPiso(Mathf.RoundToInt(p.y / 3.6f));
            Encendidos++;
        }
    }
}
