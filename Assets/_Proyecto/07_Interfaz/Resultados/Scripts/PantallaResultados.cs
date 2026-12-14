using Proyecto.Compartido;
using Proyecto.Incendio;
using Proyecto.Misiones;
using Proyecto.Personajes.Jugador;
using Proyecto.Raiz;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Proyecto.Interfaz
{
    /// <summary>
    /// [REQ 3] Pantalla de resultados: tiempo, personas salvadas, misiones, éxito o fracaso y reinicio.
    /// </summary>
    public class PantallaResultados : MonoBehaviour
    {
        bool visible;

        void Awake() => Simulacro.AlTerminar += Mostrar;

        void Mostrar()
        {
            visible = true;
            var gestor = FindAnyObjectByType<GestorMisiones>();
            var jugador = FindAnyObjectByType<ControladorJugador>();
            jugador.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;

            var raiz = HUD.Lienzo(transform, 20);
            HUD.Panel(raiz, "Fondo", Vector2.zero, Vector2.one, new Color(0.04f, 0.05f, 0.08f, 0.93f));
            var titulo = HUD.Texto(raiz, "Titulo", new Vector2(0.1f, 0.74f), new Vector2(0.9f, 0.92f), 70, TextAlignmentOptions.Center);
            titulo.text = gestor.Exito ? "<color=#4CFF6A>SIMULACRO EXITOSO</color>" : "<color=#FF5548>SIMULACRO FALLIDO</color>";

            int cumplidas = (gestor.AlarmaActivada ? 1 : 0) + (gestor.Rescatadas >= gestor.TotalHeridas ? 1 : 0) + (gestor.EnEncuentro ? 1 : 0)
                            + (Simulacro.BomberosLlamados ? 1 : 0);
            HUD.Texto(raiz, "Detalle", new Vector2(0.15f, 0.3f), new Vector2(0.85f, 0.72f), 36, TextAlignmentOptions.Center).text =
                $"{gestor.Motivo}\n" + Victimas(gestor) + AvisoEdificio() + $"\nTiempo de evacuación: {HUD.Reloj(gestor.TiempoFinal)}\n" +
                $"Heridos salvados: {gestor.Rescatadas}/{gestor.TotalHeridas} · Desorientados guiados: {gestor.Guiadas}\n" +
                $"Personas evacuadas: {gestor.Evacuadas}/{gestor.TotalPersonas} · Puntos: {gestor.Puntos}/{gestor.PuntosPosibles}\n" +
                $"Misiones cumplidas: {cumplidas}/4 · Fuegos apagados: {PropagacionFuego.Apagados}";

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform);
            var boton = HUD.Panel(raiz, "Reiniciar", new Vector2(0.38f, 0.14f), new Vector2(0.62f, 0.24f), new Color(0.15f, 0.55f, 0.3f));
            boton.raycastTarget = true;
            boton.gameObject.AddComponent<Button>().onClick.AddListener(CargadorEscenas.Reiniciar);
            HUD.Texto(boton.rectTransform, "Texto", Vector2.zero, Vector2.one, 36, TextAlignmentOptions.Center).text = "Reiniciar (R)";
            HUD.Texto(raiz, "Salir", new Vector2(0.3f, 0.07f), new Vector2(0.7f, 0.12f), 26, TextAlignmentOptions.Center).text = "Esc: salir del juego";
        }

        static string Victimas(GestorMisiones g) => g.Victimas < 0 ? ""
            : $"<size=130%><color=#FF5548>Víctimas mortales: {g.Victimas}</color></size>\n";

        // Sin bomberos la misión se puede cumplir igual, pero el edificio se pierde
        static string AvisoEdificio() => Simulacro.BomberosLlamados ? ""
            : "<color=#FFB03A>No se llamó a los bomberos: el edificio se consumió por las llamas.</color>\n";

        void Update()
        {
            if (!visible || Keyboard.current == null) return;
            if (Keyboard.current.rKey.wasPressedThisFrame) CargadorEscenas.Reiniciar();
            // Aquí el mouse ya está libre, así que basta un Esc para salir
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }
}
