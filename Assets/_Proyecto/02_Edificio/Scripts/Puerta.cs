using System.Collections.Generic;
using Proyecto.Compartido;
using UnityEngine;

namespace Proyecto.Edificio
{
    /// <summary>
    /// [REQ 4.2] Puertas que el jugador puede cerrar y abrir (clic o E). Una puerta cerrada impide que el humo de
    /// un aula pase al pasillo (ver GestorHumo). Las personas que necesitan cruzarla la abren solas.
    /// Se instalan al iniciar en todas las puertas que el modelo trae abiertas; no hace falta tocar la escena.
    /// </summary>
    public class Puerta : MonoBehaviour, IInteractuable
    {
        public static readonly List<Puerta> Todas = new List<Puerta>();
        const float GradosPorSegundo = 240f;

        public bool Cerrada { get; private set; }
        public float Ancho { get; private set; }

        readonly List<Transform> hojas = new List<Transform>();
        readonly List<Quaternion> abiertas = new List<Quaternion>();

        public string Indicacion => Cerrada ? "Clic o E: abrir la puerta" : "Clic o E: cerrar la puerta";

        public static void Instalar()
        {
            foreach (var t in FindObjectsByType<Transform>())
            {
                if (!t.name.StartsWith("Puerta")) continue;
                foreach (Transform h in t)
                    if (h.name.StartsWith("Hoja") && Quaternion.Angle(h.localRotation, Quaternion.identity) > 45f)
                    {
                        var puerta = t.gameObject.AddComponent<Puerta>();
                        if (DeOficinas(t.position)) puerta.CerrarDeInicio();
                        break;
                    }
            }
        }

        // [REQ 3] Área administrativa del piso 3 (oeste): sus puertas empiezan cerradas y el jugador debe abrirlas
        static bool DeOficinas(Vector3 p) => Mathf.Abs(p.y - 10.8f) < 0.5f && p.x > -38f && p.x < -27f;

        void CerrarDeInicio()
        {
            Cerrada = true;
            foreach (var h in hojas) h.localRotation = Quaternion.identity;
        }

        public static Puerta Buscar(string nombre) => Todas.Find(p => p.name == nombre);

        void Awake()
        {
            foreach (Transform h in transform)
                if (h.name.StartsWith("Hoja")) { hojas.Add(h); abiertas.Add(h.localRotation); }
            var marco = transform.Find("MarcoDer");
            Ancho = marco != null ? Mathf.Abs(marco.localPosition.x) * 2f : 1.2f;
            Todas.Add(this);
        }

        void OnDestroy() => Todas.Remove(this);

        public void Interactuar()
        {
            if (!Cerrada)
            {
                var camara = Camera.main;
                if (camara != null && EnElVano(camara.transform.position - Vector3.up * 1.5f, 0.45f))
                {
                    Simulacro.Mensaje("Sal del marco de la puerta para cerrarla.");
                    return;
                }
            }
            Cerrada = !Cerrada;
        }

        public void Abrir() => Cerrada = false;

        /// <summary>Si una posición (a la altura de los pies) está junto al hueco de la puerta.</summary>
        public bool EnElVano(Vector3 pies, float distancia)
        {
            var l = transform.InverseTransformPoint(pies);
            return Mathf.Abs(l.x) < Ancho / 2f && Mathf.Abs(l.z) < distancia && Mathf.Abs(l.y) < 0.9f;
        }

        void Update()
        {
            for (int i = 0; i < hojas.Count; i++)
                hojas[i].localRotation = Quaternion.RotateTowards(hojas[i].localRotation,
                    Cerrada ? Quaternion.identity : abiertas[i], GradosPorSegundo * Time.deltaTime);
        }
    }
}
