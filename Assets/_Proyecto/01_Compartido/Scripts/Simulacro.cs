using System;
using UnityEngine;

namespace Proyecto.Compartido
{
    public enum FaseSimulacro { Cargando, Normal, Emergencia, Terminado }

    /// <summary>
    /// Estado global del simulacro y los avisos entre módulos. Las escenas se cargan por separado,
    /// por eso se comunican por estos eventos y no por referencias del Inspector.
    /// </summary>
    public static class Simulacro
    {
        public static FaseSimulacro Fase { get; private set; } = FaseSimulacro.Cargando;
        public static float InicioEmergencia { get; private set; }
        public static float TiempoEmergencia => Fase == FaseSimulacro.Emergencia ? Time.time - InicioEmergencia : 0f;

        public static event Action AlListo;          // escenas cargadas y NavMesh construida
        public static event Action AlAlarma;         // empieza la emergencia
        public static event Action AlRutaBloqueada;  // la salida lateral queda bloqueada
        public static event Action AlTerminar;
        public static event Action<string> AlMensaje;
        public static event Action<string> AlAlerta;      // aviso grande y destacado

        public static void Listo() { Fase = FaseSimulacro.Normal; AlListo?.Invoke(); }

        public static void ActivarAlarma()
        {
            if (Fase != FaseSimulacro.Normal) return;
            Fase = FaseSimulacro.Emergencia;
            InicioEmergencia = Time.time;
            AlAlarma?.Invoke();
        }

        /// <summary>[REQ 3] Con los bomberos en camino, el incendio ya no se extiende a todo el edificio.</summary>
        public static bool BomberosLlamados { get; private set; }

        public static void LlamarBomberos()
        {
            if (Fase != FaseSimulacro.Emergencia || BomberosLlamados) return;
            BomberosLlamados = true;
            Alerta("BOMBEROS AVISADOS\nLa facultad se salvará del incendio total");
        }

        public static void BloquearRuta() => AlRutaBloqueada?.Invoke();

        public static void Terminar()
        {
            if (Fase == FaseSimulacro.Terminado) return;
            Fase = FaseSimulacro.Terminado;
            AlTerminar?.Invoke();
        }

        public static void Mensaje(string texto) => AlMensaje?.Invoke(texto);
        public static void Alerta(string texto) => AlAlerta?.Invoke(texto);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reiniciar()
        {
            Fase = FaseSimulacro.Cargando;
            BomberosLlamados = false;
            AlListo = AlAlarma = AlRutaBloqueada = AlTerminar = null;
            AlMensaje = null;
            AlAlerta = null;
        }
    }
}
