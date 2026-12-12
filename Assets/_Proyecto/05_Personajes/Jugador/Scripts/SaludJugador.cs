using Proyecto.Compartido;
using UnityEngine;

namespace Proyecto.Personajes.Jugador
{
    /// <summary>
    /// Vida del jugador. Daño por fuego, humo (ver GestorHumo) y caídas (saltar desde el balcón).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class SaludJugador : MonoBehaviour
    {
        [SerializeField] float vidaMaxima = 100f;
        [SerializeField] float caidaSinDano = 1.8f;     // metros
        [SerializeField] float danoPorMetro = 4f;       // saltar del piso 1 quita ~20

        [SerializeField] float recuperacionPorSegundo = 3f;   // al salir del humo
        [SerializeField] float esperaParaRecuperar = 1.5f;

        public bool Recuperando { get; private set; }
        float perdidoPorHumo, ultimoHumo, permanente, ultimaQuemadura = -10f;

        /// <summary>Parte de la vida perdida que ya no se recupera (quemaduras y golpes).</summary>
        public float FraccionPermanente => permanente / vidaMaxima;

        public float Vida { get; private set; }
        public float Fraccion => Vida / vidaMaxima;
        public float UltimoDano { get; private set; } = -10f;
        public bool Agachado => control.height < 1.4f;

        CharacterController control;
        float alturaCaida, yAnterior;

        void Awake()
        {
            control = GetComponent<CharacterController>();
            Vida = vidaMaxima;
            alturaCaida = yAnterior = transform.position.y;
        }

        void LateUpdate()
        {
            float y = transform.position.y;
            // Un salto brusco es un traslado (ascensor), no una caída
            if (Mathf.Abs(y - yAnterior) > 1.5f) alturaCaida = y;
            yAnterior = y;

            if (control.isGrounded)
            {
                float caida = alturaCaida - y;
                if (caida > caidaSinDano)
                {
                    Danar((caida - caidaSinDano) * danoPorMetro + 7f);
                    Simulacro.Mensaje("Te lastimaste al caer.");
                }
                alturaCaida = y;
            }
            else alturaCaida = Mathf.Max(alturaCaida, y);
        }

        /// <summary>El daño por humo se puede recuperar de a poco respirando aire limpio.</summary>
        public void DanarPorHumo(float cantidad)
        {
            float perdido = Restar(cantidad);
            // El humo que se respira mientras se está en las llamas cuenta como quemadura
            if (Time.time - ultimaQuemadura < 0.5f) permanente += perdido;
            else
            {
                perdidoPorHumo += perdido;
                if (perdido > 0f) ultimoHumo = Time.time;
            }
        }

        /// <summary>Daño por fuego: no se cura.</summary>
        public void Quemar(float cantidad)
        {
            ultimaQuemadura = Time.time;
            Danar(cantidad);
        }

        void Update()
        {
            Recuperando = perdidoPorHumo > 0f && Vida > 0f && Simulacro.Fase == FaseSimulacro.Emergencia
                          && Time.time - ultimoHumo > esperaParaRecuperar && Time.time - UltimoDano > esperaParaRecuperar;
            if (!Recuperando) return;
            float r = Mathf.Min(perdidoPorHumo, recuperacionPorSegundo * Time.deltaTime);
            perdidoPorHumo -= r;
            Vida = Mathf.Min(vidaMaxima, Vida + r);
        }

        /// <summary>Daño que no se cura (fuego, caídas).</summary>
        public void Danar(float cantidad) => permanente += Restar(cantidad);

        float Restar(float cantidad)
        {
            if (Simulacro.Fase == FaseSimulacro.Terminado || cantidad <= 0f) return 0f;
            float antes = Vida;
            Vida = Mathf.Max(0f, Vida - cantidad);
            UltimoDano = Time.time;
            return antes - Vida;
        }
    }
}
