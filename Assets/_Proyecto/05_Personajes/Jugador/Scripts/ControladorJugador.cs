using Proyecto.Compartido;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Proyecto.Personajes.Jugador
{
    /// <summary>
    /// Jugador en primera persona. WASD o flechas para caminar, mouse para mirar, Shift para correr,
    /// C o Ctrl para agacharse, Espacio para saltar (junto a una baranda del balcón, salta a planta baja),
    /// E para usar botones, Esc para soltar el mouse, Esc otra vez para salir y clic para volver a capturarlo.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControladorJugador : MonoBehaviour
    {
        [SerializeField] Camera camara;
        [SerializeField] float velocidadCaminar = 3f;
        [SerializeField] float velocidadCorrer = 5.5f;
        [SerializeField] float velocidadAgachado = 1.5f;
        [SerializeField] float sensibilidad = 0.1f;
        [SerializeField] float altura = 1.7f;
        [SerializeField] float alturaAgachado = 1.0f;
        [SerializeField] float alturaSalto = 0.4f;       // salto normal: no alcanza para pasar una baranda

        [SerializeField] float alcance = 2.2f;
        [SerializeField] float alcancePersonas = 3.2f;

        /// <summary>El puntero está sobre una puerta: el clic la usa en lugar del extintor.</summary>
        public static bool ApuntaPuerta { get; private set; }

        CharacterController control;
        IInteractuable mirando;
        float inclinacion, caida;
        Vector3 inicio;
        bool salirPendiente;          // ya se pulsó Esc una vez
        SaltoBalcon balcon;           // baranda al alcance, si hay

        void Awake()
        {
            control = GetComponent<CharacterController>();
            inicio = transform.position;
        }

        void Start()
        {
            // La cámara del jugador es la única activa (las escenas cargadas pueden traer otras)
            foreach (var otra in FindObjectsByType<Camera>())
                if (otra != camara) otra.gameObject.SetActive(false);
            Capturar(true);
        }

        static void Capturar(bool si)
        {
            Cursor.lockState = si ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !si;
        }

        void Update()
        {
            var teclado = Keyboard.current;
            var raton = Mouse.current;
            if (teclado == null || raton == null) return;

            bool capturado = Cursor.lockState == CursorLockMode.Locked;
            if (teclado.escapeKey.wasPressedThisFrame)
            {
                // La primera vez suelta el mouse; la segunda cierra el juego
                if (salirPendiente) Salir();
                else { salirPendiente = true; Capturar(false); }
            }
            else if (raton.leftButton.wasPressedThisFrame) { salirPendiente = false; Capturar(true); }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 giro = raton.delta.ReadValue() * sensibilidad;
                transform.Rotate(0f, giro.x, 0f);
                inclinacion = Mathf.Clamp(inclinacion - giro.y, -85f, 85f);
                camara.transform.localEulerAngles = new Vector3(inclinacion, 0f, 0f);
            }

            mirando = null;
            if (Physics.Raycast(camara.transform.position, camara.transform.forward, out var golpe, alcance, ~0, QueryTriggerInteraction.Ignore))
                mirando = golpe.collider.GetComponentInParent<IInteractuable>();
            // [REQ 3] Basta con poner el puntero sobre una persona que necesita ayuda, esté de pie o desmayada
            mirando ??= PersonaApuntada();
            ApuntaPuerta = mirando is Proyecto.Edificio.Puerta;
            if (mirando != null && (teclado.eKey.wasPressedThisFrame ||
                (ApuntaPuerta && capturado && raton.leftButton.wasPressedThisFrame))) mirando.Interactuar();

            bool agachado = teclado.cKey.isPressed || teclado.leftCtrlKey.isPressed || !PuedePararse();
            Agachar(agachado);

            float x = Eje(teclado.dKey.isPressed || teclado.rightArrowKey.isPressed, teclado.aKey.isPressed || teclado.leftArrowKey.isPressed);
            float z = Eje(teclado.wKey.isPressed || teclado.upArrowKey.isPressed, teclado.sKey.isPressed || teclado.downArrowKey.isPressed);
            float velocidad = agachado ? velocidadAgachado : teclado.leftShiftKey.isPressed ? velocidadCorrer : velocidadCaminar;
            Vector3 mover = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1f) * velocidad;

            caida = control.isGrounded && caida <= 0f ? -2f : caida - 9.81f * Time.deltaTime;

            // Espacio: junto al balcón se salta a planta baja sin necesidad de apuntar; en el resto, un salto normal
            balcon = SaltoBalcon.AlAlcance(transform.position);
            if (teclado.spaceKey.wasPressedThisFrame)
            {
                if (balcon != null) { balcon.Saltar(this); caida = 0f; }
                else if (control.isGrounded && !agachado) caida = Mathf.Sqrt(2f * 9.81f * alturaSalto);
            }

            var choques = control.Move((mover + Vector3.up * caida) * Time.deltaTime);
            if ((choques & CollisionFlags.Above) != 0 && caida > 0f) caida = 0f;     // golpe en la cabeza

            // Si por algún error se cae fuera del escenario, vuelve al inicio
            if (transform.position.y < -10f)
            {
                control.enabled = false;
                transform.position = inicio;
                control.enabled = true;
                caida = 0f;
            }
        }

        /// <summary>Persona por rescatar cerca del puntero (con margen), sin pared de por medio.</summary>
        Persona PersonaApuntada()
        {
            var ojo = camara.transform.position;
            var golpes = Physics.SphereCastAll(ojo, 0.3f, camara.transform.forward, alcancePersonas, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(golpes, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var g in golpes)
            {
                if (!g.collider.TryGetComponent<Persona>(out var p) || !p.NecesitaAyuda || p.Siguiendo || p.Fuera) continue;
                if (Physics.Linecast(ojo, g.collider.bounds.center, out var pared, ~0, QueryTriggerInteraction.Ignore)
                    && pared.collider != g.collider && pared.collider.bounds.size.y > 1.8f) continue;
                return p;
            }
            return null;
        }

        static void Salir()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Punto de mira y texto de ayuda
        void OnGUI()
        {
            float x = Screen.width / 2f, y = Screen.height / 2f;
            // Cruz blanca pequeña, con un borde oscuro para que se vea sobre paredes claras
            float k = Mathf.Max(1f, Screen.height / 720f);
            float largo = 14f * k, grueso = 2f * k;
            var horizontal = new Rect(x - largo / 2f, y - grueso / 2f, largo, grueso);
            var vertical = new Rect(x - grueso / 2f, y - largo / 2f, grueso, largo);
            var antes = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(Borde(horizontal), Texture2D.whiteTexture);
            GUI.DrawTexture(Borde(vertical), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(horizontal, Texture2D.whiteTexture);
            GUI.DrawTexture(vertical, Texture2D.whiteTexture);
            GUI.color = antes;

            string ayuda = salirPendiente ? "Pulsa Esc otra vez para salir del juego (clic para seguir)"
                : mirando != null ? mirando.Indicacion
                : balcon != null ? "Espacio: saltar a planta baja (te lastimarás)" : null;
            if (ayuda != null) GUI.Box(new Rect(x - 230f, y + 30f, 460f, 26f), ayuda);
        }

        static Rect Borde(Rect r) => new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f);

        static float Eje(bool positivo, bool negativo) => (positivo ? 1f : 0f) - (negativo ? 1f : 0f);

        // Agachado no se puede levantar si tiene algo encima
        bool PuedePararse()
        {
            if (control.height >= altura - 0.01f) return true;
            Vector3 desde = transform.position + Vector3.up * (control.height - control.radius);
            return !Physics.SphereCast(desde, control.radius * 0.9f, Vector3.up, out _, altura - control.height, ~0, QueryTriggerInteraction.Ignore);
        }

        void Agachar(bool agachado)
        {
            float meta = agachado ? alturaAgachado : altura;
            control.height = Mathf.MoveTowards(control.height, meta, 4f * Time.deltaTime);
            control.center = new Vector3(0f, control.height / 2f, 0f);
            camara.transform.localPosition = new Vector3(0f, control.height - 0.1f, 0f);
        }
    }
}
