using Proyecto.Emergencia;
using Proyecto.Incendio;
using Proyecto.Personajes;
using Proyecto.Personajes.Jugador;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Proyecto.Compartido.EditorTools
{
    /// <summary>
    /// Menú Proyecto > Simulacro > Montar escenas: crea los materiales y llena las escenas de cada módulo.
    /// No modifica la escena Edificio. OJO: rehace las escenas de los módulos (se pierden cambios hechos en el Inspector).
    /// </summary>
    public static class MontarSimulacro
    {
        const string R = "Assets/_Proyecto";
        public const string SHADER_SENAL = R + "/03_Emergencia/Senalizacion/Shaders/SenalSalida.shadergraph";
        const string MATS = R + "/04_Incendio/Fuego/Materiales";

        [MenuItem("Proyecto/Simulacro/Montar escenas")]
        public static void Montar()
        {
            var suave = TexturaSuave();
            var fuego = Particula("ParticulaFuego", suave, false);
            var humo = Particula("ParticulaHumo", suave, false);
            var rojo = Lit("SimRojo", new Color(0.8f, 0.05f, 0.04f));
            var negro = Lit("SimNegro", new Color(0.06f, 0.06f, 0.06f));
            var escombro = Lit("SimEscombro", new Color(0.36f, 0.33f, 0.29f));
            var piel = Lit("SimPiel", new Color(0.72f, 0.52f, 0.38f));
            var pantalon = Lit("SimPantalon", new Color(0.12f, 0.15f, 0.25f));
            var ropa = new[]
            {
                Lit("SimRopa1", new Color(0.15f, 0.4f, 0.75f)), Lit("SimRopa2", new Color(0.8f, 0.55f, 0.1f)),
                Lit("SimRopa3", new Color(0.25f, 0.55f, 0.3f)), Lit("SimRopa4", new Color(0.5f, 0.2f, 0.55f)),
                Lit("SimRopa5", new Color(0.85f, 0.85f, 0.85f)),
            };
            var lampara = Lit("SimLampara", Color.white, new Color(1.4f, 1.4f, 1.3f));
            var lamparaEm = Lit("SimLamparaEmergencia", Color.red, new Color(2.2f, 0.25f, 0.1f));
            var lamparaOff = Lit("SimLamparaApagada", new Color(0.18f, 0.18f, 0.18f));
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(SHADER_SENAL);
            if (shader == null) { Debug.LogError("Falta el Shader Graph de las señales: " + SHADER_SENAL); return; }
            var shaderAura = AssetDatabase.LoadAssetAtPath<Shader>(R + "/05_Personajes/Personas/Materiales/Resalte.shader");
            var mascara = Material(R + "/05_Personajes/Personas/Materiales/ResalteMascara.mat", shaderAura);
            Aura(mascara, 0f, 0, CompareFunction.Always, StencilOp.Replace, 3100);
            var borde = Material(R + "/05_Personajes/Personas/Materiales/ResalteBorde.mat", shaderAura);
            Aura(borde, 0.035f, 15, CompareFunction.NotEqual, StencilOp.Keep, 3110);
            var senal = Material(R + "/03_Emergencia/Senalizacion/Materiales/SenalSalida.mat", shader);

            Escena("00_Raiz/Escenas/Raiz", "CargadorEscenas", go => go.AddComponent<Proyecto.Raiz.CargadorEscenas>());
            Escena("03_Emergencia/Escenas/Emergencia", "Emergencia", go =>
            {
                go.AddComponent<SistemaAlarma>().rojo = rojo;
                var luz = go.AddComponent<IluminacionEmergencia>();
                luz.lamparaNormal = lampara; luz.lamparaEmergencia = lamparaEm; luz.lamparaApagada = lamparaOff;
                var s = go.AddComponent<Senalizacion>(); s.material = senal; s.placa = negro;
            });
            Escena("04_Incendio/Escenas/Incendio", "Incendio", go =>
            {
                var p = go.AddComponent<PropagacionFuego>(); p.fuego = fuego; p.humo = humo;
                go.AddComponent<GestorHumo>().material = humo;
                var e = go.AddComponent<GestorExtintores>(); e.rojo = rojo; e.negro = negro; e.chorro = humo;
                var b = go.AddComponent<RutaBloqueada>(); b.escombro = escombro; b.humo = humo; b.fuego = fuego;
                var av = go.AddComponent<AveriaAscensor>(); av.fuego = fuego; av.humo = humo;
                var total = go.AddComponent<IncendioTotal>(); total.fuego = fuego; total.humo = humo;
            });
            Escena("05_Personajes/Escenas/Personajes", "Personas", go =>
            {
                var g = go.AddComponent<GestorPersonas>(); g.resalteMascara = mascara; g.resalteBorde = borde; g.piel = piel; g.pantalon = pantalon; g.ropa = ropa;

                // Jugador: empieza en el pasillo del piso 2, mirando hacia la escalera
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(R + "/05_Personajes/Jugador/Prefabs/Jugador.prefab");
                var j = (GameObject)PrefabUtility.InstantiatePrefab(prefab, go.scene);
                j.transform.SetPositionAndRotation(new Vector3(-2.75f, 14.45f, 5.2f), Quaternion.Euler(0f, 90f, 0f));
                j.tag = "Untagged";
                j.GetComponentInChildren<Camera>().tag = "MainCamera";
                j.AddComponent<SaludJugador>();

                // Zonas de salto: todo el largo de las tres barandas de la terraza del piso 1
                Salto(go.transform, new Vector3(-37.95f, 4.8f, 0f), new Vector3(0.14f, 2.2f, 12.8f), Vector3.left, 270f);
                Salto(go.transform, new Vector3(-32.25f, 4.8f, -7.94f), new Vector3(4.5f, 2.2f, 0.14f), Vector3.back, 180f);
                Salto(go.transform, new Vector3(-32.25f, 4.8f, 7.94f), new Vector3(4.5f, 2.2f, 0.14f), Vector3.forward, 0f);
            });
            Escena("06_Misiones/Escenas/Misiones", "Misiones", go => { go.AddComponent<Proyecto.Misiones.GestorMisiones>(); go.AddComponent<Proyecto.Misiones.LlamadaBomberos>(); });
            Escena("07_Interfaz/Escenas/Interfaz", "Interfaz", go =>
            {
                go.AddComponent<Proyecto.Interfaz.HUD>();
                go.AddComponent<Proyecto.Interfaz.PantallaResultados>();
            });

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(R + "/00_Raiz/Escenas/Raiz.unity", OpenSceneMode.Single);
            Debug.Log("Simulacro montado. Abrir Raiz.unity y presionar Play.");
        }

        static void Aura(Material m, float ancho, int canales, CompareFunction prueba, StencilOp op, int cola)
        {
            m.SetFloat("_Ancho", ancho);
            m.SetColor("_Color", new Color(1f, 0.82f, 0.15f, 0.95f));
            m.SetFloat("_Canales", canales);
            m.SetFloat("_Prueba", (float)prueba);
            m.SetFloat("_Operacion", (float)op);
            m.renderQueue = cola;
        }

        static void Salto(Transform padre, Vector3 pos, Vector3 tamano, Vector3 afuera, float giroLetrero)
        {
            var go = new GameObject("SaltoBalcon");
            go.transform.SetParent(padre);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = tamano;
            go.AddComponent<SaltoBalcon>().haciaAfuera = afuera;
            var letrero = Utiles.Letrero(go.transform, "SALTO DE EMERGENCIA", Vector3.up * 0.1f - afuera * 0.1f, 1.4f, new Color(1f, 0.85f, 0.1f));
            letrero.transform.rotation = Quaternion.Euler(0f, giroLetrero, 0f);
        }

        static void Escena(string rel, string nombre, System.Action<GameObject> llenar)
        {
            var escena = EditorSceneManager.OpenScene(R + "/" + rel + ".unity", OpenSceneMode.Single);
            foreach (var viejo in escena.GetRootGameObjects()) Object.DestroyImmediate(viejo);
            var go = new GameObject(nombre);
            SceneManager.MoveGameObjectToScene(go, escena);
            llenar(go);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }

        static Material Material(string ruta, Shader shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string nombre, Color color, Color? emision = null)
        {
            var m = Material($"{MATS}/{nombre}.mat", Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.2f);
            m.enableInstancing = true;
            if (emision.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emision.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }

        static Material Particula(string nombre, Texture2D textura, bool aditiva)
        {
            var m = Material($"{MATS}/{nombre}.mat", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", textura);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", aditiva ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(aditiva ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        static Texture2D TexturaSuave()
        {
            const string ruta = MATS + "/Suave.png";
            if (!System.IO.File.Exists(ruta))
            {
                var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                        float a = Mathf.Clamp01(1f - d);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                    }
                System.IO.File.WriteAllBytes(ruta, t.EncodeToPNG());
                AssetDatabase.ImportAsset(ruta);
                var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }
    }
}
