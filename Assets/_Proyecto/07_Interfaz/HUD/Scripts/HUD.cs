using Proyecto.Compartido;
using Proyecto.Edificio;
using Proyecto.Personajes;
using Proyecto.Incendio;
using Proyecto.Misiones;
using Proyecto.Personajes.Jugador;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Proyecto.Interfaz
{
    /// <summary>Vida, tiempo, misiones, avisos y efectos de humo y daño.</summary>
    public class HUD : MonoBehaviour
    {
        Image barra, velo, dano, quemado;
        TextMeshProUGUI tiempo, misiones, mensaje, cargando;
        RectTransform raiz;
        float borrarMensaje, refrescar, borrarAlerta;
        Image alertaFondo, ascensorFondo;
        TextMeshProUGUI alerta, ascensor, respiro;
        Ascensor[] ascensores;
        GestorPersonas personas;
        SaludJugador salud;
        GestorMisiones gestor;
        GestorHumo humo;

        void Awake()
        {
            raiz = Lienzo(transform, 10);
            velo = Panel(raiz, "Humo", Vector2.zero, Vector2.one, new Color(0.3f, 0.3f, 0.31f, 0f));
            dano = Panel(raiz, "Dano", Vector2.zero, Vector2.one, new Color(0.7f, 0f, 0f, 0f));
            Panel(raiz, "MisionesFondo", new Vector2(0.008f, 0.64f), new Vector2(0.29f, 0.99f), new Color(0f, 0f, 0f, 0.55f));
            var fondo = Panel(raiz, "VidaFondo", new Vector2(0.02f, 0.04f), new Vector2(0.27f, 0.07f), new Color(0f, 0f, 0f, 0.6f));
            barra = Panel(fondo.rectTransform, "Vida", Vector2.zero, Vector2.one, new Color(0.2f, 0.8f, 0.3f));
            quemado = Panel(fondo.rectTransform, "Quemado", Vector2.one, Vector2.one, new Color(0.42f, 0.16f, 0.05f));
            Texto(raiz, "Controles", new Vector2(0.28f, 0.01f), new Vector2(0.99f, 0.05f), 18, TextAlignmentOptions.BottomRight)
                .text = "WASD moverse · Shift correr · C agacharse · Espacio saltar · E interactuar · Clic: extintor / puerta · Esc soltar mouse · Esc x2 salir";
            tiempo = Texto(raiz, "Tiempo", new Vector2(0.35f, 0.9f), new Vector2(0.65f, 0.98f), 40, TextAlignmentOptions.Top);
            misiones = Texto(raiz, "Misiones", new Vector2(0.015f, 0.6f), new Vector2(0.4f, 0.98f), 24, TextAlignmentOptions.TopLeft);
            mensaje = Texto(raiz, "Mensaje", new Vector2(0.15f, 0.76f), new Vector2(0.85f, 0.88f), 30, TextAlignmentOptions.Center);
            alertaFondo = Panel(raiz, "AlertaFondo", new Vector2(0.3f, 0.27f), new Vector2(0.7f, 0.39f), new Color(0.55f, 0.02f, 0.02f, 0.85f));
            alerta = Texto(alertaFondo.rectTransform, "Alerta", Vector2.zero, Vector2.one, 34, TextAlignmentOptions.Center);
            alerta.color = new Color(1f, 0.93f, 0.4f);
            Ajustar(alerta, 56f);
            alertaFondo.gameObject.SetActive(false);
            ascensorFondo = Panel(raiz, "AscensorFondo", new Vector2(0.33f, 0.11f), new Vector2(0.67f, 0.17f), new Color(0.05f, 0.2f, 0.45f, 0.85f));
            ascensor = Texto(ascensorFondo.rectTransform, "Ascensor", Vector2.zero, Vector2.one, 28, TextAlignmentOptions.Center);
            Ajustar(ascensor, 44f);
            ascensorFondo.gameObject.SetActive(false);
            respiro = Texto(raiz, "Respiro", new Vector2(0.02f, 0.075f), new Vector2(0.4f, 0.11f), 24, TextAlignmentOptions.BottomLeft);
            respiro.color = new Color(0.55f, 1f, 0.65f);
            cargando = Texto(raiz, "Cargando", Vector2.zero, Vector2.one, 44, TextAlignmentOptions.Center);
            cargando.text = "Preparando el simulacro...";

            Simulacro.AlMensaje += t => { mensaje.text = t; borrarMensaje = Time.time + 5f; };
            Simulacro.AlAlerta += t => { alerta.text = t; borrarAlerta = Time.time + 3.5f; alertaFondo.gameObject.SetActive(true); };
            Simulacro.AlListo += () =>
            {
                cargando.gameObject.SetActive(false);
                salud = FindAnyObjectByType<SaludJugador>();
                gestor = FindAnyObjectByType<GestorMisiones>();
                humo = FindAnyObjectByType<GestorHumo>();
                personas = FindAnyObjectByType<GestorPersonas>();
                ascensores = FindObjectsByType<Ascensor>();
            };
            Simulacro.AlTerminar += () => raiz.gameObject.SetActive(false);
        }

        void Update()
        {
            if (salud == null) return;
            barra.rectTransform.anchorMax = new Vector2(salud.Fraccion, 1f);
            // El extremo marrón de la barra es vida perdida por quemaduras o golpes, que no vuelve
            quemado.rectTransform.anchorMin = new Vector2(Mathf.Max(salud.Fraccion, 1f - salud.FraccionPermanente), 0f);
            barra.color = Color.Lerp(new Color(0.85f, 0.15f, 0.1f), new Color(0.2f, 0.8f, 0.3f), salud.Fraccion);
            float d = humo.DensidadEnJugador * (salud.Agachado ? 0.2f : 0.65f);
            velo.color = new Color(0.3f, 0.3f, 0.31f, Mathf.MoveTowards(velo.color.a, d, Time.deltaTime));
            dano.color = new Color(0.7f, 0f, 0f, Mathf.Clamp01(1f - (Time.time - salud.UltimoDano) * 3f) * 0.2f);
            if (Time.time > borrarMensaje) mensaje.text = "";
            if (Time.time > borrarAlerta) alertaFondo.gameObject.SetActive(false);
            respiro.text = salud.Recuperando ? "+ Aire limpio: recuperando vida" : "";

            string avisoAscensor = null;
            foreach (var a in ascensores) avisoAscensor ??= a.Aviso();
            ascensorFondo.gameObject.SetActive(avisoAscensor != null);
            if (avisoAscensor != null) ascensor.text = avisoAscensor;

            if (Time.time < refrescar) return;      // el texto se rehace 5 veces por segundo
            refrescar = Time.time + 0.2f;
            bool emergencia = Simulacro.Fase == FaseSimulacro.Emergencia;
            tiempo.text = emergencia ? Reloj(Simulacro.TiempoEmergencia) : "";
            misiones.text =
                "<b>MISIONES</b>\n" +
                Marca(gestor.AlarmaActivada) + "Activar el pulsador de alarma\n" +
                Marca(gestor.TotalHeridas > 0 && gestor.Rescatadas >= gestor.TotalHeridas) + $"Rescatar heridos: {gestor.Rescatadas}/{gestor.TotalHeridas}\n" +
                Marca(gestor.EnEncuentro) + "Llegar al punto de encuentro\n" +
                Marca(Simulacro.BomberosLlamados) + "Llamar a los bomberos (biblioteca)\n" +
                $"Puntos por funcionarios: {gestor.Puntos}/{gestor.PuntosPosibles}\n" +
                (emergencia ? PorRescatar() : "") +
                $"<size=80%>Personas fuera: {gestor.Evacuadas}/{gestor.TotalPersonas} · Fuegos apagados: {PropagacionFuego.Apagados}" +
                (Extintor.EnMano != null ? $"\nExtintor: {Mathf.Max(0f, Extintor.EnMano.carga):0.0} s" : "") +
                (emergencia && gestor.EnEncuentro ? "\n<color=yellow>F: terminar el simulacro</color>" : "") + "</size>";
        }

        /// <summary>En qué pisos quedan personas que necesitan ayuda.</summary>
        string PorRescatar()
        {
            var porPiso = new int[5];
            int total = 0;
            foreach (var p in personas.Todas)
                if (personas.PorRescatar(p)) { porPiso[Mathf.Clamp(GestorPersonas.Piso(p.transform.position.y), 0, 4)]++; total++; }
            if (total == 0) return "";
            int aqui = Mathf.Clamp(GestorPersonas.Piso(salud.transform.position.y), 0, 4);
            var texto = "<color=#FFD23F>Necesitan ayuda:";
            for (int i = 0; i < 5; i++)
                if (porPiso[i] > 0) texto += $"  {(i == 0 ? "PB" : "Piso " + i)} ({porPiso[i]})";
            if (porPiso[aqui] > 0) texto += "\n¡Hay alguien en tu piso! Busca el brillo.";
            return texto + "</color>\n";
        }

        /// <summary>Texto grande que llena su recuadro sin salirse.</summary>
        static void Ajustar(TextMeshProUGUI t, float maximo)
        {
            t.enableAutoSizing = true;
            t.fontSizeMin = 24f;
            t.fontSizeMax = maximo;
            t.fontStyle = FontStyles.Bold;
            t.margin = new Vector4(10f, 4f, 10f, 4f);
        }

        static string Marca(bool hecha) => hecha ? "<color=#4CFF6A>[x]</color> " : "[  ] ";
        public static string Reloj(float s) => $"{(int)s / 60:00}:{(int)s % 60:00}";

        // ------------------------------------------------ construcción de la interfaz
        public static RectTransform Lienzo(Transform padre, int orden)
        {
            var go = new GameObject("Lienzo", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(padre, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = orden;
            var e = go.GetComponent<CanvasScaler>();
            e.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            e.referenceResolution = new Vector2(1920f, 1080f);
            e.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        static RectTransform Rect(GameObject go, RectTransform padre, Vector2 min, Vector2 max)
        {
            var r = (RectTransform)go.transform;
            r.SetParent(padre, false);
            r.anchorMin = min; r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static Image Panel(RectTransform padre, string n, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            Rect(go, padre, min, max);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Texto(RectTransform padre, string n, Vector2 min, Vector2 max, float tam, TextAlignmentOptions alin)
        {
            var go = new GameObject(n, typeof(RectTransform));
            Rect(go, padre, min, max);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = tam;
            t.alignment = alin;
            t.raycastTarget = false;
            return t;
        }
    }
}
