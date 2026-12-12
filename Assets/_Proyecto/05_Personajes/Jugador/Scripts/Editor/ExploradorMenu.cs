using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Proyecto.Personajes.Jugador.Herramientas
{
    /// <summary>Crea el prefab del jugador y la escena de prueba, y permite recorrer la facultad.</summary>
    public static class ExploradorMenu
    {
        const string MODULO = "Assets/_Proyecto/05_Personajes";
        const string PREFAB = MODULO + "/Jugador/Prefabs/Jugador.prefab";
        const string ESCENA = MODULO + "/Escenas/Prueba_Personajes.unity";
        const string EDIFICIO = "Assets/_Proyecto/02_Edificio/Escenas/Edificio.unity";

        [MenuItem("Proyecto/Explorar en primera persona", false, 0)]
        public static void Explorar()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Preparar();
            EditorSceneManager.OpenScene(EDIFICIO, OpenSceneMode.Single);
            EditorApplication.ExecuteMenuItem("Proyecto/Edificio/Ver piso/Todos");
            EditorSceneManager.SaveOpenScenes();
            EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Additive);
            EditorApplication.isPlaying = true;
        }

        /// <summary>Crea el prefab y la escena si todavía no existen.</summary>
        public static void Preparar()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            if (prefab == null) prefab = CrearPrefab();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ESCENA) != null) return;

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var jugador = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
            // Empieza en la plaza, mirando al frente del edificio
            jugador.transform.SetPositionAndRotation(new Vector3(-41f, 0.1f, 0f), Quaternion.Euler(0f, 90f, 0f));
            EditorSceneManager.SaveScene(escena, ESCENA);
        }

        static GameObject CrearPrefab()
        {
            var raiz = new GameObject("Jugador") { tag = "Player" };
            var control = raiz.AddComponent<CharacterController>();
            control.height = 1.7f;
            control.radius = 0.3f;
            control.center = new Vector3(0f, 0.85f, 0f);
            control.stepOffset = 0.35f;
            control.slopeLimit = 50f;

            var objetoCamara = new GameObject("Camara") { tag = "MainCamera" };
            objetoCamara.transform.SetParent(raiz.transform, false);
            objetoCamara.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var camara = objetoCamara.AddComponent<Camera>();
            camara.fieldOfView = 70f;
            camara.nearClipPlane = 0.1f;
            objetoCamara.AddComponent<AudioListener>();

            var datos = new SerializedObject(raiz.AddComponent<ControladorJugador>());
            datos.FindProperty("camara").objectReferenceValue = camara;
            datos.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, PREFAB);
            Object.DestroyImmediate(raiz);
            return prefab;
        }
    }
}
