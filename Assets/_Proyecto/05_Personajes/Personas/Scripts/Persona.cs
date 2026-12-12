using System.Collections;
using System.Collections.Generic;
using Proyecto.Compartido;
using Proyecto.Edificio;
using UnityEngine;
using UnityEngine.AI;

namespace Proyecto.Personajes
{
    public enum Conducta { Normal, Apurada, Lenta, Desorientada, Herida, Funcionario }

    /// <summary>
    /// [REQ 2] Una persona: antes de la alarma camina entre pasillo y aulas de su piso; con la alarma evacúa
    /// al punto de encuentro. [REQ 3] Las desorientadas y heridas solo se mueven si el jugador las guía (tecla E).
    /// </summary>
    public class Persona : MonoBehaviour, IInteractuable
    {
        public Conducta conducta;
        public bool Siguiendo { get; private set; }
        public bool Fuera { get; private set; }          // ya salió del edificio
        public bool Desmayada { get; private set; }
        public bool NecesitaAyuda => conducta == Conducta.Desorientada || conducta == Conducta.Herida || conducta == Conducta.Funcionario;
        [HideInInspector] public string cargo;            // [REQ 3] solo funcionarios: quién es
        [HideInInspector] public int puntos;              // [REQ 3] lo que vale salvarlo

        GestorPersonas gestor;
        NavMeshAgent agente;
        Transform cuerpo, jugador;
        TMPro.TextMeshPro aviso;
        Vector3[] rondas;
        Vector3 meta, ultima;
        float proximo, atascado, reaccion, velocidadBase;
        bool guiada;                                     // ya la está llevando el jugador
        bool evacuando, porLaPrincipal;

        public string Indicacion => Fuera ? "Ya está a salvo" : !NecesitaAyuda ? (Simulacro.Fase == FaseSimulacro.Emergencia ? "Está evacuando" : "Está en clase") :
            Simulacro.Fase != FaseSimulacro.Emergencia ? "Está en clase" :
            conducta == Conducta.Herida && !Desmayada && !Siguiendo ? "Se siente mareada..." :
            Siguiendo ? "Te está siguiendo" : conducta == Conducta.Funcionario ? $"E: rescatar ({cargo}, {puntos} puntos)" :
            conducta == Conducta.Herida ? "E: ayudar a la persona herida" : "E: guiar a la persona desorientada";

        public void Iniciar(GestorPersonas g, NavMeshAgent a, Transform visual, Vector3[] puntosPiso, TMPro.TextMeshPro letrero)
        {
            gestor = g; agente = a; cuerpo = visual; rondas = puntosPiso; aviso = letrero;
            velocidadBase = a.speed;
            porLaPrincipal = Random.value < 0.35f;      // variar la ruta
            proximo = Time.time + Random.Range(0f, 4f);
        }

        public void Interactuar()
        {
            if (!NecesitaAyuda || Fuera || Siguiendo || Simulacro.Fase != FaseSimulacro.Emergencia) return;
            if (conducta == Conducta.Herida && !Desmayada) return;
            jugador = gestor.Jugador;
            Siguiendo = true;
            guiada = true;
            agente.acceleration = 20f;
            Levantarse();
            aviso.text = "";
            agente.isStopped = false;
            agente.stoppingDistance = 1.3f;
            Simulacro.Mensaje("Una persona te está siguiendo. Guíala hasta afuera.");
        }

        /// <summary>Llamado por el gestor al sonar la alarma.</summary>
        public void Alarmar()
        {
            if (NecesitaAyuda)
            {
                if (agente.isOnNavMesh) agente.ResetPath();
                // [REQ 3] Nadie está desmayado antes del incendio: el humo los tumba unos segundos después
                if (conducta == Conducta.Herida) StartCoroutine(Desmayarse(Random.Range(2f, 5f)));
                else if (conducta == Conducta.Desorientada) aviso.text = "¿?";
                return;
            }
            reaccion = Time.time + Random.Range(0.3f, conducta == Conducta.Lenta ? 6f : 3f);
            evacuando = true;
        }

        void Update()
        {
            if (agente == null) return;
            if (Siguiendo && !Fuera && UsarAscensor()) return;
            if (!agente.enabled || !agente.isOnNavMesh) return;
            ApartarseDelJugador();
            SepararseDeOtros();
            AbrirPuertas();

            // Animación simple de caminata
            float v = agente.velocity.magnitude;
            if (conducta != Conducta.Herida || Siguiendo || Fuera)
                cuerpo.localPosition = Vector3.up * (v > 0.2f ? Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.05f : 0f);

            var p = transform.position;
            if (!Fuera && p.y < 1f && (p.x < -39f || p.z < -9.5f) && Simulacro.Fase == FaseSimulacro.Emergencia)
            {
                Fuera = true;
                if (Siguiendo || evacuando || NecesitaAyuda) IrAlPunto();
            }

            if (guiada) AjustarPaso();

            if (Time.time < proximo) return;
            proximo = Time.time + (Siguiendo ? 0.2f : 0.4f);

            if (Fuera) return;
            if (Siguiendo) { agente.SetDestination(jugador.position); return; }
            if (evacuando) { if (Time.time >= reaccion) Evacuar(p); return; }
            if (Simulacro.Fase == FaseSimulacro.Normal && !agente.pathPending && agente.remainingDistance < 0.6f)
            {
                agente.SetDestination(rondas[Random.Range(0, rondas.Length)]);
                proximo = Time.time + Random.Range(2f, 7f);   // se queda un rato antes de seguir
            }
        }

        void Evacuar(Vector3 p)
        {
            if (!agente.hasPath && !agente.pathPending) { IrAlPunto(); return; }
            // Si se traba en una puerta o la escalera, recalcula
            atascado = (p - ultima).sqrMagnitude < 0.04f ? atascado + 0.4f : 0f;
            ultima = p;
            if (atascado > 4f)
            {
                atascado = 0f;
                agente.avoidancePriority = Random.Range(10, 90);
                IrAlPunto();
            }
        }

        void IrAlPunto()
        {
            meta = gestor.PuntoEncuentro + new Vector3(Random.Range(-4.5f, 4.5f), 0f, Random.Range(-4.5f, 4.5f));
            // Algunas pasan primero por la salida principal
            if (porLaPrincipal && !Fuera) meta = gestor.salidaPrincipal;
            if (porLaPrincipal && Fuera) porLaPrincipal = false;
            agente.stoppingDistance = 0.3f;
            agente.SetDestination(meta);
        }

        /// <summary>El jugador no atraviesa a las personas: al chocar, ellas ceden el paso.</summary>
        void ApartarseDelJugador()
        {
            var d = transform.position - gestor.Jugador.position;
            if (Mathf.Abs(d.y) > 1.2f) return;
            d.y = 0f;
            float falta = 0.68f - d.magnitude;
            if (falta <= 0f) return;
            var dir = d.sqrMagnitude > 0.001f ? d.normalized : transform.forward;
            // Un poco hacia un lado, para no quedar trabados frente a frente
            agente.Move((dir + Vector3.Cross(Vector3.up, dir) * 0.4f) * Mathf.Min(falta, 3f * Time.deltaTime));
        }

        /// <summary>Quienes siguen al jugador no se enciman entre ellos, ni dentro ni fuera del ascensor.</summary>
        void SepararseDeOtros()
        {
            if (!guiada) return;
            foreach (var o in gestor.Todas)
            {
                if (o == this || !o.guiada) continue;
                var d = transform.position - o.transform.position;
                if (Mathf.Abs(d.y) > 1f) continue;
                d.y = 0f;
                float falta = 0.65f - d.magnitude;
                if (falta <= 0f) continue;
                // Si están exactamente encima, cada uno sale hacia un lado distinto
                var dir = d.sqrMagnitude > 0.0004f ? d.normalized : (gestor.Todas.IndexOf(this) > gestor.Todas.IndexOf(o) ? Vector3.right : Vector3.left);
                agente.Move(dir * falta * 0.5f);
            }
        }

        // Dentro del ascensor se mueve sin NavMesh: su cuerpo no debe empujar al jugador contra las paredes
        void ChocarConJugador(bool si) =>
            Physics.IgnoreCollision(GetComponent<CapsuleCollider>(), gestor.Jugador.GetComponent<CharacterController>(), !si);

        Ascensor cabina;                                  // ascensor que está usando
        int lugar;                                        // su sitio dentro de la cabina
        // Sitios respecto al centro: dos al fondo y uno adelante, separados entre sí
        static readonly Vector3[] sitios = { new Vector3(-0.55f, 0f, -0.8f), new Vector3(0.55f, 0f, -0.8f), new Vector3(-0.55f, 0f, 0.1f) };
        readonly List<Vector3> pasos = new List<Vector3>();   // tramo que recorre sin NavMesh (puerta del ascensor)

        /// <summary>
        /// La NavMesh no entra a la cabina (las puertas están cerradas al construirla), así que quien sigue al
        /// jugador entra y sale del ascensor caminando en línea recta por la puerta.
        /// </summary>
        bool UsarAscensor()
        {
            var j = gestor.Jugador.position;
            if (cabina == null)
            {
                Ascensor a = null;
                foreach (var o in Ascensor.Todos) if (o.Contiene(j)) a = o;
                if (a == null || !a.Abierto || !agente.enabled || !agente.isOnNavMesh) return false;
                var frente = a.PosicionPuerta + Vector3.forward * 0.7f;
                var d = frente - transform.position;
                if (Mathf.Abs(d.y) > 1f || d.magnitude > 8f) return false;

                // Sitio libre más alejado del jugador
                int libre = -1;
                for (int i = 0; i < sitios.Length; i++)
                    if (a.Lugares[i] == null && (libre < 0 || (a.Centro + sitios[i] - j).sqrMagnitude > (a.Centro + sitios[libre] - j).sqrMagnitude)) libre = i;
                if (libre < 0)                            // cabina llena: espera afuera sin tapar la puerta
                {
                    agente.SetDestination(frente + new Vector3(1.4f, 0f, 0.8f));
                    return true;
                }
                a.Retener();
                // Mientras otro cruza la puerta espera a un costado; la NavMesh los mantiene separados
                if (a.EnPuerta != null || new Vector2(d.x, d.z).magnitude > 1.3f)
                {
                    agente.SetDestination(a.EnPuerta != null ? frente + Vector3.forward * 0.6f : frente);
                    return true;
                }
                cabina = a;
                lugar = libre;
                a.Lugares[libre] = this;
                a.EnPuerta = this;
                agente.enabled = false;
                ChocarConJugador(false);
                pasos.Clear();
                pasos.Add(frente);
                pasos.Add(a.PosicionPuerta);
                pasos.Add(a.Centro + sitios[libre]);
            }
            else if (pasos.Count == 0 && !cabina.Contiene(j) && cabina.Abierto)
            {
                cabina.Retener();
                if (cabina.EnPuerta != null) return true; // salen de a uno
                // El jugador bajó: salir detrás de él, cada uno hacia su lado
                cabina.EnPuerta = this;
                pasos.Add(cabina.PosicionPuerta);
                pasos.Add(cabina.PosicionPuerta + new Vector3((lugar - 1) * 0.7f, 0f, 0.9f + lugar * 0.25f));
                saliendo = true;
            }

            if (pasos.Count == 0) return true;            // viaja dentro de la cabina
            cabina.Retener();
            var meta = pasos[0];
            var rumbo = meta - transform.position;
            rumbo.y = 0f;
            if (rumbo.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(rumbo);
            transform.position = Vector3.MoveTowards(transform.position, meta, Mathf.Max(agente.speed, 2.5f) * Time.deltaTime);
            if ((transform.position - meta).sqrMagnitude > 0.01f) return true;
            pasos.RemoveAt(0);
            if (pasos.Count == 0 && cabina.EnPuerta == (object)this) cabina.EnPuerta = null;
            if (pasos.Count == 0 && saliendo)
            {
                saliendo = false;
                cabina.Lugares[lugar] = null;
                cabina = null;
                agente.enabled = true;
                agente.Warp(transform.position);
                ChocarConJugador(true);
            }
            return true;
        }

        bool saliendo;

        /// <summary>[REQ 3] Si el jugador corre, la persona guiada también corre hasta llegar.</summary>
        void AjustarPaso()
        {
            var v = gestor.Jugador.GetComponent<CharacterController>().velocity;
            v.y = 0f;
            float paso = Mathf.Max(velocidadBase, v.magnitude * 1.05f);
            if (Siguiendo && Vector3.Distance(transform.position, gestor.Jugador.position) > 4f) paso = 5.8f;   // se quedó atrás
            // Ya afuera no vuelve a frenar: sigue al ritmo más rápido que alcanzó
            agente.speed = Fuera ? Mathf.Max(agente.speed, paso) : paso;
        }

        void AbrirPuertas()
        {
            var rumbo = agente.desiredVelocity;
            if (rumbo.sqrMagnitude < 0.04f) return;
            foreach (var puerta in Puerta.Todas)
            {
                if (!puerta.Cerrada || !puerta.EnElVano(transform.position, 1f)) continue;
                // Solo si camina hacia la puerta, no si pasa de largo
                var l = puerta.transform.InverseTransformPoint(transform.position);
                if (puerta.transform.InverseTransformDirection(rumbo).z * l.z < -0.15f) puerta.Abrir();
            }
        }

        IEnumerator Desmayarse(float espera)
        {
            yield return new WaitForSeconds(espera);
            if (agente.isOnNavMesh) agente.ResetPath();
            // Busca dónde caer sin atravesar muebles ni paredes
            gestor.LugarParaCaer(this, out var pos, out var giro);
            agente.enabled = false;
            var desde = transform.position;
            var girando = transform.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(desde, pos, t), Quaternion.Slerp(girando, giro, t));
                cuerpo.localRotation = Quaternion.Euler(-90f * t * t, 0f, 0f);
                cuerpo.localPosition = Vector3.up * (0.16f * t);
                yield return null;
            }
            transform.SetPositionAndRotation(pos, giro);
            Acostar(true);
            aviso.text = "¡AYUDA!";
        }

        void Levantarse()
        {
            if (!Desmayada) return;
            Acostar(false);
            agente.enabled = true;
            agente.Warp(transform.position);
        }

        /// <summary>Ajusta el cuerpo, la colisión y el letrero a la postura.</summary>
        void Acostar(bool si)
        {
            Desmayada = si;
            cuerpo.localRotation = Quaternion.Euler(si ? -90f : 0f, 0f, 0f);
            cuerpo.localPosition = si ? Vector3.up * 0.16f : Vector3.zero;
            var col = GetComponent<CapsuleCollider>();
            col.direction = si ? 2 : 1;                       // 2 = acostada a lo largo del eje Z
            col.radius = si ? 0.2f : 0.28f;
            col.center = si ? new Vector3(0f, 0.2f, -0.88f) : new Vector3(0f, 0.88f, 0f);
            aviso.transform.localPosition = si ? new Vector3(0f, 0.85f, -0.9f) : Vector3.up * 2.05f;
        }
    }
}
