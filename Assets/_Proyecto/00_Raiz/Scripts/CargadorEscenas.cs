using System.Collections;
using Proyecto.Compartido;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Proyecto.Raiz
{
    /// <summary>
    /// Punto de entrada (escena Raiz): carga las escenas de cada módulo, construye la NavMesh y avisa que
    /// el simulacro está listo. Para probar el juego, abrir Raiz.unity y presionar Play.
    /// </summary>
    public class CargadorEscenas : MonoBehaviour
    {
        [SerializeField] string[] escenas = { "Edificio", "Emergencia", "Incendio", "Personajes", "Misiones", "Interfaz" };

        IEnumerator Start()
        {
            foreach (var nombre in escenas)
                if (!SceneManager.GetSceneByName(nombre).isLoaded)
                    yield return SceneManager.LoadSceneAsync(nombre, LoadSceneMode.Additive);

            // La iluminación y el cielo se toman de la escena activa
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Edificio"));
            yield return null;
            Physics.SyncTransforms();
            Proyecto.Personajes.MallaNavegacion.Construir();
            Proyecto.Edificio.Puerta.Instalar();     // después de la NavMesh: las rutas cuentan con las puertas abiertas
            Simulacro.Listo();
        }

        public static void Reiniciar()
        {
            Time.timeScale = 1f;
            Proyecto.Personajes.MallaNavegacion.Quitar();
            Simulacro.Reiniciar();
            SceneManager.LoadScene("Raiz", LoadSceneMode.Single);
        }
    }
}
