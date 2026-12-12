// Generador del edificio 236 de la FICCT con primitivas.
// Crea los materiales, los prefabs (mobiliario, puertas, escaleras, salidas, ambientes, pisos, patio y límites)
// y monta la escena 02_Edificio/Escenas/Edificio.unity.
// Medidas y plano: docs/EDIFICIO.md. Menú: Proyecto > Edificio.
// Es solo una herramienta de editor: no forma parte del juego compilado.
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Proyecto.Edificio.Herramientas
{
    public static class GeneradorEdificio
    {
        // ------------------------------------------------------------------ medidas (metros)
        public const float H = 3.6f;          // altura entre pisos
        public const float LOSA = 0.3f;       // espesor de losa
        public const float MURO = 0.2f;       // espesor de muro interior
        public const float HM = H - LOSA;     // alto libre de muro: 3.3
        public const float X0 = -30f, X1 = 30f, Z0 = -8f, Z1 = 8f;   // X0: comienzo del núcleo
        public const float XF = -38f;         // frente del edificio: bloque del frente (pórtico abierto) de XF a X0
        const float XB = -34.5f;              // fondo de los bloques grises de las esquinas del frente
        const float ZB = 6.4f;                // los bloques grises ocupan |Z| de ZB a 8
        // Hall del frente según el croquis del usuario (05/12/2026): la escalera está del lado de la cancha, entre la sala de docentes
        // y la guardia, y se baja de frente a los ascensores, que están del lado del estacionamiento.
        const float XE0 = -27.5f, XE1 = -20.1f; // escalera en U: franja en X (dos tramos anchos)
        const float ZE = 3.6f;                  // pie de la escalera; sube hacia la fachada este (Z = 7,8)
        const float XD = -35f, XDM = -31.55f;   // salas de docentes (son dos): muro del frente y muro que las separa
        const float XA0 = -26f, XA1 = -22f;     // caja gris de los ascensores (Z de -5,1 a ZA)
        const float ZA = -2.3f;                 // cara de la caja de los ascensores que da al hall: las puertas miran a +Z
        public const float XN = -20f;         // fin del núcleo (escalera, ascensores, baños)
        public const float M = 50f / 6f;      // ancho de módulo de aula: 8.33
        public const float PZ = 1.4f;         // medio ancho del pasillo
        public const float ZG = -5f;          // muro de oficinas hacia la galería (planta baja)
        const float TE = 0.22f;               // espesor de muro exterior (sobresale 2 cm de la losa)
        const float W = M - 0.2f;             // ancho interior de aula
        const float D = 6.2f;                 // fondo interior de aula
        const float DPB = 3.3f;               // fondo interior de oficina de planta baja

        const string RAIZ = "Assets/_Proyecto/02_Edificio";
        const string RMAT = RAIZ + "/Materiales";
        const string RPRE = RAIZ + "/Prefabs";
        const string ESCENA = RAIZ + "/Escenas/Edificio.unity";

        static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        // ------------------------------------------------------------------ menú
        [MenuItem("Proyecto/Edificio/Generar todo")]
        public static void GenerarTodo()
        {
            materiales.Clear();
            prefabs.Clear();
            PrepararEscena();
            CrearMateriales();
            CrearMobiliario();
            CrearPuertas();
            CrearEscaleras();
            CrearSalidas();
            CrearEstructura();
            CrearAmbientes();
            CrearPisos();
            CrearExterior();
            MontarEscena();
            // Prefabs de versiones anteriores del generador que ya no se usan (van a la papelera)
            QuitarPrefab("Escaleras/Escalera_Emergencia");
            QuitarPrefab("Salidas/Salida_Posterior");
            AssetDatabase.SaveAssets();
            Debug.Log("Edificio 236 generado.");
        }

        static void QuitarPrefab(string rel)
        {
            string ruta = RPRE + "/" + rel + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ruta) != null) AssetDatabase.MoveAssetToTrash(ruta);
        }

        [MenuItem("Proyecto/Edificio/Solo montar escena")]
        public static void SoloMontarEscena()
        {
            PrepararEscena();
            MontarEscena();
        }

        static void PrepararEscena()
        {
            var esc = EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            foreach (var go in esc.GetRootGameObjects()) Object.DestroyImmediate(go);
            if (!AssetDatabase.IsValidFolder(RPRE + "/Mobiliario")) AssetDatabase.CreateFolder(RPRE, "Mobiliario");
        }

        // ------------------------------------------------------------------ materiales
        static Color C(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static void Mat(string n, string hex, float suave = 0.2f, float metal = 0f, float alfa = 1f, Color? emision = null)
        {
            string ruta = $"{RMAT}/{n}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = sh;
            var c = C(hex);
            c.a = alfa;
            bool tr = alfa < 1f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", suave);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Surface", tr ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", tr ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", tr ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", tr ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", tr ? 0f : 1f);
            m.SetOverrideTag("RenderType", tr ? "Transparent" : "Opaque");
            m.renderQueue = tr ? (int)RenderQueue.Transparent : -1;
            if (tr) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("DepthOnly", !tr);
            m.SetShaderPassEnabled("ShadowCaster", !tr);
            if (emision.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emision.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
            materiales[n] = m;
        }

        static Material Mt(string n)
        {
            if (materiales.TryGetValue(n, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>($"{RMAT}/{n}.mat");
            if (m == null) Debug.LogWarning("Falta el material " + n);
            materiales[n] = m;
            return m;
        }

        public static void CrearMateriales()
        {
            // Estructura
            Mat("ConcretoBlanco", "#E6E4DF", 0.15f);
            Mat("ParedInterior", "#EEEBE3", 0.1f);
            Mat("GrisOscuro", "#3E4145", 0.15f);
            Mat("PisoCeramica", "#E0DED8", 0.55f);
            Mat("Cielorraso", "#F3F3F0", 0.05f);
            Mat("Granito", "#8B8580", 0.6f);
            // Aberturas
            Mat("Vidrio", "#9FC3CF", 0.92f, 0f, 0.28f);
            Mat("VidrioEsmerilado", "#E3ECEF", 0.5f, 0f, 0.8f);
            Mat("Aluminio", "#B9BCC0", 0.6f, 0.7f);
            Mat("MaderaOscura", "#4A2E1C", 0.35f);
            Mat("Beige", "#CDBB98", 0.5f, 0.3f);
            // Colores de carrera
            Mat("PanelVerde", "#2E8B3E", 0.3f);
            Mat("PanelTeal", "#0E8C8C", 0.3f);
            Mat("PanelAzul", "#1F4FA8", 0.3f);
            Mat("PanelRojo", "#B52323", 0.3f);
            Mat("PanelLima", "#9BC53D", 0.2f);
            Mat("Mural", "#D98E2B", 0.2f);
            Mat("AzulBlindex", "#2D5C8F", 0.85f, 0.25f);
            // Mobiliario
            Mat("PlasticoAzul", "#1E3F8C", 0.4f);
            Mat("MesaBlanca", "#F4F4F2", 0.4f);
            Mat("Pizarra", "#FBFBFB", 0.8f);
            Mat("Cortina", "#1C2348", 0.1f);
            Mat("Locker", "#8A9097", 0.4f, 0.5f);
            Mat("MetalGris", "#6E7276", 0.45f, 0.6f);
            Mat("MetalNegro", "#1E1F21", 0.4f, 0.5f);
            Mat("MaderaClara", "#9A6B3F", 0.35f);
            Mat("Pantalla", "#10161F", 0.85f, 0f, 1f, new Color(0.05f, 0.12f, 0.25f));
            Mat("PlasticoNegro", "#202224", 0.35f);
            Mat("BlancoAire", "#F0F0EE", 0.4f);
            Mat("Tela", "#6B6F78", 0.05f);
            Mat("Naranja", "#E07B22", 0.4f);
            // Seguridad
            Mat("RojoIncendio", "#C8161D", 0.5f, 0.2f);
            // Exterior
            Mat("Adoquin", "#9E4A36", 0.15f);
            Mat("Pasto", "#4E7A32", 0.05f);
            Mat("Tierra", "#5A4330", 0.05f);
            Mat("Concreto", "#A9A8A3", 0.1f);
            Mat("Asfalto", "#35373A", 0.1f);
            Mat("Hojas", "#3B6E2A", 0.1f);
            Mat("Tronco", "#5B4632", 0.1f);
            Mat("Amarillo", "#E8C21A", 0.3f);
            Mat("AzulDiscapacitado", "#2457B5", 0.2f);
            Mat("LineaBlanca", "#F2F2F2", 0.2f);
            Mat("VerdeEncuentro", "#2FA84F", 0.2f);
            Mat("TechoMetal", "#B4B8BC", 0.55f, 0.6f);
            Mat("TechoAzul", "#3A72AD", 0.45f, 0.4f);
            Mat("Malla", "#3C4043", 0.3f, 0.5f, 0.45f);
            Mat("CanchaPiso", "#3D6E8F", 0.3f);
            Mat("Agua", "#3E6A73", 0.9f, 0f, 0.7f);
            Mat("BanderaRoja", "#D52B1E", 0.2f);
            Mat("BanderaAmarilla", "#F9E300", 0.2f);
            Mat("BanderaVerde", "#007934", 0.2f);
            Mat("Blanco", "#FFFFFF", 0.2f);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ utilidades de geometría
        static Transform G(Transform p, string n, float x = 0f, float y = 0f, float z = 0f, float rotY = 0f)
        {
            var t = new GameObject(n).transform;
            if (p != null) t.SetParent(p, false);
            t.localPosition = new Vector3(x, y, z);
            t.localRotation = Quaternion.Euler(0f, rotY, 0f);
            return t;
        }

        static void Pintar(GameObject go, string mat)
        {
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mt(mat);
            if (mat.StartsWith("Vidrio") || mat == "Malla" || mat == "Agua")
                r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Caja por centro y tamaño
        static GameObject B(Transform p, string n, Vector3 c, Vector3 s, string mat, bool col = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(p, false);
            go.transform.localPosition = c;
            go.transform.localScale = s;
            Pintar(go, mat);
            if (!col) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // Caja por dos esquinas opuestas
        static GameObject BB(Transform p, string n, float xa, float ya, float za, float xb, float yb, float zb, string mat, bool col = true)
        {
            var a = new Vector3(Mathf.Min(xa, xb), Mathf.Min(ya, yb), Mathf.Min(za, zb));
            var b = new Vector3(Mathf.Max(xa, xb), Mathf.Max(ya, yb), Mathf.Max(za, zb));
            return B(p, n, (a + b) * 0.5f, b - a, mat, col);
        }

        static GameObject Cil(Transform p, string n, float x, float y, float z, float diam, float alto, string mat, bool col = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = n;
            go.transform.SetParent(p, false);
            go.transform.localPosition = new Vector3(x, y + alto * 0.5f, z);
            go.transform.localScale = new Vector3(diam, alto * 0.5f, diam);
            Pintar(go, mat);
            if (!col) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Esf(Transform p, string n, Vector3 c, Vector3 s, string mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = n;
            go.transform.SetParent(p, false);
            go.transform.localPosition = c;
            go.transform.localScale = s;
            Pintar(go, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // Caja alargada entre dos puntos (pasamanos y paneles inclinados)
        static GameObject Barra(Transform p, string n, Vector3 a, Vector3 b, float ancho, float alto, string mat, bool col = true)
        {
            var d = b - a;
            var go = B(p, n, (a + b) * 0.5f, new Vector3(d.magnitude, alto, ancho), mat, col);
            go.transform.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
            return go;
        }

        static void Col(Transform t, Vector3 c, Vector3 s)
        {
            var bc = t.gameObject.AddComponent<BoxCollider>();
            bc.center = c;
            bc.size = s;
        }

        static void Baranda(Transform p, string n, Vector3 a, Vector3 b, float alto, string matPanel, string matRiel)
        {
            var g = G(p, n);
            var m = Vector3.up * (alto * 0.5f);
            Barra(g, "Panel", a + m, b + m, 0.03f, alto * 0.88f, matPanel, true);
            Barra(g, "Pasamanos", a + Vector3.up * alto, b + Vector3.up * alto, 0.07f, 0.05f, matRiel, false);
            B(g, "Poste_A", a + m, new Vector3(0.05f, alto, 0.05f), matRiel, false);
            B(g, "Poste_B", b + m, new Vector3(0.05f, alto, 0.05f), matRiel, false);
        }

        static TextMeshPro Texto(Transform p, string n, string s, Vector3 pos, float rotY, float tam, Color color, float ancho, float alto)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            var t = go.AddComponent<TextMeshPro>();
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            t.text = s;
            t.color = color;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMax = tam;
            t.fontSizeMin = tam * 0.2f;
            t.fontSize = tam;
            t.rectTransform.sizeDelta = new Vector2(ancho, alto);
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        // Vector según el eje del muro: a = coordenada a lo largo, b = coordenada fija
        static Vector3 V(bool enZ, float a, float y, float b) => enZ ? new Vector3(b, y, a) : new Vector3(a, y, b);
        static Vector3 S(bool enZ, float la, float ly, float lb) => enZ ? new Vector3(lb, ly, la) : new Vector3(la, ly, lb);

        struct Hueco
        {
            public float c, w, y0, y1;
            public Hueco(float c, float w, float y0, float y1) { this.c = c; this.w = w; this.y0 = y0; this.y1 = y1; }
        }

        delegate void Pieza(float a, float b, float ya, float yb, int i);

        // Divide un muro en tramos macizos alrededor de los huecos (que no deben superponerse)
        static void Tramos(float a, float b, float h, Hueco[] hs, Pieza f)
        {
            var lista = new List<Hueco>(hs ?? new Hueco[0]);
            lista.Sort((u, v) => u.c.CompareTo(v.c));
            float cur = a;
            int i = 0;
            foreach (var u in lista)
            {
                float ha = u.c - u.w / 2f, hb = u.c + u.w / 2f;
                if (ha > cur + 0.01f) f(cur, ha, 0f, h, i++);
                if (u.y0 > 0.01f) f(ha, hb, 0f, u.y0, i++);
                if (u.y1 < h - 0.01f) f(ha, hb, u.y1, h, i++);
                cur = hb;
            }
            if (b > cur + 0.01f) f(cur, b, 0f, h, i++);
        }

        // Muro paralelo a X (enZ = false, fijo = z) o a Z (enZ = true, fijo = x)
        static void Muro(Transform p, string n, bool enZ, float fijo, float a0, float a1, float y, float h, string mat, float t, params Hueco[] hs)
        {
            var g = G(p, n);
            Tramos(a0, a1, h, hs, (a, b, ya, yb, i) =>
            {
                var q0 = V(enZ, a, y + ya, fijo - t / 2f);
                var q1 = V(enZ, b, y + yb, fijo + t / 2f);
                BB(g, n + "_" + i, q0.x, q0.y, q0.z, q1.x, q1.y, q1.z, mat);
            });
        }

        // Muro exterior: cubre también el canto de la losa (salvo en planta baja)
        static void MuroExt(Transform p, string n, bool enZ, float fijo, float a0, float a1, string mat, bool pb, params Hueco[] hs)
        {
            Muro(p, n, enZ, fijo, a0, a1, 0f, HM, mat, TE, hs);
            if (!pb)
            {
                var q0 = V(enZ, a0, -LOSA, fijo - TE / 2f);
                var q1 = V(enZ, a1, 0f, fijo + TE / 2f);
                BB(p, n + "_Canto", q0.x, q0.y, q0.z, q1.x, q1.y, q1.z, mat);
            }
        }

        static void Ventana(Transform p, string n, bool enZ, float fijo, float c, float w, float ya, float yb, string vidrio, float div = 1.4f)
        {
            var g = G(p, n);
            B(g, "Vidrio", V(enZ, c, (ya + yb) / 2f, fijo), S(enZ, w, yb - ya, 0.02f), vidrio);
            B(g, "MarcoInf", V(enZ, c, ya + 0.025f, fijo), S(enZ, w, 0.05f, 0.1f), "Aluminio", false);
            B(g, "MarcoSup", V(enZ, c, yb - 0.025f, fijo), S(enZ, w, 0.05f, 0.1f), "Aluminio", false);
            int nd = Mathf.Max(1, Mathf.RoundToInt(w / div));
            for (int i = 0; i <= nd; i++)
                B(g, "Parante_" + i, V(enZ, c - w / 2f + w * i / nd, (ya + yb) / 2f, fijo), S(enZ, 0.05f, yb - ya, 0.1f), "Aluminio", false);
        }

        static void Losa(Transform p, string n, float xa, float za, float xb, float zb, string matSup = "PisoCeramica")
        {
            BB(p, n + "_Piso", xa, -0.05f, za, xb, 0f, zb, matSup);
            BB(p, n + "_Cielo", xa, -LOSA, za, xb, -0.05f, zb, "Cielorraso");
        }

        // ------------------------------------------------------------------ prefabs
        static GameObject P(string rel)
        {
            if (prefabs.TryGetValue(rel, out var go) && go != null) return go;
            go = AssetDatabase.LoadAssetAtPath<GameObject>($"{RPRE}/{rel}.prefab");
            if (go == null) Debug.LogError("Falta el prefab " + rel);
            prefabs[rel] = go;
            return go;
        }

        static GameObject Inst(GameObject prefab, Transform p, float x, float y, float z, float rotY, string nombre = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, p);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            if (nombre != null) go.name = nombre;
            return go;
        }

        static GameObject Guardar(GameObject go, string rel)
        {
            MarcarEstatico(go);
            var pf = PrefabUtility.SaveAsPrefabAsset(go, $"{RPRE}/{rel}.prefab");
            Object.DestroyImmediate(go);
            prefabs[rel] = pf;
            return pf;
        }

        static GameObject Guardar(Transform t, string rel) => Guardar(t.gameObject, rel);

        // Estático para batching, salvo las hojas de puerta (se moverán) y los textos
        static void MarcarEstatico(GameObject raiz)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) continue;
                if (t.GetComponent<TMP_Text>() != null || EsMovil(t)) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        static bool EsMovil(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("Hoja")) return true;
            return false;
        }

        // ------------------------------------------------------------------ mobiliario
        // Convención: lo que va contra un muro tiene el frente hacia +Z y la espalda en z = 0.
        // La silla mira hacia -X (respaldo en +X). El escritorio se usa desde +X.
        public static void CrearMobiliario()
        {
            var t = G(null, "Silla");
            B(t, "Asiento", new Vector3(0f, 0.45f, 0f), new Vector3(0.44f, 0.04f, 0.44f), "PlasticoAzul", false);
            B(t, "Respaldo", new Vector3(0.21f, 0.72f, 0f), new Vector3(0.04f, 0.42f, 0.42f), "PlasticoAzul", false);
            B(t, "PatasIzq", new Vector3(0f, 0.215f, -0.2f), new Vector3(0.4f, 0.43f, 0.025f), "MetalNegro", false);
            B(t, "PatasDer", new Vector3(0f, 0.215f, 0.2f), new Vector3(0.4f, 0.43f, 0.025f), "MetalNegro", false);
            Guardar(t, "Mobiliario/Silla");

            t = G(null, "MesaDoble");
            B(t, "Tablero", new Vector3(0f, 0.735f, 0f), new Vector3(0.6f, 0.03f, 1.2f), "MesaBlanca", false);
            B(t, "PataIzq", new Vector3(0f, 0.36f, -0.56f), new Vector3(0.5f, 0.72f, 0.04f), "MetalNegro", false);
            B(t, "PataDer", new Vector3(0f, 0.36f, 0.56f), new Vector3(0.5f, 0.72f, 0.04f), "MetalNegro", false);
            Col(t, new Vector3(0f, 0.375f, 0f), new Vector3(0.6f, 0.75f, 1.2f));
            Guardar(t, "Mobiliario/MesaDoble");

            t = G(null, "Escritorio");
            B(t, "Tablero", new Vector3(0f, 0.735f, 0f), new Vector3(0.7f, 0.03f, 1.4f), "MaderaClara", false);
            B(t, "Frente", new Vector3(-0.33f, 0.42f, 0f), new Vector3(0.03f, 0.6f, 1.36f), "MaderaClara", false);
            B(t, "LadoIzq", new Vector3(0f, 0.36f, -0.68f), new Vector3(0.68f, 0.72f, 0.03f), "MaderaClara", false);
            B(t, "LadoDer", new Vector3(0f, 0.36f, 0.68f), new Vector3(0.68f, 0.72f, 0.03f), "MaderaClara", false);
            Col(t, new Vector3(0f, 0.375f, 0f), new Vector3(0.7f, 0.75f, 1.4f));
            Guardar(t, "Mobiliario/Escritorio");

            t = G(null, "Pizarra");
            B(t, "Superficie", new Vector3(0f, 1.5f, 0.015f), new Vector3(3.6f, 1.2f, 0.03f), "Pizarra", false);
            B(t, "MarcoSup", new Vector3(0f, 2.12f, 0.02f), new Vector3(3.68f, 0.04f, 0.04f), "Aluminio", false);
            B(t, "MarcoInf", new Vector3(0f, 0.88f, 0.02f), new Vector3(3.68f, 0.04f, 0.04f), "Aluminio", false);
            B(t, "MarcoIzq", new Vector3(-1.82f, 1.5f, 0.02f), new Vector3(0.04f, 1.28f, 0.04f), "Aluminio", false);
            B(t, "MarcoDer", new Vector3(1.82f, 1.5f, 0.02f), new Vector3(0.04f, 1.28f, 0.04f), "Aluminio", false);
            B(t, "Bandeja", new Vector3(0f, 0.87f, 0.06f), new Vector3(1.4f, 0.03f, 0.08f), "Aluminio", false);
            Guardar(t, "Mobiliario/Pizarra");

            t = G(null, "Proyector");   // origen en el cielorraso
            B(t, "Barra", new Vector3(0f, -0.2f, 0f), new Vector3(0.04f, 0.4f, 0.04f), "MetalNegro", false);
            B(t, "Cuerpo", new Vector3(0f, -0.46f, 0f), new Vector3(0.36f, 0.12f, 0.3f), "BlancoAire", false);
            B(t, "Lente", new Vector3(-0.19f, -0.46f, 0.06f), new Vector3(0.03f, 0.07f, 0.07f), "PlasticoNegro", false);
            Guardar(t, "Mobiliario/Proyector");

            t = G(null, "PC");          // origen sobre el tablero; la pantalla mira a +X
            B(t, "Pie", new Vector3(-0.12f, 0.01f, 0f), new Vector3(0.18f, 0.02f, 0.2f), "PlasticoNegro", false);
            B(t, "Cuello", new Vector3(-0.15f, 0.12f, 0f), new Vector3(0.03f, 0.2f, 0.05f), "PlasticoNegro", false);
            B(t, "Monitor", new Vector3(-0.13f, 0.36f, 0f), new Vector3(0.04f, 0.33f, 0.54f), "PlasticoNegro", false);
            B(t, "Pantalla", new Vector3(-0.108f, 0.36f, 0f), new Vector3(0.006f, 0.29f, 0.5f), "Pantalla", false);
            B(t, "Teclado", new Vector3(0.12f, 0.01f, 0f), new Vector3(0.15f, 0.02f, 0.44f), "PlasticoNegro", false);
            B(t, "Raton", new Vector3(0.12f, 0.012f, 0.32f), new Vector3(0.1f, 0.025f, 0.06f), "PlasticoNegro", false);
            B(t, "CPU", new Vector3(-0.05f, -0.54f, 0.4f), new Vector3(0.4f, 0.42f, 0.18f), "PlasticoNegro", false);
            Guardar(t, "Mobiliario/PC");

            t = G(null, "Locker");
            B(t, "Cuerpo", new Vector3(0f, 0.9f, 0.225f), new Vector3(0.9f, 1.8f, 0.45f), "Locker");
            for (int c = 0; c < 3; c++)
                for (int f = 0; f < 2; f++)
                {
                    B(t, $"Puerta_{c}_{f}", new Vector3(-0.3f + 0.3f * c, 0.45f + 0.9f * f, 0.452f), new Vector3(0.27f, 0.84f, 0.006f), "MetalGris", false);
                    B(t, $"Manija_{c}_{f}", new Vector3(-0.2f + 0.3f * c, 0.5f + 0.9f * f, 0.46f), new Vector3(0.02f, 0.08f, 0.015f), "MetalNegro", false);
                }
            Guardar(t, "Mobiliario/Locker");

            t = G(null, "Banca");
            B(t, "Asiento", new Vector3(0f, 0.44f, 0f), new Vector3(1.6f, 0.05f, 0.42f), "MaderaClara", false);
            B(t, "PataIzq", new Vector3(-0.65f, 0.21f, 0f), new Vector3(0.05f, 0.42f, 0.38f), "MetalNegro", false);
            B(t, "PataDer", new Vector3(0.65f, 0.21f, 0f), new Vector3(0.05f, 0.42f, 0.38f), "MetalNegro", false);
            Col(t, new Vector3(0f, 0.235f, 0f), new Vector3(1.6f, 0.47f, 0.42f));
            Guardar(t, "Mobiliario/Banca");

            t = G(null, "GabineteIncendio");
            B(t, "Caja", new Vector3(0f, 1.35f, 0.11f), new Vector3(0.75f, 0.9f, 0.22f), "RojoIncendio");
            B(t, "Vidrio", new Vector3(0f, 1.38f, 0.222f), new Vector3(0.6f, 0.7f, 0.006f), "Vidrio", false);
            B(t, "Manguera", new Vector3(0f, 1.35f, 0.12f), new Vector3(0.5f, 0.5f, 0.12f), "RojoIncendio", false);
            B(t, "Tubo", new Vector3(0.3f, 2.55f, 0.06f), new Vector3(0.07f, 1.5f, 0.07f), "RojoIncendio", false);
            B(t, "TuboTecho", new Vector3(-0.95f, 3.2f, 0.06f), new Vector3(2.6f, 0.07f, 0.07f), "RojoIncendio", false);
            Guardar(t, "Mobiliario/GabineteIncendio");

            t = G(null, "AireSplit");   // origen en el centro del equipo
            B(t, "Cuerpo", new Vector3(0f, 0f, 0.11f), new Vector3(0.9f, 0.3f, 0.22f), "BlancoAire", false);
            B(t, "Rejilla", new Vector3(0f, -0.1f, 0.222f), new Vector3(0.8f, 0.04f, 0.006f), "PlasticoNegro", false);
            Guardar(t, "Mobiliario/AireSplit");

            t = G(null, "AireSplitExterior");
            B(t, "Cuerpo", new Vector3(0f, 0.275f, 0.15f), new Vector3(0.8f, 0.55f, 0.3f), "BlancoAire", false);
            var v = Cil(t, "Ventilador", 0f, 0f, 0f, 0.42f, 0.01f, "PlasticoNegro", false);
            v.transform.localPosition = new Vector3(-0.1f, 0.275f, 0.302f);
            v.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Guardar(t, "Mobiliario/AireSplitExterior");

            t = G(null, "Estante");
            B(t, "Cuerpo", new Vector3(0f, 1.0f, 0.175f), new Vector3(1.0f, 2.0f, 0.35f), "MaderaClara");
            string[] lomos = { "PanelAzul", "PanelRojo", "PanelVerde", "Beige" };
            for (int i = 0; i < 4; i++)
                B(t, "Libros_" + i, new Vector3(0f, 0.3f + 0.45f * i, 0.3f), new Vector3(0.85f, 0.28f, 0.1f), lomos[i], false);
            Guardar(t, "Mobiliario/Estante");

            t = G(null, "Sofa");
            B(t, "Base", new Vector3(0f, 0.22f, 0f), new Vector3(1.8f, 0.44f, 0.8f), "Tela", false);
            B(t, "Respaldo", new Vector3(0f, 0.6f, -0.3f), new Vector3(1.8f, 0.5f, 0.2f), "Tela", false);
            B(t, "BrazoIzq", new Vector3(-0.85f, 0.5f, 0f), new Vector3(0.12f, 0.3f, 0.8f), "Tela", false);
            B(t, "BrazoDer", new Vector3(0.85f, 0.5f, 0f), new Vector3(0.12f, 0.3f, 0.8f), "Tela", false);
            Col(t, new Vector3(0f, 0.43f, 0f), new Vector3(1.8f, 0.86f, 0.8f));
            Guardar(t, "Mobiliario/Sofa");

            t = G(null, "BrazoRobotico");   // origen sobre la mesa
            Cil(t, "Base", 0f, 0f, 0f, 0.3f, 0.08f, "MetalGris", false);
            Cil(t, "Columna", 0f, 0.08f, 0f, 0.14f, 0.32f, "Naranja", false);
            Barra(t, "Brazo1", new Vector3(0f, 0.4f, 0f), new Vector3(0.25f, 0.65f, 0f), 0.09f, 0.09f, "Naranja", false);
            Barra(t, "Brazo2", new Vector3(0.25f, 0.65f, 0f), new Vector3(0.45f, 0.5f, 0f), 0.07f, 0.07f, "Naranja", false);
            B(t, "Pinza", new Vector3(0.47f, 0.45f, 0f), new Vector3(0.05f, 0.1f, 0.08f), "MetalNegro", false);
            Guardar(t, "Mobiliario/BrazoRobotico");

            t = G(null, "MesaRedonda");
            Cil(t, "Tablero", 0f, 0.72f, 0f, 1.1f, 0.03f, "MesaBlanca", false);
            Cil(t, "Pie", 0f, 0f, 0f, 0.1f, 0.72f, "MetalNegro", false);
            Cil(t, "Base", 0f, 0f, 0f, 0.5f, 0.03f, "MetalNegro", false);
            Col(t, new Vector3(0f, 0.375f, 0f), new Vector3(0.9f, 0.75f, 0.9f));
            Guardar(t, "Mobiliario/MesaRedonda");

            ArmarBancaListones("BancaLarga", 4f, 3);   // bancas sueltas del hall del frente
            ArmarBancaListones("BancaPared", 6f, 4);   // la que va pegada al muro de las salas de docentes
        }

        // Banca de listones de madera con patas de metal, a lo largo de X
        static void ArmarBancaListones(string nombre, float largo, int apoyos)
        {
            var t = G(null, nombre);
            float m = largo / 2f;
            for (int i = 0; i < 4; i++)
                BB(t, "Liston_" + i, -m, 0.42f, -0.21f + i * 0.11f, m, 0.46f, -0.13f + i * 0.11f, "MaderaOscura", false);
            for (int i = 0; i < apoyos; i++)
            {
                float x = -m + 0.3f + i * (largo - 0.6f) / (apoyos - 1);
                BB(t, "PataA_" + i, x - 0.03f, 0f, -0.2f, x + 0.03f, 0.42f, -0.16f, "MetalGris", false);
                BB(t, "PataB_" + i, x - 0.03f, 0f, 0.16f, x + 0.03f, 0.42f, 0.2f, "MetalGris", false);
                BB(t, "Travesano_" + i, x - 0.03f, 0.38f, -0.2f, x + 0.03f, 0.42f, 0.2f, "MetalGris", false);
            }
            Col(t, new Vector3(0f, 0.23f, 0f), new Vector3(largo, 0.46f, 0.44f));
            Guardar(t, "Mobiliario/" + nombre);
        }

        // ------------------------------------------------------------------ puertas
        // Origen al pie del hueco; el hueco va a lo largo de X y las hojas abren hacia +Z.
        // Las hojas giran en su bisagra (Hoja_Izq, Hoja_Der u Hoja) y se generan abiertas.
        public static void CrearPuertas()
        {
            Guardar(ArmarPuertaDoble("Puerta_Aula", 1.6f, 2.2f, false), "Puertas/Puerta_Aula");
            Guardar(ArmarPuertaDoble("Puerta_Vidrio_Doble", 2.4f, 2.4f, true), "Puertas/Puerta_Vidrio_Doble");
            Guardar(ArmarPuertaSimple("Puerta_Simple", 1.0f, 2.1f, "MaderaOscura", false), "Puertas/Puerta_Simple");
            Guardar(ArmarPuertaSimple("Puerta_Emergencia", 1.4f, 2.2f, "MetalGris", true), "Puertas/Puerta_Emergencia");
        }

        static void Marco(Transform r, float w, float h, float m, float t, string mat)
        {
            BB(r, "MarcoIzq", -w / 2f, 0f, -t / 2f, -w / 2f + m, h, t / 2f, mat);
            BB(r, "MarcoDer", w / 2f - m, 0f, -t / 2f, w / 2f, h, t / 2f, mat);
            BB(r, "MarcoSup", -w / 2f, h - m, -t / 2f, w / 2f, h, t / 2f, mat);
        }

        static GameObject ArmarPuertaDoble(string n, float w, float h, bool vidrio)
        {
            var r = G(null, n);
            const float m = 0.06f;
            Marco(r, w, h, m, 0.24f, vidrio ? "Aluminio" : "MaderaOscura");
            float hw = w / 2f - m, hh = h - m - 0.01f;
            var izq = G(r, "Hoja_Izq", -w / 2f + m, 0f, 0f);
            Hoja(izq, hw, hh, 1f, vidrio);
            var der = G(r, "Hoja_Der", w / 2f - m, 0f, 0f);
            Hoja(der, hw, hh, -1f, vidrio);
            izq.localRotation = Quaternion.Euler(0f, -90f, 0f);
            der.localRotation = Quaternion.Euler(0f, 90f, 0f);
            return r.gameObject;
        }

        // Hoja con la bisagra en el origen, que se extiende hacia s·X
        static void Hoja(Transform h, float w, float alto, float s, bool vidrio)
        {
            const float e = 0.05f;
            if (vidrio)
            {
                BB(h, "Montante1", 0f, 0.01f, -e / 2f, s * 0.07f, alto, e / 2f, "Aluminio");
                BB(h, "Montante2", s * (w - 0.07f), 0.01f, -e / 2f, s * w, alto, e / 2f, "Aluminio");
                BB(h, "Zocalo", s * 0.07f, 0.01f, -e / 2f, s * (w - 0.07f), 0.2f, e / 2f, "Aluminio");
                BB(h, "Cabezal", s * 0.07f, alto - 0.07f, -e / 2f, s * (w - 0.07f), alto, e / 2f, "Aluminio");
                BB(h, "Vidrio", s * 0.07f, 0.2f, -0.01f, s * (w - 0.07f), alto - 0.07f, 0.01f, "Vidrio");
                BB(h, "Barra", s * 0.15f, 1.0f, e / 2f, s * (w - 0.15f), 1.05f, e / 2f + 0.05f, "Aluminio", false);
            }
            else
            {
                const float y0 = 1.25f, y1 = 1.95f, l = 0.14f;
                BB(h, "Inferior", 0f, 0.01f, -e / 2f, s * w, y0, e / 2f, "MaderaOscura");
                BB(h, "Superior", 0f, y1, -e / 2f, s * w, alto, e / 2f, "MaderaOscura");
                BB(h, "Larguero1", 0f, y0, -e / 2f, s * l, y1, e / 2f, "MaderaOscura");
                BB(h, "Larguero2", s * (w - l), y0, -e / 2f, s * w, y1, e / 2f, "MaderaOscura");
                BB(h, "Vidrio", s * l, y0, -0.01f, s * (w - l), y1, 0.01f, "Vidrio");
                BB(h, "Manija", s * (w - 0.1f), 1.0f, -e / 2f - 0.04f, s * (w - 0.06f), 1.04f, e / 2f + 0.04f, "Aluminio", false);
            }
        }

        static GameObject ArmarPuertaSimple(string n, float w, float h, string mat, bool emergencia)
        {
            var r = G(null, n);
            const float m = 0.06f, e = 0.05f;
            Marco(r, w, h, m, 0.24f, emergencia ? "MetalGris" : "MaderaOscura");
            float hw = w - 2f * m, hh = h - m - 0.01f;
            var hoja = G(r, "Hoja", w / 2f - m, 0f, 0f);   // bisagra a la derecha
            BB(hoja, "Panel", 0f, 0.01f, -e / 2f, -hw, hh, e / 2f, mat);
            if (emergencia)
                BB(hoja, "BarraAntipanico", -0.1f, 0.95f, -e / 2f - 0.06f, -(hw - 0.1f), 1.02f, -e / 2f, "Aluminio", false);
            else
                BB(hoja, "Manija", -(hw - 0.06f), 1.0f, -e / 2f - 0.04f, -(hw - 0.1f), 1.04f, e / 2f + 0.04f, "Aluminio", false);
            hoja.localRotation = Quaternion.Euler(0f, 90f, 0f);
            return r.gameObject;
        }

        // ------------------------------------------------------------------ escaleras
        // El edificio tiene una sola escalera (la principal en U, junto al frente)
        public static void CrearEscaleras()
        {
            Guardar(ArmarEscaleraU(), "Escaleras/Escalera_U");
        }

        // Un tramo completo entre dos pisos (3,6 m). Origen en el centro de la planta de la escalera,
        // que mide 5,6 × 7,4 m. El rellano de llegada (x de 1,4 a 2,8) es parte de la losa de cada piso.
        // Tramo1 (el que sale de cada piso) va en z de -3,7 a -0,2 y Tramo2 en z de 0,2 a 3,7: colocada con rotY = 90,
        // el tramo que llega a planta baja queda junto a la sala de docentes, como en la foto bajando la escalera.
        static GameObject ArmarEscaleraU()
        {
            var r = G(null, "Escalera_U");
            const float sube = 0.18f, huella = 0.28f, esp = 0.25f;
            var t1 = G(r, "Tramo1");
            for (int i = 0; i < 10; i++)
            {
                float top = (i + 1) * sube;
                BB(t1, "Escalon_" + i, 1.4f - i * huella, Mathf.Max(0f, top - sube - esp), -3.7f, 1.4f - (i + 1) * huella, top, -0.2f, "Granito");
            }
            BB(r, "Descanso", -2.8f, 1.8f - esp, -3.7f, -1.4f, 1.8f, 3.7f, "Granito");
            var t2 = G(r, "Tramo2");
            for (int i = 0; i < 10; i++)
            {
                float top = 1.8f + (i + 1) * sube;
                BB(t2, "Escalon_" + i, -1.4f + i * huella, top - sube - esp, 0.2f, -1.4f + (i + 1) * huella, top, 3.7f, "Granito");
            }
            Baranda(r, "Baranda_Tramo1", new Vector3(1.4f, 0.05f, -0.22f), new Vector3(-1.4f, 1.8f, -0.22f), 0.95f, "Vidrio", "MaderaClara");
            Baranda(r, "Baranda_Tramo2", new Vector3(-1.4f, 1.8f, 0.22f), new Vector3(1.4f, 3.6f, 0.22f), 0.95f, "Vidrio", "MaderaClara");
            Baranda(r, "Baranda_Descanso", new Vector3(-1.42f, 1.8f, -0.22f), new Vector3(-1.42f, 1.8f, 0.22f), 0.95f, "Vidrio", "MaderaClara");
            Baranda(r, "Baranda_Llegada", new Vector3(1.42f, 3.6f, -0.2f), new Vector3(1.42f, 3.6f, 0.2f), 0.95f, "Vidrio", "MaderaClara");
            return r.gameObject;
        }

        // ------------------------------------------------------------------ salidas
        // Principal: todo el frente del hall (X = -38), abierto y sin puertas entre los dos bloques grises.
        // Emergencia: fondo del pasillo de planta baja (X = 30). Lateral: hall de planta baja hacia la vereda de la cancha (lado +Z).
        public static void CrearSalidas()
        {
            Guardar(ArmarSalida("Salida_Principal", null, 2f * ZB), "Salidas/Salida_Principal");
            Guardar(ArmarSalida("Salida_Emergencia", "Puerta_Vidrio_Doble", 3.2f), "Salidas/Salida_Emergencia");
            Guardar(ArmarSalida("Salida_Lateral", "Puerta_Vidrio_Doble", 3.2f), "Salidas/Salida_Lateral");
        }

        // Puerta (o paso abierto si puerta es null) más una zona trigger afuera (lado +Z), para detectar quién salió
        static GameObject ArmarSalida(string n, string puerta, float ancho)
        {
            var r = G(null, n);
            if (puerta != null) Inst(P("Puertas/" + puerta), r, 0f, 0f, 0f, 0f, "Puerta");
            var z = new GameObject("ZonaSalida");
            z.transform.SetParent(r, false);
            z.transform.localPosition = new Vector3(0f, 1f, 2.5f);
            var bc = z.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(ancho, 2f, 2f);
            return r.gameObject;
        }

        // ------------------------------------------------------------------ estructura del núcleo
        public static void CrearEstructura()
        {
            var t = G(null, "Ascensores");   // solo el aviso; puertas y cabinas se arman en cada piso (ArmarAscensores)
            B(t, "Aviso", new Vector3(0f, 1.6f, 0.05f), new Vector3(0.62f, 0.3f, 0.02f), "RojoIncendio", false);
            Texto(t, "Aviso_Texto", "EN CASO DE INCENDIO\nNO USE EL ASCENSOR", new Vector3(0f, 1.6f, 0.065f), 180f, 1.4f, Color.white, 0.58f, 0.26f);
            Guardar(t, "Estructura/Ascensores");

            t = G(null, "Banos");            // interior 3,8 × 4,7; puerta en el lado -Z, a la derecha
            BB(t, "Meson", -1.9f, 0.8f, -1.3f, -1.35f, 0.86f, 0.9f, "Granito");
            BB(t, "MesonBase", -1.9f, 0f, -1.3f, -1.4f, 0.8f, 0.9f, "ParedInterior");
            for (int i = 0; i < 3; i++)
            {
                float z = -0.9f + i * 0.75f;
                BB(t, "Lavamanos_" + i, -1.8f, 0.83f, z - 0.2f, -1.45f, 0.89f, z + 0.2f, "BlancoAire", false);
            }
            BB(t, "Espejo", -1.9f, 1.2f, -1.3f, -1.88f, 2.0f, 0.9f, "Aluminio", false);
            for (int i = 0; i <= 3; i++)
            {
                float x = -0.4f + i * 0.766f;
                BB(t, "Division_" + i, x - 0.02f, 0.15f, 0.95f, x + 0.02f, 2.0f, 2.35f, "Locker");
            }
            for (int i = 0; i < 3; i++)
            {
                float x0 = -0.4f + i * 0.766f;
                BB(t, "PuertaCubiculo_" + i, x0 + 0.03f, 0.15f, 0.93f, x0 + 0.736f, 2.0f, 0.97f, "Locker");
                BB(t, "Inodoro_" + i, x0 + 0.2f, 0f, 1.6f, x0 + 0.56f, 0.42f, 2.25f, "BlancoAire");
            }
            Guardar(t, "Estructura/Banos");
        }

        // ------------------------------------------------------------------ ambientes (solo el contenido)
        // Origen en el centro del ambiente, al nivel del piso. El pasillo queda en +Z,
        // la puerta en x = M/2 - 1,4 (lado +X), la pizarra en -X y las ventanas en -Z.
        public static void CrearAmbientes()
        {
            var t = G(null, "Aula"); ArmarAula(t); Guardar(t, "Aulas/Aula");
            t = G(null, "Laboratorio_Computacion"); ArmarLaboratorio(t); Guardar(t, "Laboratorio/Laboratorio_Computacion");
            t = G(null, "Laboratorio_Robotica"); ArmarRobotica(t); Guardar(t, "Laboratorio/Laboratorio_Robotica");
            t = G(null, "Sala_Estudio"); ArmarSalaEstudio(t); Guardar(t, "Aulas/Sala_Estudio");
            t = G(null, "Oficina"); ArmarOficina(t, D); Guardar(t, "Aulas/Oficina");
            t = G(null, "Oficina_PB"); ArmarOficina(t, DPB); Guardar(t, "Aulas/Oficina_PB");
            t = G(null, "Decanato"); ArmarDecanato(t); Guardar(t, "Aulas/Decanato");
            t = G(null, "Auditorio"); ArmarAuditorio(t, 2f * M - 0.2f); Guardar(t, "Aulas/Auditorio");
        }

        static void Cortinas(Transform r, float ancho, float fondo)
        {
            var g = G(r, "Cortinas");
            float z = -fondo / 2f + 0.08f;
            BB(g, "Riel", -ancho / 2f + 0.2f, 2.8f, z - 0.02f, ancho / 2f - 0.2f, 2.83f, z + 0.02f, "Aluminio", false);
            int n = Mathf.Max(2, Mathf.RoundToInt(ancho / 2.7f));
            for (int i = 0; i < n; i++)
            {
                float x = -ancho / 2f + 0.8f + i * (ancho - 1.6f) / (n - 1);
                BB(g, "Pano_" + i, x - 0.55f, 0.95f, z - 0.03f, x + 0.55f, 2.8f, z + 0.03f, "Cortina", false);
            }
        }

        static void ArmarAula(Transform r)
        {
            Inst(P("Mobiliario/Pizarra"), r, -W / 2f, 0f, -0.3f, 90f);
            Inst(P("Mobiliario/Escritorio"), r, -W / 2f + 1.3f, 0f, -1.4f, 180f);
            Inst(P("Mobiliario/Silla"), r, -W / 2f + 0.65f, 0f, -1.4f, 180f);
            Inst(P("Mobiliario/Proyector"), r, -0.5f, HM, -0.3f, 0f);
            // 4 filas × 2 columnas de mesas dobles: pasillo central de 0,9 m y franja libre junto a la puerta
            float[] filas = { -1.6f, -0.2f, 1.2f, 2.6f };
            float[] cols = { -1.9f, 0.2f };
            foreach (var x in filas)
                foreach (var z in cols)
                {
                    Inst(P("Mobiliario/MesaDoble"), r, x, 0f, z, 0f);
                    Inst(P("Mobiliario/Silla"), r, x + 0.55f, 0f, z - 0.3f, 0f);
                    Inst(P("Mobiliario/Silla"), r, x + 0.55f, 0f, z + 0.3f, 0f);
                }
            Cortinas(r, W, D);
            Inst(P("Mobiliario/AireSplit"), r, W / 2f, 2.75f, -0.5f, -90f);
        }

        static void ArmarLaboratorio(Transform r)
        {
            Inst(P("Mobiliario/Pizarra"), r, -W / 2f, 0f, -0.3f, 90f);
            Inst(P("Mobiliario/Escritorio"), r, -W / 2f + 1.3f, 0f, -1.4f, 180f);
            Inst(P("Mobiliario/PC"), r, -W / 2f + 1.3f, 0.75f, -1.4f, 180f);
            Inst(P("Mobiliario/Silla"), r, -W / 2f + 0.65f, 0f, -1.4f, 180f);
            Inst(P("Mobiliario/Proyector"), r, -0.5f, HM, -0.3f, 0f);
            float[] filas = { -1.5f, 0.3f, 2.1f };
            for (int i = 0; i < filas.Length; i++)
            {
                // Mesa de 4 m: deja libre la franja junto a la puerta (z > 1,4)
                var m = G(r, "MesaPC_" + i, filas[i], 0f, -0.6f);
                BB(m, "Tablero", -0.35f, 0.72f, -2.0f, 0.35f, 0.75f, 2.0f, "MesaBlanca", false);
                BB(m, "Pata1", -0.3f, 0f, -1.96f, 0.3f, 0.72f, -1.92f, "MetalNegro", false);
                BB(m, "Pata2", -0.3f, 0f, 1.92f, 0.3f, 0.72f, 1.96f, "MetalNegro", false);
                BB(m, "Pata3", -0.3f, 0f, -0.02f, 0.3f, 0.72f, 0.02f, "MetalNegro", false);
                BB(m, "Faldon", -0.34f, 0.4f, -1.96f, -0.31f, 0.72f, 1.96f, "MesaBlanca", false);
                Col(m, new Vector3(0f, 0.375f, 0f), new Vector3(0.7f, 0.75f, 4.0f));
                for (int j = 0; j < 4; j++)
                {
                    float z = -1.5f + j * 1.0f;
                    Inst(P("Mobiliario/PC"), m, 0f, 0.75f, z, 0f);
                    Inst(P("Mobiliario/Silla"), m, 0.65f, 0f, z, 0f);
                }
            }
            Cortinas(r, W, D);
            Inst(P("Mobiliario/AireSplit"), r, W / 2f, 2.75f, -0.5f, -90f);
        }

        static void ArmarRobotica(Transform r)
        {
            Inst(P("Mobiliario/Pizarra"), r, -W / 2f, 0f, -0.3f, 90f);
            for (int i = 0; i < 2; i++)
            {
                float x = -1.4f + i * 2.8f;
                var m = G(r, "MesaTrabajo_" + i, x, 0f, -0.6f);
                BB(m, "Tablero", -0.6f, 0.86f, -1.5f, 0.6f, 0.9f, 1.5f, "MesaBlanca", false);
                BB(m, "Base", -0.5f, 0f, -1.4f, 0.5f, 0.86f, 1.4f, "MetalGris", false);
                Col(m, new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 3.0f));
                Inst(P("Mobiliario/BrazoRobotico"), m, 0f, 0.9f, -0.8f, 0f);
                Inst(P("Mobiliario/BrazoRobotico"), m, 0f, 0.9f, 0.8f, 180f);
                foreach (var z in new[] { -0.8f, 0.8f })
                {
                    Inst(P("Mobiliario/Silla"), r, x - 0.9f, 0f, -0.6f + z, 180f);
                    Inst(P("Mobiliario/Silla"), r, x + 0.9f, 0f, -0.6f + z, 0f);
                }
            }
            Inst(P("Mobiliario/Estante"), r, W / 2f, 0f, -2.2f, -90f);
            Inst(P("Mobiliario/Estante"), r, W / 2f, 0f, -1.1f, -90f);
            Cortinas(r, W, D);
            Inst(P("Mobiliario/AireSplit"), r, W / 2f, 2.75f, 0.6f, -90f);
        }

        static void ArmarSalaEstudio(Transform r)
        {
            BB(r, "Pintura_Lima", -W / 2f, 0.05f, -D / 2f, -W / 2f + 0.02f, 3.2f, D / 2f, "PanelLima", false);
            BB(r, "Pintura_Azul", W / 2f - 0.02f, 0.05f, -D / 2f, W / 2f, 3.2f, D / 2f, "PanelAzul", false);
            BB(r, "Pintura_Roja", -W / 2f, 0.9f, D / 2f - 0.02f, 1.6f, 1.3f, D / 2f, "PanelRojo", false);
            for (int i = 0; i < 2; i++)
            {
                var m = G(r, "MesaLarga_" + i, -2.4f + i * 2.6f, 0f, -0.9f);
                BB(m, "Tablero", -0.45f, 0.72f, -1.2f, 0.45f, 0.75f, 1.2f, "MesaBlanca", false);
                BB(m, "Pata1", -0.4f, 0f, -1.1f, 0.4f, 0.72f, -1.06f, "MetalNegro", false);
                BB(m, "Pata2", -0.4f, 0f, 1.06f, 0.4f, 0.72f, 1.1f, "MetalNegro", false);
                Col(m, new Vector3(0f, 0.375f, 0f), new Vector3(0.9f, 0.75f, 2.4f));
                for (int j = 0; j < 3; j++)
                {
                    float z = -0.8f + j * 0.8f;
                    Inst(P("Mobiliario/Silla"), m, -0.75f, 0f, z, 180f);
                    Inst(P("Mobiliario/Silla"), m, 0.75f, 0f, z, 0f);
                }
            }
            Inst(P("Mobiliario/MesaRedonda"), r, 2.6f, 0f, -1.8f, 0f);
            Inst(P("Mobiliario/Silla"), r, 1.8f, 0f, -1.8f, 180f);
            Inst(P("Mobiliario/Silla"), r, 3.4f, 0f, -1.8f, 0f);
            Inst(P("Mobiliario/Silla"), r, 2.6f, 0f, -2.6f, 90f);
            Inst(P("Mobiliario/Sofa"), r, W / 2f - 0.5f, 0f, -0.1f, -90f);
            Cortinas(r, W, D);
        }

        static void ArmarOficina(Transform r, float fondo)
        {
            float[] filas = fondo > 5f ? new[] { -1.9f, 0.5f } : new[] { -0.5f };
            float[] cols = { -2.3f, 0.7f };
            foreach (var z in filas)
                foreach (var x in cols)
                {
                    Inst(P("Mobiliario/Escritorio"), r, x, 0f, z, 0f);
                    Inst(P("Mobiliario/PC"), r, x, 0.75f, z, 0f);
                    Inst(P("Mobiliario/Silla"), r, x + 0.65f, 0f, z, 0f);
                }
            if (fondo > 5f)
            {
                Inst(P("Mobiliario/Estante"), r, -W / 2f, 0f, -2.2f, 90f);
                Inst(P("Mobiliario/Estante"), r, -W / 2f, 0f, -1.1f, 90f);
            }
            else Inst(P("Mobiliario/Estante"), r, -W / 2f, 0f, -1.0f, 90f);
            BB(r, "Archivador", W / 2f - 0.55f, 0f, -fondo / 2f + 0.05f, W / 2f - 0.05f, 1.3f, -fondo / 2f + 0.65f, "MetalGris");
            if (fondo > 5f) Cortinas(r, W, fondo);
        }

        static void ArmarDecanato(Transform r)
        {
            var e = G(r, "EscritorioDecano", -W / 2f + 1.6f, 0f, -1.2f);
            BB(e, "Tablero", -0.4f, 0.73f, -0.9f, 0.4f, 0.77f, 0.9f, "MaderaOscura", false);
            BB(e, "Base", -0.36f, 0f, -0.85f, 0.36f, 0.73f, 0.85f, "MaderaOscura", false);
            Col(e, new Vector3(0f, 0.385f, 0f), new Vector3(0.8f, 0.77f, 1.8f));
            Inst(P("Mobiliario/PC"), e, 0f, 0.77f, 0.4f, 180f);
            Inst(P("Mobiliario/Silla"), r, -W / 2f + 0.9f, 0f, -1.2f, 180f);
            Inst(P("Mobiliario/Silla"), r, -W / 2f + 2.4f, 0f, -1.6f, 0f);
            Inst(P("Mobiliario/Silla"), r, -W / 2f + 2.4f, 0f, -0.8f, 0f);
            var m = G(r, "MesaReuniones", 1.4f, 0f, -0.6f);
            BB(m, "Tablero", -0.5f, 0.73f, -1.5f, 0.5f, 0.77f, 1.5f, "MaderaOscura", false);
            BB(m, "Base", -0.3f, 0f, -1.2f, 0.3f, 0.73f, 1.2f, "MaderaOscura", false);
            Col(m, new Vector3(0f, 0.385f, 0f), new Vector3(1.0f, 0.77f, 3.0f));
            for (int j = 0; j < 4; j++)
            {
                float z = -1.1f + j * 0.73f;
                Inst(P("Mobiliario/Silla"), m, -0.75f, 0f, z, 180f);
                Inst(P("Mobiliario/Silla"), m, 0.75f, 0f, z, 0f);
            }
            Inst(P("Mobiliario/Sofa"), r, -2.2f, 0f, D / 2f - 0.45f, 180f);
            Inst(P("Mobiliario/Estante"), r, -W / 2f, 0f, 1.0f, 90f);
            Inst(P("Mobiliario/Estante"), r, -W / 2f, 0f, 2.1f, 90f);
            Cortinas(r, W, D);
            Inst(P("Mobiliario/AireSplit"), r, W / 2f, 2.75f, -0.5f, -90f);
        }

        static void ArmarAuditorio(Transform r, float ancho)
        {
            float x0 = -ancho / 2f;
            BB(r, "Escenario", x0, 0f, -D / 2f, x0 + 2.6f, 0.45f, 1.8f, "MaderaClara");
            BB(r, "Escalon", x0 + 2.6f, 0f, -0.7f, x0 + 2.9f, 0.225f, 0.7f, "MaderaClara");
            BB(r, "Pantalla", x0, 1.1f, -2.3f, x0 + 0.03f, 3.0f, 1.3f, "Pizarra", false);
            BB(r, "Podio", x0 + 1.6f, 0.45f, -2.2f, x0 + 2.1f, 1.55f, -1.6f, "MaderaOscura");
            float[] zs = { -2.6f, -2.0f, -1.4f, -0.8f, 0.4f, 1.0f, 1.6f };
            for (float x = x0 + 4.0f; x < ancho / 2f - 0.6f; x += 1.0f)
                foreach (var z in zs) Inst(P("Mobiliario/Silla"), r, x, 0f, z, 0f);
            Inst(P("Mobiliario/Proyector"), r, 0f, HM, -0.5f, 0f);
            Inst(P("Mobiliario/AireSplit"), r, ancho / 2f, 2.75f, -1.5f, -90f);
            Cortinas(r, ancho, D);
        }

        // ------------------------------------------------------------------ programa de cada piso
        enum Tipo { Aula, Laboratorio, Robotica, Oficina, OficinaPB, SalaEstudio, Decanato, Auditorio, AuditorioCont, HallLateral, SalaAbierta }

        struct Amb
        {
            public Tipo tipo;
            public string nombre;
            public Amb(Tipo t, string n) { tipo = t; nombre = n; }
        }

        static Amb A(string n) => new Amb(Tipo.Aula, n);
        static Amb L(string n) => new Amb(Tipo.Laboratorio, n);
        static Amb O(string n) => new Amb(Tipo.Oficina, n);
        static Amb OP(string n) => new Amb(Tipo.OficinaPB, n);

        // Orientación (según el mapa): el frente (X = -38) mira al norte, hacia la plaza.
        // Lado oeste (-Z): galería de planta baja y estacionamiento. Lado este (+Z): vereda, canal y cancha.
        // Cada programa va del frente (k = 0) al fondo (k = 5).

        // Lado oeste (-Z, estacionamiento)
        static Amb[] ProgramaOeste(int n)
        {
            switch (n)
            {
                case 0: return new[] { A(""), A(""), A(""), A(""), A(""), A("") };   // la PB se arma en InteriorPB
                case 1: return new[] { A("236-11"), A("236-12"), A("236-13"), A("236-14"), A("236-15") };
                case 2: return new[] { A("236-21"), A("236-22"), A("236-23"), A("236-24"), A("236-25") };
                case 3: return new[] { A("236-31"), A("236-32"), A("236-33"), A("236-34"), A("236-35") };
                default: return new[] { L("236-41"), L("236-42"), L("236-43"), L("236-44"), L("236-45") };
            }
        }

        // Lado este (+Z, cancha). El piso 3 es como el 1 (con la sala abierta); el 2 tiene un aula en ese lugar.
        static Amb[] ProgramaEste(int n)
        {
            switch (n)
            {
                case 0: return new[] { A(""), A(""), A(""), A(""), A(""), A("") };
                case 1: return new[] { A("236-16"), A("236-17"), A("236-18"), A("236-19"), new Amb(Tipo.SalaAbierta, "Sala de estudio") };
                case 2: return new[] { A("236-26"), A("236-27"), A("236-28"), A("236-29"), A("236-30") };
                case 3: return new[] { A("236-36"), A("236-37"), A("236-38"), A("236-39"), new Amb(Tipo.SalaAbierta, "Sala de estudio 2") };
                default: return new[] { L("236-46"), L("236-47"), L("236-48"), L("236-49"), L("236-50") };
            }
        }

        // Límite derecho de cada módulo en los pisos: el último (k = 4) llega hasta los baños
        static float FinModulo(int k) => k == 4 ? XB_BANOS : XN + (k + 1) * M;

        static bool PuertaGrande(Tipo t) => t != Tipo.Oficina && t != Tipo.OficinaPB && t != Tipo.Decanato;

        // ------------------------------------------------------------------ pisos
        public static void CrearPisos()
        {
            for (int n = 0; n <= 4; n++)
            {
                var piso = ConstruirPiso(n);
                Guardar(piso, "Pisos/" + piso.name);
            }
            Guardar(ConstruirTecho(), "Pisos/Techo");
        }

        static GameObject ConstruirPiso(int n)
        {
            bool pb = n == 0;
            var t = G(null, pb ? "Piso_PB" : "Piso_" + n);
            var est = G(t, "Estructura");
            var fach = G(t, "Fachada");
            var ints = G(t, "MurosInteriores");
            var amb = G(t, "Ambientes");
            var pue = G(t, "Puertas");
            var eq = G(t, "Equipamiento");
            var rot = G(t, "Rotulos");
            var oeste = ProgramaOeste(n);
            var este = ProgramaEste(n);
            float zS = Z0 + 0.09f, zN = Z1 - 0.09f;

            // Losa (con hueco de escalera desde el piso 1). El bloque del frente (XF a X0) también lleva losa.
            if (pb) Losa(est, "Losa", XF, Z0, X1, Z1);
            else
            {
                Losa(est, "LosaOeste", XF, Z0, X1, ZE);
                Losa(est, "LosaFrente", XF, ZE, XE0, Z1);
                Losa(est, "LosaFondo", XE1, ZE, X1, Z1);   // el hueco llega hasta el muro del núcleo
                Losa(est, "LosaBordeEste", XE0, Z1 - 0.2f, XE1, Z1);
            }

            // Bloque del frente (X de -38 a -30). En las esquinas, dos bloques ciegos gris oscuro con el 236 en el costado;
            // en planta baja, el del lado de la cancha no es un bloque sino un muro delgado con un mural.
            // Planta baja: pórtico abierto, sin puertas, con dos columnas grises de doble altura.
            // Piso 1: terraza abierta con baranda. Pisos 2 a 4: fachada blanca con ventanas y celosía central.
            // (sobresalen 2 cm para no quedar en el mismo plano que el canto de las losas)
            if (n != 4) BB(fach, "Bloque236_Oeste", XF - 0.02f, pb ? 0f : -LOSA, Z0 - 0.02f, XB, HM, -ZB, "GrisOscuro");
            else foreach (var s in new[] { -1f, 1f })
            {
                float zf = s < 0f ? Z0 - 0.02f : Z1 + 0.02f, zi = zf - s * 0.14f;
                BB(fach, "Bloque236_Costado", XF - 0.02f, -LOSA, Mathf.Min(zf, zi), XB, HM, Mathf.Max(zf, zi), "GrisOscuro");
                BB(fach, "Bloque236_Frente", XF - 0.02f, -LOSA, Mathf.Min(zf, s * ZB), XF + 0.16f, HM, Mathf.Max(zf, s * ZB), "GrisOscuro");
                // Por dentro, forro claro para que no se vea el gris
                BB(fach, "Bloque236_Interior_Frente", XF + 0.16f, 0f, Mathf.Min(zi, s * ZB), XF + 0.2f, HM, Mathf.Max(zi, s * ZB), "ParedInterior", false);
                BB(fach, "Bloque236_Interior", XF + 0.16f, 0f, Mathf.Min(zi, zi - s * 0.04f), XB, HM, Mathf.Max(zi, zi - s * 0.04f), "ParedInterior", false);
            }
            if (!pb && n != 4) BB(fach, "Bloque236_Este", XF - 0.02f, -LOSA, ZB, XB, HM, Z1 + 0.02f, "GrisOscuro");
            if (n == 3)
            {
                float xt = (XF + XB) / 2f;
                Texto(fach, "236_Oeste", "236", new Vector3(xt, 1.65f, Z0 - 0.05f), 0f, 26f, Color.white, 2.4f, 2.2f);
                Texto(fach, "236_Este", "236", new Vector3(xt, 1.65f, Z1 + 0.05f), 180f, 26f, Color.white, 2.4f, 2.2f);
            }
            if (pb)
            {
                Portal(fach);
                // Banda de lamas sobre el pórtico y la galería del núcleo, del lado del estacionamiento
                var lamasP = G(fach, "Lamas_Portico");
                for (int i = 0; i < 4; i++)
                    BB(lamasP, "Lama_" + i, XB, 2.45f + i * 0.22f, Z0 - 0.3f, -25.3f, 2.51f + i * 0.22f, Z0 - 0.12f, "ConcretoBlanco", false);
                // Bancas como en el croquis: una larga pegada al muro del frente de las salas de docentes
                // y tres del lado del estacionamiento
                Inst(P("Mobiliario/BancaPared"), eq, XD - 0.31f, 0f, 4.75f, 90f, "Banca_Docentes");
                Inst(P("Mobiliario/BancaLarga"), eq, -35.2f, 0f, -4.3f, 90f, "Banca_Hall_2");
                Inst(P("Mobiliario/BancaLarga"), eq, -32.4f, 0f, -4.3f, 90f, "Banca_Hall_3");
                Inst(P("Mobiliario/BancaLarga"), eq, -29.8f, 0f, -4.3f, 90f, "Banca_Hall_4");
                // Mural en el muro delgado del lado de la cancha, junto al frente
                BB(eq, "Mural", -37.7f, 0.3f, Z1 - 0.23f, -35.5f, 3.0f, Z1 - 0.2f, "Mural", false);
                BB(eq, "Mural_Franja1", -37.5f, 0.6f, Z1 - 0.25f, -36.5f, 2.7f, Z1 - 0.23f, "PanelTeal", false);
                BB(eq, "Mural_Franja2", -36.4f, 0.6f, Z1 - 0.25f, -35.65f, 1.8f, Z1 - 0.23f, "PanelLima", false);
                BB(eq, "Mural_Franja3", -36.4f, 2.0f, Z1 - 0.25f, -35.65f, 2.7f, Z1 - 0.23f, "PanelRojo", false);
            }
            else if (n == 1)
            {
                BB(fach, "Canto_Terraza_Frente", XF - 0.02f, -LOSA, -ZB, XF + 0.1f, 0.12f, ZB, "ConcretoBlanco");
                BB(fach, "Canto_Terraza_Oeste", XB, -LOSA, Z0 - 0.02f, X0, 0.12f, Z0 + 0.1f, "ConcretoBlanco");
                BB(fach, "Canto_Terraza_Este", XB, -LOSA, Z1 - 0.1f, X0, 0.12f, Z1 + 0.02f, "ConcretoBlanco");
                Baranda(fach, "Baranda_Terraza_Frente", new Vector3(XF + 0.06f, 0.12f, -ZB), new Vector3(XF + 0.06f, 0.12f, ZB), 0.95f, "Malla", "MaderaOscura");
                Baranda(fach, "Baranda_Terraza_Oeste", new Vector3(XB, 0.12f, Z0 + 0.06f), new Vector3(X0, 0.12f, Z0 + 0.06f), 0.95f, "Malla", "MaderaOscura");
                Baranda(fach, "Baranda_Terraza_Este", new Vector3(XB, 0.12f, Z1 - 0.06f), new Vector3(X0, 0.12f, Z1 - 0.06f), 0.95f, "Malla", "MaderaOscura");
                Inst(P("Mobiliario/Banca"), eq, -35.5f, 0f, 3.5f, 90f, "Banca_Terraza_1");
                Inst(P("Mobiliario/Banca"), eq, -35.5f, 0f, -3.5f, 90f, "Banca_Terraza_2");
            }
            else
            {
                var hFrente = new[] { new Hueco(-4.1f, 3.2f, 1.0f, 2.7f), new Hueco(4.1f, 3.2f, 1.0f, 2.7f), new Hueco(0f, 3.2f, 0.9f, 3.0f) };
                MuroExt(fach, "Frente_Centro", true, XF + 0.09f, -ZB, ZB, "ConcretoBlanco", false, hFrente);
                Ventana(fach, "VentFrente_O", true, XF + 0.09f, -4.1f, 3.2f, 1.0f, 2.7f, "Vidrio");
                Ventana(fach, "VentFrente_E", true, XF + 0.09f, 4.1f, 3.2f, 1.0f, 2.7f, "Vidrio");
                Ventana(fach, "VentFrente_Centro", true, XF + 0.09f, 0f, 3.2f, 0.9f, 3.0f, "Vidrio");
                CelosiaFrente(fach);
                float xv = (XB + X0) / 2f;
                if (n == 4) MuroExt(fach, "LadoFrente_Oeste", false, zS, XB, X0, "ConcretoBlanco", false);
                else
                {
                    MuroExt(fach, "LadoFrente_Oeste", false, zS, XB, X0, "ConcretoBlanco", false, new Hueco(xv, 3.0f, 1.0f, 2.7f));
                    Ventana(fach, "VentLadoFrente_O", false, zS, xv, 3.0f, 1.0f, 2.7f, "Vidrio");
                }
                MuroExt(fach, "LadoFrente_Este", false, zN, XB, X0, "ConcretoBlanco", false, new Hueco(xv, 3.0f, 1.0f, 2.7f));
                Ventana(fach, "VentLadoFrente_E", false, zN, xv, 3.0f, 1.0f, 2.7f, "Vidrio");
                if (n != 4) for (int i = 0; i < 3; i++) Inst(P("Mobiliario/Locker"), eq, XF + 0.65f + i * 0.92f, 0f, -ZB, 0f, "Locker");
                if (n == 2 || n == 3) Inst(P("Mobiliario/Banca"), eq, -33f, 0f, 3.5f, 90f, "Banca_Frente");
            }

            // Frente del hall (X = -30). En planta baja no hay muro: el pórtico y el hall son un solo espacio abierto,
            // y la salida principal es todo el frente, sin puertas, entre los bloques grises.
            // En los pisos 2 a 4 el bloque del frente también es parte del hall, sin muro.
            if (pb) Inst(P("Salidas/Salida_Principal"), pue, XF, 0f, 0f, -90f, "Salida_Principal");
            else if (n == 1)
            {
                Muro(ints, "FrenteHall", true, XOF, -ZOF, ZOF, 0f, HM, "ConcretoBlanco", MURO, new Hueco(0f, 2.4f, 0f, 2.4f));
                Inst(P("Puertas/Puerta_Vidrio_Doble"), pue, XOF, 0f, 0f, -90f, "Puerta_Terraza");
                OficinasPiso1(ints, pue, rot);
            }

            // Fondo (X = 30): muro ciego gris. En planta baja no hay puerta (indicado por el usuario);
            // en los pisos también es pared (detrás del bebedero).
            if (pb)
            {
                MuroExt(fach, "Fondo", true, X1 - 0.09f, Z0 + 0.2f, Z1 - 0.2f, "GrisOscuro", true);
            }
            else
            {
                MuroExt(fach, "Fondo", true, X1 - 0.09f, Z0 + 0.2f, Z1 - 0.2f, "GrisOscuro", false);
            }

            // Lado oeste del núcleo (hacia el estacionamiento). En planta baja la galería pasa por delante
            // de la escalera y de los ascensores; arriba, muro blanco (ciego en el piso 1, con ventanas en los demás).
            if (n == 1) MuroExt(fach, "Oeste_Nucleo", false, zS, X0, XN + 0.1f, "ConcretoBlanco", false);
            else if (!pb)
            {
                MuroExt(fach, "Oeste_Nucleo", false, zS, X0, XN + 0.1f, "ConcretoBlanco", false, new Hueco(-27.5f, 3.6f, 1.0f, 2.7f), new Hueco(-22.5f, 3.6f, 1.0f, 2.7f));
                Ventana(fach, "Vent_Nucleo_1", false, zS, -27.5f, 3.6f, 1.0f, 2.7f, "Vidrio");
                Ventana(fach, "Vent_Nucleo_2", false, zS, -22.5f, 3.6f, 1.0f, 2.7f, "Vidrio");
            }

            // Lado este del núcleo (ventana alta de los baños; en planta baja, de la guardia).
            // En planta baja el bloque del frente se cierra de este lado, con la ventana de la sala de docentes.
            if (pb)
            {
                // Muro delgado hasta el frente (con el mural adentro) y una ventana por cada sala de docentes
                MuroExt(fach, "FachEste_Frente", false, zN, XF - 0.02f, X0 - 0.02f, "ConcretoBlanco", true,
                    new Hueco(-33.3f, 1.6f, 1.0f, 2.7f), new Hueco(-30.65f, 1.2f, 1.0f, 2.7f));
                Ventana(fach, "Vent_SalaDocentes_1", false, zN, -33.3f, 1.6f, 1.0f, 2.7f, "Vidrio");
                Ventana(fach, "Vent_SalaDocentes_2", false, zN, -30.65f, 1.2f, 1.0f, 2.7f, "Vidrio");
            }
            MuroExt(fach, "FachEste_Nucleo", false, zN, X0 - 0.02f, XN + 0.1f, "GrisOscuro", pb, new Hueco(-22.0f, 1.6f, 2.2f, 3.0f));
            Ventana(fach, "Vent_Banos", false, zN, -22.0f, 1.6f, 2.2f, 3.0f, "VidrioEsmerilado");

            // Fachadas de las aulas, con retícula de franjas y aletas
            for (int k = 0; k < 6; k++)
            {
                float xa = XN + k * M, xb = xa + M, c = xa + M / 2f;
                float a = k == 0 ? XN + 0.1f : xa, b = k == 5 ? X1 + 0.02f : xb;
                float wv = M - 0.9f;
                // Planta baja: el paso entre el blindex y los baños no tiene pared hacia la cancha,
                // así que la fachada este de esos dos módulos se corta ahí.
                float ae = a, be = b, ce = c, we = wv;
                if (pb && (k == 4 || k == 5))
                {
                    if (k == 4) be = XBX; else ae = XB_BANOS;
                    ce = (ae + be) / 2f; we = be - ae - 0.9f;
                    if (k == 5) { ce = 27.75f; we = 1.8f; }
                }
                if (!pb && (k == 4 || k == 5))
                {
                    if (k == 4) be = XB_BANOS; else ae = XB_BANOS;
                    ce = (ae + be) / 2f; we = be - ae - 0.9f;
                    if (k == 5) { ce = 27.75f; we = 1.8f; }
                }
                string vidrio = !pb && k == 5 ? "VidrioEsmerilado" : "Vidrio";
                if (!pb)
                {
                    MuroExt(fach, "FachOeste_" + k, false, zS, ae, be, "ConcretoBlanco", false, new Hueco(ce, we, 1.0f, 2.7f));
                    Ventana(fach, "VentOeste_" + k, false, zS, ce, we, 1.0f, 2.7f, vidrio);
                    if ((k + n) % 2 == 0) Inst(P("Mobiliario/AireSplitExterior"), fach, c - wv / 2f + 0.9f, 0.55f, Z0 - 0.02f, 180f, "AireExterior");
                }
                if (pb && este[k].tipo == Tipo.HallLateral)
                {
                    MuroExt(fach, "FachEste_" + k, false, zN, a, b, "ConcretoBlanco", true, new Hueco(c, 2.4f, 0f, 2.4f));
                    Inst(P("Salidas/Salida_Lateral"), pue, c, 0f, zN, 0f, "Salida_Lateral");
                }
                else
                {
                    MuroExt(fach, "FachEste_" + k, false, zN, ae, be, "ConcretoBlanco", pb, new Hueco(ce, we, 1.0f, 2.7f));
                    Ventana(fach, "VentEste_" + k, false, zN, ce, we, 1.0f, 2.7f, vidrio);
                    if (pb)
                    {
                        var lamas = G(fach, "Rejas_" + k);
                        for (int i = 0; i < 6; i++)
                        {
                            float y = 1.1f + i * 0.28f;
                            BB(lamas, "Lama_" + i, ce - we / 2f, y, Z1 + 0.12f, ce + we / 2f, y + 0.05f, Z1 + 0.3f, "ConcretoBlanco", false);
                        }
                    }
                    else if ((k + n) % 2 == 1) Inst(P("Mobiliario/AireSplitExterior"), fach, c + wv / 2f - 0.9f, 0.55f, Z1 + 0.02f, 0f, "AireExterior");
                }
            }
            if (!pb) BB(fach, "FranjaOeste", XN - 0.15f, -LOSA, Z0 - 0.45f, X1 + 0.15f, 0.55f, Z0, "ConcretoBlanco");
            if (!pb) BB(fach, "FranjaEste", XN - 0.15f, -LOSA, Z1, X1 + 0.15f, 0.55f, Z1 + 0.45f, "ConcretoBlanco");
            else
            {
                BB(fach, "FranjaEste", XN - 0.15f, 0f, Z1, XBX, 0.55f, Z1 + 0.45f, "ConcretoBlanco");
                BB(fach, "FranjaEste_Banos", XB_BANOS, 0f, Z1, X1 + 0.15f, 0.55f, Z1 + 0.45f, "ConcretoBlanco");
            }
            for (int k = 0; k <= 6; k++)
            {
                float x = XN + k * M;
                if (!pb) BB(fach, "AletaOeste_" + k, x - 0.15f, -LOSA, Z0 - 0.45f, x + 0.15f, HM, Z0, "ConcretoBlanco");
                if (!(pb && k == 5)) BB(fach, "AletaEste_" + k,x - 0.15f, pb ? 0f : -LOSA, Z1, x + 0.15f, HM, Z1 + 0.45f, "ConcretoBlanco");
            }

            // Planta baja: galería con columnas, oficinas con vidrio esmerilado y paneles de colores
            if (pb)
            {
                var gal = G(t, "Galeria");
                for (int k = 0; k <= 6; k++)
                {
                    float x = XN + k * M;
                    BB(gal, "Columna_" + k, x - 0.25f, 0f, Z0 + 0.05f, x + 0.25f, HM, Z0 + 0.55f, "ConcretoBlanco");
                }
                // Tramo del núcleo: entre el pórtico y los ascensores el hall queda abierto al estacionamiento.
                // La galería pasa por detrás de la caja gris de los ascensores, que tiene tableros de anuncios.
                BB(gal, "Columna_Nucleo_0", X0 - 0.25f, 0f, Z0 + 0.05f, X0 + 0.25f, HM, Z0 + 0.55f, "ConcretoBlanco");
                BB(gal, "Columna_Nucleo_1", -25.25f, 0f, Z0 + 0.05f, -24.75f, HM, Z0 + 0.55f, "ConcretoBlanco");
                // Los tableros van en el costado de la caja que mira al frente, no en la cara de atrás
                BB(gal, "Anuncios_1", XA0 - 0.03f, 0.8f, -4.6f, XA0, 2.2f, -3.9f, "MaderaClara", false);
                BB(gal, "Anuncios_2", XA0 - 0.03f, 0.8f, -3.4f, XA0, 2.2f, -2.7f, "Naranja", false);
                // Muro hacia la galería: entrada de la biblioteca, la puerta de madera de un centro y el blindex (vidrio) de Bindex.
                // Entre Bindex y los baños (X de 21,7 a 23) queda abierto.
                float xBindex = XN + 4f * M, xCentro = XN + 3.5f * M - 1.6f;
                Muro(gal, "MuroGaleria", false, ZG, XN + 0.1f, xBindex, 0f, HM, "ConcretoBlanco", MURO,
                    new Hueco(-5.2f, 2.4f, 0f, 2.4f), new Hueco(xCentro, 1.0f, 0f, 2.1f));
                // El baño de damas llega hasta el borde del edificio: ocupa también el ancho de la galería
                MuroExt(fach, "FachOeste_Banos", false, zS, XB_BANOS - 0.1f, X1 + 0.02f, "ConcretoBlanco", true, new Hueco(27.75f, 1.8f, 1.0f, 2.7f));
                Ventana(fach, "Vent_Bano_Damas", false, zS, 27.75f, 1.8f, 1.0f, 2.7f, "VidrioEsmerilado");
                Inst(P("Puertas/Puerta_Vidrio_Doble"), pue, -5.2f, 0f, ZG, 0f, "Puerta_Biblioteca");
                Cerrar(Inst(P("Puertas/Puerta_Simple"), pue, xCentro, 0f, ZG, 0f, "Puerta_Redes"));
                Rotulo(rot, "Redes", xCentro + 1.0f, 1.75f, ZG - 0.1f, true);
                Rotulo(rot, "Biblioteca", -5.2f, 2.65f, ZG - 0.1f, true);

                // Blindex: cuarto cerrado de vidrio azul opaco (no se ve por dentro). Más angosto que el módulo,
                // para que el paso del fondo quede ancho.
                ParedBlindex(gal, "Blindex_Frente", false, ZG, xBindex, XBX);
                ParedBlindex(gal, "Blindex_Lado", true, XBX, ZG + 0.06f, Z1 - 0.2f);
                // Puerta doble cerrada, marcada con sus marcos y manijas
                foreach (var dx in new[] { -1.1f, 0f, 1.1f })
                    BB(gal, "Blindex_Marco", XBX - 1.9f + dx - 0.035f, 0f, ZG - 0.09f, XBX - 1.9f + dx + 0.035f, 2.4f, ZG - 0.05f, "Aluminio", false);
                foreach (var dx in new[] { -0.15f, 0.15f })
                    BB(gal, "Blindex_Manija", XBX - 1.9f + dx - 0.02f, 0.9f, ZG - 0.14f, XBX - 1.9f + dx + 0.02f, 1.4f, ZG - 0.1f, "Aluminio", false);
                Rotulo(rot, "Bindex", XBX - 1.9f, 2.65f, ZG - 0.06f, true);

                // Letreros de las carreras: dos a cada lado de la entrada de la biblioteca, ninguno después de la puerta de Redes
                float[] xs = { -16.4f, -10.4f, -1.9f, 2.6f };
                string[] mats = { "PanelAzul", "PanelVerde", "PanelRojo", "PanelTeal" };
                string[] textos = { "INGENIERÍA\nINFORMÁTICA", "INGENIERÍA\nEN SISTEMAS", "REDES Y\nTELECOMUNICACIONES", "INGENIERÍA\nEN ROBÓTICA" };
                for (int k = 0; k < xs.Length; k++)
                {
                    BB(gal, "Panel_" + k, xs[k] - 1.8f, 0.5f, ZG - 0.16f, xs[k] + 1.8f, 2.9f, ZG - 0.1f, mats[k], false);
                    Texto(gal, "Panel_Texto_" + k, textos[k], new Vector3(xs[k], 1.7f, ZG - 0.17f), 0f, 4.5f, Color.white, 3.3f, 2.0f);
                }
            }

            // Planta baja: biblioteca, centros, Bindex y baños. Pisos: pasillo central con ambientes a los lados
            if (pb) InteriorPB(ints, pue, amb, rot);
            else
            {
                MuroPasillo(ints, pue, rot, false, oeste);
                MuroPasillo(ints, pue, rot, true, este);
                for (int k = 1; k <= 4; k++)
                {
                    float x = XN + k * M;
                    BB(ints, "DivOeste_" + k, x - 0.1f, 0f, pb ? ZG + 0.1f : Z0 + 0.2f, x + 0.1f, HM, -(PZ + 0.2f), "ParedInterior");
                    if (este[k].tipo != Tipo.AuditorioCont)
                        BB(ints, "DivEste_" + k, x - 0.1f, 0f, PZ + 0.2f, x + 0.1f, HM, Z1 - 0.2f, "ParedInterior");
                }
                for (int k = 0; k < 5; k++)
                {
                    ColocarAmbiente(amb, oeste[k], k, false, pb);
                    ColocarAmbiente(amb, este[k], k, true, pb);
                    if (oeste[k].tipo == Tipo.SalaAbierta) ArmarSalaAbierta(G(amb, "Sala_Abierta"), XN + k * M + 0.1f, FinModulo(k) - 0.1f, -1f);
                    if (este[k].tipo == Tipo.SalaAbierta) ArmarSalaAbierta(G(amb, "Sala_Abierta"), XN + k * M + 0.1f, FinModulo(k) - 0.1f, 1f);
                }

                // Baños al fondo, iguales a los de planta baja; entre los dos, el bebedero al final del pasillo
                ArmarBanoPB(ints, pue, rot, G(amb, "Bano_Varones"), 1f, PZ, Z1 - 0.2f, true);
                ArmarBanoPB(ints, pue, rot, G(amb, "Bano_Damas"), -1f, -PZ, Z0 + 0.2f, false);
                var beb = G(eq, "Bebedero", X1 - 0.55f, 0f, 0.7f);
                BB(beb, "Cuerpo", -0.22f, 0f, -0.25f, 0.22f, 1.05f, 0.25f, "Aluminio");
                BB(beb, "Bandeja", -0.34f, 0.92f, -0.18f, -0.22f, 0.96f, 0.18f, "MetalGris", false);
                BB(beb, "Grifo", -0.18f, 1.05f, -0.03f, -0.12f, 1.2f, 0.03f, "MetalNegro", false);
            }

            // Núcleo (croquis del usuario, 05/12/2026). Del lado de la cancha: sala de docentes (solo planta baja), escalera en U
            // y guardia (planta baja) o baños (pisos). Del lado del estacionamiento: la caja gris de los ascensores, con las puertas
            // hacia la escalera. Al fondo, el muro X = -20 con la puerta de vidrio al pasillo; en planta baja también tiene
            // la puerta de Sistemas y la ventanilla de Cajas.
            var huecosNucleo = new List<Hueco>();
            if (!pb) huecosNucleo.Add(new Hueco(0f, 2.4f, 0f, n == 4 ? HM : 2.4f));
            if (pb)
            {
                huecosNucleo.Add(new Hueco(3.9f, 1.0f, 0f, 2.1f));       // puerta de Sistemas
                huecosNucleo.Add(new Hueco(0.6f, 2.6f, 0.95f, 2.2f));  // ventanilla de Cajas
            }
            Muro(ints, "MuroNucleo", true, XN, pb ? ZG + 0.1f : Z0 + 0.2f, Z1 - 0.2f, 0f, HM, "ParedInterior", MURO, huecosNucleo.ToArray());
            if (n == 4) Inst(P("Puertas/Puerta_Vidrio_Doble"), pue, XN, 0f, 0f, 90f, "Puerta_Nucleo");   // solo el piso 4 tiene puerta al pasillo
            if (n == 4)
            {
                // Paño de vidrio sobre la puerta doble, con parantes de aluminio, y letrero del piso
                BB(ints, "Piso4_Vidrio_Alto", XN - 0.03f, 2.4f, -1.2f, XN + 0.03f, HM, 1.2f, "Vidrio", false);
                foreach (var z in new[] { -1.2f, 0f, 1.2f })
                    BB(ints, "Piso4_Parante", XN - 0.05f, 2.4f, z - 0.025f, XN + 0.05f, HM, z + 0.025f, "Aluminio", false);
                BB(ints, "Piso4_Travesano", XN - 0.05f, 2.38f, -1.2f, XN + 0.05f, 2.43f, 1.2f, "Aluminio", false);
                RotuloEnX(rot, "PISO #4", 1.8f, 2.0f, XN - 0.1f, true);
            }

            ArmarAscensores(G(ints, "NucleoAscensores"), n);
            Inst(P("Estructura/Ascensores"), eq, (XA0 + XA1) / 2f, 0f, ZA, 0f, "Ascensores").transform.localScale = new Vector3((XA1 - XA0) / 4.4f, 1f, 1f);

            // Escalera: sube desde ZE hacia la fachada este; se baja de frente a los ascensores
            float xEsc = (XE0 + XE1) / 2f, zEsc = ZE + 1.4f;
            if (n < 4) Inst(P("Escaleras/Escalera_U"), est, xEsc, 0f, zEsc, 90f, "Escalera_U");
            else Baranda(est, "Baranda_HuecoEscalera", new Vector3(XE0, 0f, ZE - 0.02f), new Vector3(xEsc + 0.3f, 0f, ZE - 0.02f), 0.95f, "Vidrio", "MaderaClara");

            if (pb)
            {
                // Son dos salas de docentes, entre el pórtico y la escalera. La primera tiene la puerta hacia el hall
                // y la segunda hacia el pie de la escalera. La banca del hall va pegada al muro del frente.
                Muro(ints, "SalaDocentes_S", false, 1.8f, XD - 0.1f, XE0, 0f, HM, "ParedInterior", MURO,
                    new Hueco(-33.5f, 1.0f, 0f, 2.1f));
                Muro(ints, "SalaDocentes_O", true, XD, 1.9f, Z1 - 0.2f, 0f, HM, "ParedInterior", MURO);
                Muro(ints, "SalaDocentes_Division", true, XDM, 1.9f, Z1 - 0.2f, 0f, HM, "ParedInterior", MURO);
                Muro(ints, "SalaDocentes_E", true, XE0 - 0.1f, 1.9f, Z1 - 0.2f, 0f, HM, "ParedInterior", MURO, new Hueco(2.7f, 1.0f, 0f, 2.1f));
                Inst(P("Puertas/Puerta_Simple"), pue, -33.5f, 0f, 1.8f, 0f, "Puerta_SalaDocentes_1");
                Inst(P("Puertas/Puerta_Simple"), pue, XE0 - 0.1f, 0f, 2.7f, -90f, "Puerta_SalaDocentes_2");
                Rotulo(rot, "Sala de Docentes", -32.2f, 1.75f, 1.7f, true);
                BB(rot, "Letrero_SalaDocentes", XE0, 2.25f, 2.2f, XE0 + 0.02f, 2.65f, 3.2f, "PanelAzul", false);
                Texto(rot, "Letrero_SalaDocentes_Texto", "SALA DE DOCENTES", new Vector3(XE0 + 0.03f, 2.45f, 2.7f), -90f, 2f, Color.white, 0.9f, 0.3f);
                ArmarSalaTrabajo(G(amb, "Sala_de_Docentes_1", (XD + XDM) / 2f, 0f, 4.85f));
                ArmarSalaReuniones(G(amb, "Sala_de_Docentes_2", (XDM + XE0 - 0.1f) / 2f, 0f, 4.85f));

                // Guardia: cerrado y sin nada adentro, debajo de la escalera, con frente de madera
                float xg = xEsc;   // entre los dos tramos: la guardia queda entera debajo de la segunda subida
                Muro(ints, "Guardia_Frente", false, 5.0f, xg, XN - 0.1f, 0f, 2.2f, "MaderaOscura", 0.1f, new Hueco(-21.2f, 1.0f, 0f, 2.1f));
                BB(ints, "Guardia_Lado", xg - 0.05f, 0f, 5.05f, xg + 0.05f, 1.35f, Z1 - 0.2f, "MaderaOscura");
                Cerrar(Inst(P("Puertas/Puerta_Simple"), pue, -21.2f, 0f, 5.0f, 0f, "Puerta_Guardia"));
                Rotulo(rot, "Guardia", -22.6f, 1.75f, 4.95f, true);
                BB(ints, "Columna_Escalera", xEsc - 0.15f, 0f, ZE - 0.2f, xEsc + 0.15f, HM, ZE + 0.1f, "ConcretoBlanco");

                // Sistemas y Cajas, en el muro del fondo del hall
                Cerrar(Inst(P("Puertas/Puerta_Simple"), pue, XN, 0f, 3.9f, 90f, "Puerta_Sistemas"));
                RotuloEnX(rot, "Sistemas", 3.9f, 2.35f, XN - 0.1f, true);
                Ventana(ints, "Ventanilla_Cajas", true, XN, 0.6f, 2.6f, 0.95f, 2.2f, "Vidrio", 0.8f);
                for (int i = 0; i < 5; i++)
                    BB(eq, "Reja_Cajas_" + i, XN - 0.16f, 1.05f + i * 0.25f, -0.7f, XN - 0.13f, 1.08f + i * 0.25f, 1.9f, "Aluminio", false);
                BB(eq, "Meson_Cajas", XN - 0.45f, 0.9f, -0.85f, XN - 0.1f, 0.95f, 2.05f, "Granito");
                BB(eq, "TV_Cajas", XN - 0.16f, 2.4f, 1.0f, XN - 0.1f, 2.95f, 2.0f, "PlasticoNegro", false);
                RotuloEnX(rot, "Cajas", 0.2f, 2.45f, XN - 0.1f, true);

            }
            else
            {
                OficinasAscensor(ints, pue, rot);
                if (n == 4) SalonPiso4(ints, pue, eq, G(amb, "Salon_Piso4"));
                // Pisos 2 y 3: vidrio azul cerrado entre la escalera y las oficinas del ascensor; el frente queda sin acceso
                if (n == 2 || n == 3) ParedBlindex(ints, "Blindex_Frente", true, XE0 - 0.1f, ZOA, ZE);
                Muro(ints, "MuroEscalera_O", true, XE0 - 0.1f, ZE, Z1 - 0.2f, 0f, HM, "ParedInterior", MURO);
                Inst(P("Mobiliario/Banca"), eq, XN + M + M / 2f + 0.8f, 0f, PZ - 0.3f, 0f, "Banca");
                if (n == 4) Inst(P("Mobiliario/Banca"), eq, XN + 4f * M + M / 2f + 0.8f, 0f, PZ - 0.3f, 0f, "Banca");
            }
            if (!pb)
            {
                // El tubo del techo se acorta para que no atraviese el muro del núcleo (X = -20)
                var tuboNucleo = Inst(P("Mobiliario/GabineteIncendio"), eq, -18.9f, 0f, -PZ, 0f, "GabineteIncendio").transform.Find("TuboTecho");
                tuboNucleo.localPosition = new Vector3(-0.32f, 3.2f, 0.06f);
                tuboNucleo.localScale = new Vector3(1.3f, 0.07f, 0.07f);
            }
            var gab = Inst(P("Mobiliario/GabineteIncendio"), eq, pb ? X_FIN_PASO - MURO / 2f : n <= 3 ? 18f : 23.1f, 0f, pb ? ZSE : n <= 3 ? -PZ : PZ, pb ? -90f : n <= 3 ? 0f : 180f, "GabineteIncendio");
            if (pb)
            {
                // El paso entre los baños es angosto: el tubo del techo se acorta para que no atraviese las paredes
                var tubo = gab.transform.Find("TuboTecho");
                tubo.localPosition = new Vector3(-0.31f, 3.2f, 0.06f);
                tubo.localScale = new Vector3(1.28f, 0.07f, 0.07f);
            }

            if (n == 4) Texto(fach, "236_Fondo", "236", new Vector3(X1 + 0.03f, 1.6f, 4.6f), -90f, 40f, Color.white, 5.5f, 3.2f);
            return t.gameObject;
        }

        const float XB_BANOS = 24f;   // comienzo de los baños de planta baja (pared que tapa la vista)
        const float XB_PUERTA = 25.6f; // pared de la puerta de cada baño
        const float ZB_BANO_ESTAC = -1.2f, ZB_BANO_CANCHA = 1.2f; // borde de cada baño hacia el paso a la salida de emergencia
        const float ZSE = (ZB_BANO_ESTAC + ZB_BANO_CANCHA) / 2f; // centro del paso entre los baños
        const float X_FIN_PASO = 27.6f; // pared que cierra el paso entre los baños

        static void Cerrar(GameObject puerta)
        {
            foreach (var t in puerta.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Hoja")) t.localRotation = Quaternion.identity;
        }

        const float XBX = 18.3f;   // lado del blindex que da al paso

        // Paño de vidrio azul opaco con parantes de aluminio. enZ: la pared corre a lo largo de Z.
        static void ParedBlindex(Transform p, string n, bool enZ, float fijo, float a0, float a1)
        {
            var g = G(p, n);
            B(g, "Vidrio", V(enZ, (a0 + a1) / 2f, HM / 2f, fijo), S(enZ, a1 - a0, HM, 0.1f), "AzulBlindex");
            int nd = Mathf.Max(1, Mathf.RoundToInt((a1 - a0) / 1.25f));
            for (int i = 0; i <= nd; i++)
                B(g, "Parante_" + i, V(enZ, a0 + (a1 - a0) * i / nd, HM / 2f, fijo), S(enZ, 0.05f, HM, 0.14f), "Aluminio", false);
            B(g, "Travesano", V(enZ, (a0 + a1) / 2f, 2.4f, fijo), S(enZ, a1 - a0, 0.05f, 0.14f), "Aluminio", false);
        }

        // Planta baja según el dibujo del usuario (05/12/2026). Sin pasillo central: cada ambiente ocupa el ancho entre
        // la galería (Z = -5) y la fachada de la cancha (Z = 8). Solo la biblioteca lleva muebles; Sistemas, Cajas,
        // los centros y los baños quedan cerrados y vacíos.
        static void InteriorPB(Transform ints, Transform pue, Transform amb, Transform rot)
        {
            float x1 = XN + M, x3 = XN + 3f * M, x4 = XN + 4f * M;
            float za = ZG + 0.1f, zb = Z1 - 0.2f;
            Muro(ints, "Division_Sistemas_Cajas", false, 2.8f, XN + 0.1f, x1, 0f, HM, "ParedInterior", MURO);
            Muro(ints, "Muro_Biblioteca_O", true, x1, za, zb, 0f, HM, "ParedInterior", MURO);
            Muro(ints, "Muro_Biblioteca_E", true, x3, za, zb, 0f, HM, "ParedInterior", MURO);
            Muro(ints, "Division_Centros", false, 0.5f, x3 + 0.1f, x4 - 0.1f, 0f, HM, "ParedInterior", MURO);
            Muro(ints, "Muro_Centros_Bindex", true, x4, za, zb, 0f, HM, "ParedInterior", MURO);
            // Baños, uno a cada lado del paso a la salida de emergencia, los dos del mismo tamaño
            ArmarBanoPB(ints, pue, rot, G(amb, "Bano_Varones"), 1f, ZB_BANO_CANCHA, zb, true);
            ArmarBanoPB(ints, pue, rot, G(amb, "Bano_Damas"), -1f, ZB_BANO_ESTAC, Z0 + 0.2f, false);

            Muro(ints, "Cierre_Paso_Banos", true, X_FIN_PASO, ZB_BANO_ESTAC, ZB_BANO_CANCHA, 0f, HM, "ParedInterior", MURO);

            ArmarBiblioteca(G(amb, "Biblioteca"), x1 + 0.1f, x3 - 0.1f, za, zb);
        }

        // Un baño de planta baja. s: +1 hacia la cancha, -1 hacia la galería; borde: lado del paso; fondo: fachada.
        // Se entra por un vestíbulo tapado por una pared; lavamanos junto a la puerta y cubículos cerrados enfrente.
        static void ArmarBanoPB(Transform ints, Transform pue, Transform rot, Transform r, float s, float borde, float fondo, bool varones)
        {
            string n = varones ? "Varones" : "Damas";
            float zh = borde + s * 1.4f, zd = borde + s * 0.7f;
            System.Action<string, float, float, float> pared = (nombre, x, a, b) =>
                Muro(ints, nombre, true, x, Mathf.Min(a, b), Mathf.Max(a, b), 0f, HM, "ParedInterior", MURO);
            pared("Bano_Tapa_" + n, XB_BANOS, borde, fondo);
            Muro(ints, "Bano_Vestibulo_" + n, false, zh, XB_BANOS, XB_PUERTA, 0f, HM, "ParedInterior", MURO);
            Muro(ints, "Bano_Puerta_Pared_" + n, true, XB_PUERTA, Mathf.Min(borde, fondo), Mathf.Max(borde, fondo), 0f, HM, "ParedInterior", MURO,
                new Hueco(zd, 1.0f, 0f, 2.1f));
            Muro(ints, "Bano_Paso_" + n, false, borde + s * 0.07f, XB_PUERTA - 0.1f, X1 - 0.2f, 0f, HM, "ParedInterior", MURO);
            Inst(P("Puertas/Puerta_Simple"), pue, XB_PUERTA, 0f, zd, 90f, "Puerta_Bano_" + n);
            Rotulo(rot, n, 26.5f, 1.75f, borde - s * 0.03f, s > 0);

            float x0 = XB_PUERTA + 0.08f;
            float largo = Mathf.Abs(fondo - zh), paso = (largo - 0.1f) / 5f;
            System.Func<float, float> Z = d => zh + s * d;   // distancia desde el vestíbulo hacia la ventana
            System.Action<string, float, float, float, float, float, float, string> pieza = (nombre, ax, ay, da, bx, by, db, mat) =>
                BB(r, nombre, ax, ay, Mathf.Min(Z(da), Z(db)), bx, by, Mathf.Max(Z(da), Z(db)), mat, false);

            // Cinco puestos junto a la pared de la puerta: en varones, los dos del final son urinarios
            int lavamanos = varones ? 3 : 5;
            pieza("Meson", x0, 0.8f, 0.08f, x0 + 0.55f, 0.86f, 0.08f + lavamanos * paso, "Granito");
            pieza("MesonFrente", x0 + 0.5f, 0.68f, 0.08f, x0 + 0.55f, 0.8f, 0.08f + lavamanos * paso, "Granito");
            for (int i = 0; i < 5; i++)
            {
                float d = 0.08f + (i + 0.5f) * paso;
                if (i < lavamanos)
                {
                    pieza("Lavamanos_" + i, x0 + 0.1f, 0.855f, d - 0.2f, x0 + 0.45f, 0.865f, d + 0.2f, "BlancoAire");
                    pieza("Grifo_" + i, x0 + 0.05f, 0.86f, d - 0.02f, x0 + 0.18f, 1.0f, d + 0.02f, "Aluminio");
                    pieza("Espejo_" + i, x0 + 0.03f, 1.1f, d - 0.28f, x0 + 0.05f, 2.1f, d + 0.28f, "Aluminio");   // sale del muro (su cara está en x0 + 0.02)
                }
                else
                {
                    pieza("Urinario_" + i, x0, 0.45f, d - 0.19f, x0 + 0.32f, 1.1f, d + 0.19f, "BlancoAire");
                    pieza("Urinario_Separador_" + i, x0, 0.4f, d - paso / 2f, x0 + 0.4f, 1.5f, d - paso / 2f + 0.03f, "Locker");
                }
            }

            // Cinco cubículos cerrados contra la pared del fondo
            float xc = X1 - 1.55f, total = Mathf.Abs(fondo - borde) - 0.14f, ancho = total / 5f, d0 = 0.14f - 1.4f;
            for (int i = 0; i <= 5; i++)
                pieza("Division_" + i, xc, 0.15f, d0 + i * ancho - 0.02f, X1 - 0.2f, 2.1f, d0 + i * ancho + 0.02f, "Locker");
            for (int i = 0; i < 5; i++)
            {
                pieza("Cubiculo_Frente_" + i, xc, 0.15f, d0 + i * ancho, xc + 0.04f, 2.1f, d0 + (i + 1) * ancho, "Locker");
                pieza("Cubiculo_Puerta_" + i, xc - 0.02f, 0.2f, d0 + i * ancho + 0.16f, xc, 2.0f, d0 + (i + 1) * ancho - 0.16f, "BlancoAire");
                pieza("Cubiculo_Manija_" + i, xc - 0.05f, 1.0f, d0 + i * ancho + 0.2f, xc - 0.02f, 1.1f, d0 + i * ancho + 0.28f, "Aluminio");
            }
            // Colisiones: mesón y bloque de cubículos
            BB(r, "Col_Cubiculos", xc, 0f, Mathf.Min(borde, fondo) + 0.1f, X1 - 0.2f, 0.15f, Mathf.Max(borde, fondo) - 0.1f, "ParedInterior");
            BB(r, "Col_Meson", x0, 0f, Mathf.Min(Z(0.08f), Z(largo - 0.02f)), x0 + 0.4f, 0.8f, Mathf.Max(Z(0.08f), Z(largo - 0.02f)), "ParedInterior");
        }

        const float XOF = -31.4f;   // frente de las oficinas del piso 1 (sobre el balcón)
        const float ZOF = 2.2f;   // lado de esas oficinas hacia el paso a la terraza
        const float ZOA = -3.2f;  // frente de vidrio de las oficinas junto a los ascensores

        // Oficinas del piso 1 (dibujo del usuario). Cerradas y vacías: una junto a la escalera y otra del lado del
        // estacionamiento, ambas quitándole tamaño al balcón; a los dos lados de los ascensores, sus frentes de vidrio.
        static void OficinasPiso1(Transform ints, Transform pue, Transform rot)
        {
            float zs = Z0 + 0.2f, zn = Z1 - 0.2f, xe = XE0 - 0.1f;
            foreach (var s in new[] { -1f, 1f })
            {
                float fondo = s > 0f ? zn : zs;
                string n = s > 0f ? "Escalera" : "Estacionamiento";
                float zm = (s * ZOF + fondo) / 2f;
                Muro(ints, "Oficina_Frente_" + n, true, XOF, Mathf.Min(s * ZOF, fondo), Mathf.Max(s * ZOF, fondo), 0f, HM, "ConcretoBlanco", MURO,
                    new Hueco(zm, 2.6f, 1.0f, 2.7f));
                Ventana(ints, "Oficina_Ventana_" + n, true, XOF, zm, 2.6f, 1.0f, 2.7f, "VidrioEsmerilado");
                Muro(ints, "Oficina_Costado_" + n, false, fondo, XOF, xe, 0f, HM, "ConcretoBlanco", MURO);
                ParedBlindex(ints, "Oficina_Blindex_" + n, false, s * ZOF, XOF, xe);
                // Puerta cerrada, marcada con su marco y manija
                float zm2 = s * (ZOF - 0.09f);
                foreach (var dx in new[] { -0.55f, 0.55f })
                    BB(ints, "Oficina_Marco", -29.2f + dx - 0.035f, 0f, zm2 - 0.02f, -29.2f + dx + 0.035f, 2.4f, zm2 + 0.02f, "Aluminio", false);
                BB(ints, "Oficina_Manija", -28.8f, 0.9f, zm2 - 0.04f, -28.76f, 1.3f, zm2 + 0.04f, "Aluminio", false);
                Rotulo(rot, "Oficina", -29.2f, 2.65f, s * (ZOF - 0.1f), s > 0f);
            }
            // La oficina de la escalera cierra contra el muro de la escalera
            Muro(ints, "Oficina_Escalera_Muro", true, xe, ZOF, ZE, 0f, HM, "ParedInterior", MURO);
            // Paso entre la oficina del estacionamiento y los ascensores
            Muro(ints, "Oficina_Lado_Ascensor", true, xe, ZOA, -ZOF, 0f, HM, "ParedInterior", MURO);
        }

        // Salón del frente del piso 4: se entra por un paño todo de vidrio con puerta doble. Lleno de mesas y sillas
        // mirando a la pizarra (lado del estacionamiento), con una tarima de un escalón delante de ella.
        static void SalonPiso4(Transform ints, Transform pue, Transform eq, Transform r)
        {
            float x = XE0 - 0.1f, zs = Z0 + 0.2f;
            float[,] panos = { { ZOA, -1.2f }, { 1.2f, ZE } };
            for (int i = 0; i < 2; i++)
            {
                float a = panos[i, 0], b = panos[i, 1];
                BB(ints, "Salon_Vidrio_" + i, x - 0.03f, 0f, a, x + 0.03f, HM, b, "Vidrio");
                foreach (var z in new[] { a + 0.025f, (a + b) / 2f, b - 0.025f })
                    BB(ints, "Salon_Parante", x - 0.05f, 0f, z - 0.025f, x + 0.05f, HM, z + 0.025f, "Aluminio", false);
            }
            BB(ints, "Salon_Vidrio_Alto", x - 0.03f, 2.4f, -1.2f, x + 0.03f, HM, 1.2f, "Vidrio", false);
            BB(ints, "Salon_Travesano", x - 0.05f, 2.38f, ZOA, x + 0.05f, 2.43f, ZE, "Aluminio", false);
            Inst(P("Puertas/Puerta_Vidrio_Doble"), pue, x, 0f, 0f, 90f, "Puerta_Salon");

            const float xc = -32.8f, tarima = 0.18f;   // la altura de un escalón
            BB(r, "Tarima", xc - 3.2f, 0f, zs, xc + 3.2f, tarima, zs + 1.8f, "Granito");
            Inst(P("Mobiliario/Pizarra"), r, xc, tarima, zs, 0f, "Pizarra_Salon");

            foreach (var mx in new[] { -36.9f, -35.5f, -33.1f, -31.7f, -29.5f })
                for (int f = 0; f < 9; f++)
                {
                    float mz = -4.4f + f * 1.38f;
                    Inst(P("Mobiliario/MesaDoble"), r, mx, 0f, mz, 90f, "Mesa");
                    foreach (var dx in new[] { -0.3f, 0.3f })
                        Inst(P("Mobiliario/Silla"), r, mx + dx, 0f, mz + 0.5f, -90f, "Silla");
                }
        }

        // Oficinas a los dos lados de los ascensores (pisos 1 a 4)
        static void OficinasAscensor(Transform ints, Transform pue, Transform rot)
        {
            float zs = Z0 + 0.2f, xe = XE0 - 0.1f;
            float[,] frentes = { { XE0 - 0.1f, XA0 }, { XA1, XN } };
            for (int i = 0; i < 2; i++)
            {
                float a = frentes[i, 0], b = frentes[i, 1], c = (a + b) / 2f;
                Muro(ints, "Oficina_Vidrio_" + i, false, ZOA, a, b, 0f, HM, "VidrioEsmerilado", 0.08f, new Hueco(c, 1.0f, 0f, 2.1f));
                Cerrar(Inst(P("Puertas/Puerta_Simple"), pue, c, 0f, ZOA, 0f, "Puerta_Oficina_Ascensor_" + i));
                Rotulo(rot, "Oficina", c, 2.35f, ZOA + 0.05f, false);
            }
            Muro(ints, "Oficina_Separacion", true, xe, zs, ZOA, 0f, HM, "ParedInterior", MURO);
            // División detrás de los ascensores
            Muro(ints, "Oficina_Detras_Division", true, -23.7f, zs, ZG - 0.1f, 0f, HM, "ParedInterior", MURO);
        }

        // Sala abierta del piso 1 (foto y dibujo del usuario): pared verde y franja roja bajo las ventanas. En los dos
        // costados, un mesón contra la pared con un banco del mismo largo; en el medio, bancas. s: +1 cancha, -1 estacionamiento.
        static void ArmarSalaAbierta(Transform r, float xa, float xb, float s)
        {
            float fondo = s > 0f ? Z1 - 0.2f : Z0 + 0.2f, borde = s * (PZ + 0.2f);
            float xc = (xa + xb) / 2f, zc = (fondo + borde) / 2f, largo = Mathf.Abs(fondo - borde) - 1.0f;
            float z0 = zc - largo / 2f, z1 = zc + largo / 2f;
            System.Action<string, float, float, float, float, float, float, string, bool> c = (n, ax, ay, az, bx, by, bz, mat, col) =>
                BB(r, n, Mathf.Min(ax, bx), ay, Mathf.Min(az, bz), Mathf.Max(ax, bx), by, Mathf.Max(az, bz), mat, col);
            c("Pared_Verde", xa, 0.05f, borde, xa + 0.02f, 3.2f, fondo, "PanelLima", false);
            c("Franja_Roja", xa, 0.05f, fondo - s * 0.02f, xb, 1.0f, fondo, "PanelRojo", false);
            c("Pilar_Rojo", xc - 0.2f, 1.0f, fondo - s * 0.02f, xc + 0.2f, 3.2f, fondo, "PanelRojo", false);
            foreach (var lado in new[] { -1f, 1f })
            {
                float pared = lado < 0f ? xa + 0.02f : xb;
                float d = -lado;   // hacia el centro de la sala
                c("Meson", pared, 0.74f, z0, pared + d * 0.65f, 0.79f, z1, "MaderaOscura", true);
                c("Banco", pared + d * 0.95f, 0.42f, z0, pared + d * 1.3f, 0.47f, z1, "MaderaOscura", true);
                foreach (var z in new[] { z0 + 0.1f, zc, z1 - 0.16f })
                {
                    c("Pata_Meson", pared + d * 0.5f, 0f, z, pared + d * 0.56f, 0.74f, z + 0.06f, "MetalGris", false);
                    c("Pata_Banco", pared + d * 1.0f, 0f, z, pared + d * 1.25f, 0.42f, z + 0.06f, "MetalGris", false);
                }
            }
            foreach (var dx in new[] { -1.3f, -0.8f, 0.8f, 1.3f })
                Inst(P("Mobiliario/BancaLarga"), r, xc + dx, 0f, zc, 90f, "Banca_Centro");
        }

        // Biblioteca: al comienzo, la atención (mostrador y estantes); después, la sala de lectura con mesas largas
        static void ArmarBiblioteca(Transform r, float xa, float xb, float za, float zb)
        {
            float xm = xa + 4.3f;   // pared de la atención
            // Paredes según el dibujo: cierran la atención por el lado de la cancha
            BB(r, "Pared_Atencion", xm - 0.1f, 0f, 1.5f, xm + 0.1f, HM, zb, "ParedInterior");
            BB(r, "Pared_Atencion_Lado", xm - 2.5f, 0f, 1.4f, xm + 0.1f, HM, 1.6f, "ParedInterior");
            BB(r, "Mostrador", xm - 0.3f, 0f, -1.6f, xm + 0.3f, 1.05f, 1.4f, "MaderaOscura");
            BB(r, "Mostrador_Tapa", xm - 0.4f, 1.05f, -1.6f, xm + 0.4f, 1.1f, 1.4f, "Granito", false);
            // Rincón junto a la entrada: dos paredes y una puerta
            BB(r, "Pared_Entrada", -6.9f, 0f, za, -6.7f, HM, -3.4f, "ParedInterior");
            Muro(r, "Pared_Entrada_Puerta", false, -3.4f, -8.2f, -6.9f, 0f, HM, "ParedInterior", 0.15f, new Hueco(-7.55f, 1.0f, 0f, 2.1f));
            BB(r, "Pared_Entrada_Tope", -8.3f, 0f, -3.475f, -8.15f, HM, -2.8f, "ParedInterior");
            Inst(P("Puertas/Puerta_Simple"), r, -7.55f, 0f, -3.4f, 180f, "Puerta_Rincon");
            foreach (var z in new[] { 0.2f, 4.5f })
            {
                Inst(P("Mobiliario/Escritorio"), r, xm - 1.4f, 0f, z, 180f);
                Inst(P("Mobiliario/PC"), r, xm - 1.4f, 0.75f, z, 180f);
                Inst(P("Mobiliario/Silla"), r, xm - 2.05f, 0f, z, 180f);
            }
            // Dos mesas redondas (los círculos del dibujo)
            foreach (var x in new[] { -2.5f, 0.6f })
            {
                Inst(P("Mobiliario/MesaRedonda"), r, x, 0f, 1.2f, 0f);
                Inst(P("Mobiliario/Silla"), r, x - 0.8f, 0f, 1.2f, 180f);
                Inst(P("Mobiliario/Silla"), r, x + 0.8f, 0f, 1.2f, 0f);
            }
            for (float z = za + 1.0f; z < zb - 0.6f; z += 1.2f) Inst(P("Mobiliario/Estante"), r, xa, 0f, z, 90f);

            // Mesas largas (los cuadros amarillos del dibujo): cuatro del lado de la cancha y dos del lado de la galería
            var mesas = new List<Vector2> { new Vector2(-5.4f, 4.7f), new Vector2(-2.6f, 4.7f), new Vector2(0.2f, 4.7f), new Vector2(3.0f, 4.7f),
                                            new Vector2(1.5f, -2.2f), new Vector2(3.8f, -2.2f),
                                            new Vector2(-3.2f, -2.2f), new Vector2(-0.9f, -2.2f) };
            for (int i = 0; i < mesas.Count; i++)
            {
                var m = G(r, "Mesa_Lectura_" + i, mesas[i].x, 0f, mesas[i].y);
                BB(m, "Tablero", -0.45f, 0.72f, -1.4f, 0.45f, 0.75f, 1.4f, "MesaBlanca", false);
                BB(m, "Pata1", -0.4f, 0f, -1.3f, 0.4f, 0.72f, -1.26f, "MetalNegro", false);
                BB(m, "Pata2", -0.4f, 0f, 1.26f, 0.4f, 0.72f, 1.3f, "MetalNegro", false);
                Col(m, new Vector3(0f, 0.375f, 0f), new Vector3(0.9f, 0.75f, 2.8f));
                for (int j = 0; j < 3; j++)
                {
                    Inst(P("Mobiliario/Silla"), m, -0.7f, 0f, -0.9f + j * 0.9f, 180f);
                    Inst(P("Mobiliario/Silla"), m, 0.7f, 0f, -0.9f + j * 0.9f, 0f);
                }
            }
        }

        // Celosía central del frente (pisos 2 a 4), sobre la entrada principal
        static void CelosiaFrente(Transform p)
        {
            var g = G(p, "Celosia_Frente");
            int i = 0;
            for (float y = -LOSA + 0.15f; y < HM - 0.05f; y += 0.3f)
                BB(g, "Lama_" + (i++), XF - 0.38f, y, -1.8f, XF - 0.2f, y + 0.06f, 1.8f, "ConcretoBlanco", false);
            BB(g, "Marco_O", XF - 0.45f, -LOSA, -1.95f, XF - 0.02f, HM, -1.8f, "ConcretoBlanco");
            BB(g, "Marco_E", XF - 0.45f, -LOSA, 1.8f, XF - 0.02f, HM, 1.95f, "ConcretoBlanco");
        }

        // Pórtico de la entrada principal: dos columnas grises de doble altura (planta baja y piso 1)
        // unidas arriba por una viga con el nombre de la facultad
        static void Portal(Transform p)
        {
            var g = G(p, "Portico");
            const float x0 = XF - 1.0f, x1 = XF - 0.02f, alto = 2f * H;
            BB(g, "Columna_Oeste", x0, 0f, -2.6f, x1, alto, -1.95f, "GrisOscuro");
            BB(g, "Columna_Este", x0, 0f, 1.95f, x1, alto, 2.6f, "GrisOscuro");
            BB(g, "Viga", x0, alto - 0.45f, -2.6f, x1, alto, 2.6f, "GrisOscuro");
            Texto(g, "Texto_FICCT", "FICCT", new Vector3(x0 - 0.01f, alto - 0.225f, 0f), 90f, 4f, Color.white, 3.4f, 0.38f);
        }

        static void MuroPasillo(Transform muros, Transform puertas, Transform rotulos, bool este, Amb[] prog)
        {
            float z = este ? PZ + 0.1f : -(PZ + 0.1f);
            float cara = este ? PZ : -PZ;
            var hs = new List<Hueco>();
            var vents = new List<Vector2>();
            for (int k = 0; k < prog.Length; k++)
            {
                float xa = XN + k * M, xb = FinModulo(k), c = (xa + xb) / 2f;
                var a = prog[k];
                if (a.tipo == Tipo.SalaAbierta)
                {
                    hs.Add(new Hueco(c, xb - xa - 0.2f, 0f, HM));   // sin pared ni puerta hacia el pasillo
                    continue;
                }
                if (a.tipo == Tipo.HallLateral)
                {
                    hs.Add(new Hueco(c, 3.0f, 0f, 2.6f));
                    continue;
                }
                bool grande = PuertaGrande(a.tipo);
                float wd = grande ? 1.6f : 1.0f, hd = grande ? 2.2f : 2.1f;
                float xd = (este && a.tipo != Tipo.AuditorioCont) ? xa + 1.4f : xb - 1.4f;
                hs.Add(new Hueco(xd, wd, 0f, hd));
                float ca, cb;
                if (xd < c) { ca = xd + wd / 2f + 0.4f; cb = xb - 0.4f; }
                else { ca = xa + 0.4f; cb = xd - wd / 2f - 0.4f; }
                hs.Add(new Hueco((ca + cb) / 2f, cb - ca, 2.4f, 3.05f));
                vents.Add(new Vector2((ca + cb) / 2f, cb - ca));
                Inst(P(grande ? "Puertas/Puerta_Aula" : "Puertas/Puerta_Simple"), puertas, xd, 0f, z, este ? 0f : 180f, "Puerta_" + a.nombre);
                float xr = xd < c ? xd + wd / 2f + 0.55f : xd - wd / 2f - 0.55f;
                Rotulo(rotulos, a.nombre, xr, 1.75f, cara, este);
            }
            Muro(muros, este ? "MuroPasilloEste" : "MuroPasilloOeste", false, z, XN + 0.1f, XB_BANOS, 0f, HM, "ParedInterior", MURO, hs.ToArray());
            for (int i = 0; i < vents.Count; i++)
                Ventana(muros, (este ? "ClaristorioE_" : "ClaristorioO_") + i, false, z, vents[i].x, vents[i].y, 2.4f, 3.05f, "Vidrio", 1.6f);
        }

        // Placa con el nombre del ambiente sobre un muro paralelo a X.
        // mirandoMenosZ = true si la cara visible mira hacia -Z.
        static void Rotulo(Transform p, string texto, float x, float y, float caraZ, bool mirandoMenosZ)
        {
            float s = mirandoMenosZ ? -1f : 1f;
            float ancho = 0.085f * texto.Length + 0.14f;
            var g = G(p, "Rotulo_" + texto);
            BB(g, "Placa", x - ancho / 2f, y - 0.1f, caraZ, x + ancho / 2f, y + 0.1f, caraZ + s * 0.015f, "PlasticoNegro", false);
            Texto(g, "Texto", texto, new Vector3(x, y, caraZ + s * 0.02f), mirandoMenosZ ? 0f : 180f, 1.6f, Color.white, ancho - 0.06f, 0.18f);
        }

        // Lo mismo sobre un muro paralelo a Z (cara en X = caraX)
        static void RotuloEnX(Transform p, string texto, float z, float y, float caraX, bool mirandoMenosX)
        {
            float s = mirandoMenosX ? -1f : 1f;
            float ancho = 0.085f * texto.Length + 0.14f;
            var g = G(p, "Rotulo_" + texto);
            BB(g, "Placa", caraX, y - 0.1f, z - ancho / 2f, caraX + s * 0.015f, y + 0.1f, z + ancho / 2f, "PlasticoNegro", false);
            Texto(g, "Texto", texto, new Vector3(caraX + s * 0.02f, y, z), mirandoMenosX ? 90f : -90f, 1.6f, Color.white, ancho - 0.06f, 0.18f);
        }

        static float CentroCabina(int i) => (XA0 + XA1) / 2f + (i == 0 ? -1f : 1f);

        // Caja gris de los ascensores en un piso: dos cabinas huecas de 4 personas, con puertas corredizas hacia +Z,
        // botón de llamada afuera y botonera adentro. El piso de la cabina es la losa del edificio.
        static void ArmarAscensores(Transform p, int n)
        {
            float z0 = ZG - 0.1f, xm = (XA0 + XA1) / 2f;
            BB(p, "Fondo", XA0, 0f, z0, XA1, HM, z0 + 0.1f, "GrisOscuro");
            BB(p, "Lado_O", XA0, 0f, z0 + 0.1f, XA0 + 0.08f, HM, ZA - 0.1f, "GrisOscuro");
            BB(p, "Lado_E", XA1 - 0.08f, 0f, z0 + 0.1f, XA1, HM, ZA - 0.1f, "GrisOscuro");
            BB(p, "Division", xm - 0.05f, 0f, z0 + 0.1f, xm + 0.05f, HM, ZA - 0.1f, "GrisOscuro");
            BB(p, "Techo_Cabinas", XA0 + 0.08f, 2.4f, z0 + 0.1f, XA1 - 0.08f, 2.45f, ZA - 0.1f, "Aluminio");
            float desde = XA0;
            for (int i = 0; i < 2; i++)
            {
                float c = CentroCabina(i), lado = i == 0 ? -1f : 1f;
                // Pared del frente en dos hojas finas; la puerta corrediza se esconde entre ellas
                foreach (var z in new[] { ZA - 0.09f, ZA })
                    BB(p, "Frente", desde, 0f, z - 0.01f, c - 0.5f, HM, z, "GrisOscuro");
                BB(p, "Dintel", c - 0.5f, 2.1f, ZA - 0.1f, c + 0.5f, HM, ZA, "GrisOscuro");
                desde = c + 0.5f;

                var puerta = G(p, "Puerta_" + i, c, 0f, ZA - 0.045f);
                var comp = puerta.gameObject.AddComponent<PuertaAscensor>();
                comp.cabina = i;
                comp.piso = n;
                var izq = G(puerta, "HojaIzq", -0.25f, 0f, 0f);
                B(izq, "Panel", new Vector3(0f, 1.05f, 0f), new Vector3(0.5f, 2.1f, 0.04f), "Beige");
                var der = G(puerta, "HojaDer", 0.25f, 0f, 0f);
                B(der, "Panel", new Vector3(0f, 1.05f, 0f), new Vector3(0.5f, 2.1f, 0.04f), "Beige");
                comp.hojaIzquierda = izq;
                comp.hojaDerecha = der;

                // Indicador de piso, afuera sobre la puerta y adentro sobre la puerta
                B(p, "Indicador_" + i, new Vector3(c, 2.45f, ZA + 0.02f), new Vector3(0.7f, 0.26f, 0.04f), "PlasticoNegro", false);
                Texto(p, "Indicador_Texto_" + i, "PB", new Vector3(c, 2.45f, ZA + 0.045f), 180f, 1.4f, Color.white, 0.68f, 0.24f);
                B(p, "Indicador_Dentro_" + i, new Vector3(c, 2.25f, ZA - 0.115f), new Vector3(0.7f, 0.22f, 0.03f), "PlasticoNegro", false);
                Texto(p, "Indicador_DentroTexto_" + i, "PB", new Vector3(c, 2.25f, ZA - 0.135f), 0f, 1.2f, Color.white, 0.68f, 0.2f);
                comp.indicadores = new[]
                {
                    p.Find("Indicador_Texto_" + i).GetComponentInChildren<TMP_Text>(),
                    p.Find("Indicador_DentroTexto_" + i).GetComponentInChildren<TMP_Text>()
                };

                // Botón de llamada
                var llamar = B(p, "Boton_Llamar_" + i, new Vector3(c + lado * 0.72f, 1.15f, ZA + 0.03f), new Vector3(0.16f, 0.24f, 0.06f), "Amarillo");
                var bl = llamar.AddComponent<BotonAscensor>();
                bl.cabina = i;
                bl.piso = n;
                bl.deLlamada = true;

                // Botonera interior, en la pared exterior de cada cabina
                float x = i == 0 ? XA0 + 0.1f : XA1 - 0.1f;
                for (int d = 0; d <= 4; d++)
                {
                    float y = 0.85f + d * 0.2f;
                    var boton = B(p, "Boton_" + i + "_" + d, new Vector3(x, y, ZA - 0.7f), new Vector3(0.04f, 0.15f, 0.22f), "Aluminio");
                    var b = boton.AddComponent<BotonAscensor>();
                    b.cabina = i;
                    b.piso = d;
                    Texto(p, "Boton_Texto_" + i + "_" + d, d == 0 ? "PB" : d.ToString(), new Vector3(x - lado * 0.025f, y, ZA - 0.7f),
                        i == 0 ? -90f : 90f, 1.1f, Color.black, 0.2f, 0.14f);
                }

                var luz = G(p, "Luz_" + i, c, 2.25f, (z0 + ZA) / 2f).gameObject.AddComponent<Light>();
                luz.type = LightType.Point;
                luz.range = 2.6f;
                luz.intensity = 1.2f;
            }
            foreach (var z in new[] { ZA - 0.09f, ZA })
                BB(p, "Frente", desde, 0f, z - 0.01f, XA1, HM, z, "GrisOscuro");
        }

        // Las dos salas de docentes de planta baja. Origen en el centro de cada una; el muro de la fachada queda en +Z.
        // Primera sala (interior de 3,25 × 5,9 m): escritorios de trabajo.
        static void ArmarSalaTrabajo(Transform r)
        {
            foreach (var z in new[] { 0.2f, 2.0f })
            {
                Inst(P("Mobiliario/Escritorio"), r, -0.6f, 0f, z, 0f);
                Inst(P("Mobiliario/PC"), r, -0.6f, 0.75f, z, 0f);
                Inst(P("Mobiliario/Silla"), r, 0.05f, 0f, z, 0f);
            }
            Inst(P("Mobiliario/Estante"), r, -1.62f, 0f, -1.4f, 90f);
            Inst(P("Mobiliario/AireSplit"), r, 1.62f, 2.75f, 1.2f, -90f);
        }

        // Segunda sala (interior de 3,75 × 5,9 m): mesa de reuniones.
        static void ArmarSalaReuniones(Transform r)
        {
            var m = G(r, "MesaReuniones", 0f, 0f, 0f);
            BB(m, "Tablero", -0.5f, 0.73f, -1.5f, 0.5f, 0.77f, 1.5f, "MaderaOscura", false);
            BB(m, "Base", -0.3f, 0f, -1.2f, 0.3f, 0.73f, 1.2f, "MaderaOscura", false);
            Col(m, new Vector3(0f, 0.385f, 0f), new Vector3(1.0f, 0.77f, 3.0f));
            for (int j = 0; j < 4; j++)
            {
                float z = -1.1f + j * 0.73f;
                Inst(P("Mobiliario/Silla"), m, -0.75f, 0f, z, 180f);
                Inst(P("Mobiliario/Silla"), m, 0.75f, 0f, z, 0f);
            }
            Inst(P("Mobiliario/Estante"), r, -1.87f, 0f, -0.6f, 90f);
            Inst(P("Mobiliario/Estante"), r, -1.87f, 0f, 0.5f, 90f);
            Inst(P("Mobiliario/Sofa"), r, 0f, 0f, 2.5f, 180f);
            Inst(P("Mobiliario/AireSplit"), r, 1.87f, 2.75f, 1.2f, -90f);
        }

        static void ColocarAmbiente(Transform p, Amb a, int k, bool este, bool pb)
        {
            float xa = XN + k * M, c = (xa + FinModulo(k)) / 2f;
            float z = este ? (PZ + Z1) / 2f : (pb ? (ZG - PZ) / 2f : (Z0 - PZ) / 2f);
            string pref, nombre = a.nombre;
            switch (a.tipo)
            {
                case Tipo.Aula: pref = "Aulas/Aula"; nombre = "Aula_" + a.nombre; break;
                case Tipo.Laboratorio: pref = "Laboratorio/Laboratorio_Computacion"; nombre = "Laboratorio_" + a.nombre; break;
                case Tipo.Robotica: pref = "Laboratorio/Laboratorio_Robotica"; break;
                case Tipo.SalaEstudio: pref = "Aulas/Sala_Estudio"; break;
                case Tipo.Oficina: pref = "Aulas/Oficina"; break;
                case Tipo.OficinaPB: pref = "Aulas/Oficina_PB"; break;
                case Tipo.Decanato: pref = "Aulas/Decanato"; break;
                case Tipo.Auditorio: pref = "Aulas/Auditorio"; c = xa + M; break;
                default: return;
            }
            var inst = Inst(P(pref), p, c, 0f, z, este ? 180f : 0f, nombre);
            if (k == 4)
            {
                float f = (FinModulo(k) - xa - 0.2f) / (M - 0.2f);
                foreach (Transform h in inst.transform)
                    h.localPosition = new Vector3(h.localPosition.x * f, h.localPosition.y, h.localPosition.z);
            }
        }

        static GameObject ConstruirTecho()
        {
            var t = G(null, "Techo");
            Losa(t, "Losa", XF, Z0, X1, Z1, "Concreto");
            BB(t, "Parapeto_Oeste", XF - 0.02f, -LOSA, Z0 - 0.45f, X1 + 0.15f, 1.0f, Z0 + 0.15f, "ConcretoBlanco");
            BB(t, "Parapeto_Este", XF - 0.02f, -LOSA, Z1 - 0.15f, X1 + 0.15f, 1.0f, Z1 + 0.45f, "ConcretoBlanco");
            BB(t, "Parapeto_Frente", XF - 0.02f, -LOSA, Z0 + 0.15f, XF + 0.2f, 1.0f, Z1 - 0.15f, "GrisOscuro");
            BB(t, "Parapeto_Fondo", X1 - 0.2f, -LOSA, Z0 + 0.15f, X1 + 0.02f, 1.0f, Z1 - 0.15f, "GrisOscuro");
            BB(t, "SalaMaquinas", XA0, 0f, ZG - 0.1f, XA1, 2.6f, ZA, "GrisOscuro");   // sobre los ascensores
            Cil(t, "Tanque_1", -27.5f, 0f, 3.4f, 2.2f, 1.8f, "BlancoAire");
            Cil(t, "Tanque_2", -27.5f, 0f, 6.2f, 2.2f, 1.8f, "BlancoAire");
            for (int i = 0; i < 6; i++)
                BB(t, "Condensador_" + i, -10f + i * 6f, 0f, -1.0f, -8.8f + i * 6f, 0.9f, 0.6f, "BlancoAire");
            return t.gameObject;
        }

        // ------------------------------------------------------------------ exterior: patio y límites
        public static void CrearExterior()
        {
            var t = G(null, "Jardinera");
            BB(t, "Borde", -1.2f, 0f, -1.2f, 1.2f, 0.5f, 1.2f, "Concreto");
            BB(t, "Tierra", -1.05f, 0.5f, -1.05f, 1.05f, 0.52f, 1.05f, "Tierra", false);
            Cil(t, "Tronco", 0f, 0.45f, 0f, 0.3f, 2.8f, "Tronco");
            Esf(t, "Copa_1", new Vector3(0f, 3.7f, 0f), new Vector3(3.4f, 2.6f, 3.4f), "Hojas");
            Esf(t, "Copa_2", new Vector3(0.6f, 4.4f, -0.3f), new Vector3(2.4f, 2.0f, 2.4f), "Hojas");
            Guardar(t, "Patio/Jardinera");

            t = G(null, "Banca_Concreto");
            BB(t, "Asiento", -1.0f, 0.38f, -0.25f, 1.0f, 0.46f, 0.25f, "Concreto", false);
            BB(t, "Apoyo_1", -0.85f, 0f, -0.2f, -0.65f, 0.38f, 0.2f, "Concreto", false);
            BB(t, "Apoyo_2", 0.65f, 0f, -0.2f, 0.85f, 0.38f, 0.2f, "Concreto", false);
            Col(t, new Vector3(0f, 0.23f, 0f), new Vector3(2.0f, 0.46f, 0.5f));
            Guardar(t, "Patio/Banca_Concreto");

            t = G(null, "Poste_Luz");
            Cil(t, "Base", 0f, 0f, 0f, 0.3f, 0.4f, "Concreto");
            Cil(t, "Poste", 0f, 0f, 0f, 0.14f, 4.6f, "MetalNegro");
            Barra(t, "Brazo", new Vector3(0f, 4.5f, 0f), new Vector3(0.6f, 4.6f, 0f), 0.06f, 0.06f, "MetalNegro", false);
            B(t, "Luminaria", new Vector3(0.75f, 4.56f, 0f), new Vector3(0.45f, 0.12f, 0.25f), "BlancoAire", false);
            Guardar(t, "Patio/Poste_Luz");

            t = G(null, "Palmera");
            Cil(t, "Base", 0f, 0f, 0f, 0.8f, 0.08f, "Tierra", false);
            Cil(t, "Tronco", 0f, 0f, 0f, 0.32f, 4.6f, "Tronco");
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.right;
                var copa = new Vector3(0f, 4.6f, 0f);
                var medio = copa + dir * 1.1f + Vector3.up * 0.45f;
                Barra(t, "Hoja_A_" + i, copa, medio, 0.45f, 0.05f, "Hojas", false);
                Barra(t, "Hoja_B_" + i, medio, copa + dir * 2.1f - Vector3.up * 0.3f, 0.3f, 0.05f, "Hojas", false);
            }
            Esf(t, "Centro", new Vector3(0f, 4.65f, 0f), new Vector3(0.6f, 0.5f, 0.6f), "Hojas");
            Guardar(t, "Patio/Palmera");

            Guardar(ArmarPatio(), "Patio/Patio");
            Guardar(ArmarLimites(), "Limites/Limites");
        }

        // Sitio visto desde la plaza, mirando el pórtico de entrada (hacia +X):
        // - al frente: la plaza de adoquín con el punto de encuentro; el canal con su puente queda entre el edificio y el punto de encuentro; después,
        //   la vereda de la calle con un tinglado azul a lo largo y la calle;
        // - a la izquierda (+Z): un espacio de pasto junto al puentecito y, al costado del edificio, la cancha con malla alta;
        // - a la derecha (-Z): el estacionamiento junto a la galería, el tinglado de motos y la calle lateral;
        // - detrás del edificio (X > 30): una plazuela con mesas, adonde da la salida de emergencia.
        const float SX0 = -72f, SX1 = 50f, SZ0 = -28f, SZ1 = 46f;   // área caminable (paredes invisibles)
        const float KX0 = -68f;                                       // borde de la vereda de la calle
        const float CX0 = -51f, CX1 = -45f, CZ1 = SZ1 + 6f;                 // canal delante del edificio (de extremo a extremo)
        const float PUENTE = 1.8f;                                    // medio ancho del puente, centrado en Z = 0
        const float ZPL = 13f;                                        // borde de la plaza hacia el pasto de la cancha
        public static readonly Vector3 PUNTO_ENCUENTRO = new Vector3(-58f, 0f, 0f);

        static GameObject ArmarPatio()
        {
            var r = G(null, "Patio");

            // Suelo: pasto de base, vereda y calles afuera del canal, y adoquín rojo alrededor del edificio
            var s = G(r, "Suelo");
            // El suelo deja libre el hueco del canal
            BB(s, "Pasto_Calle", KX0, -1.2f, SZ0, CX0, -0.05f, SZ1 + 6f, "Pasto");
            BB(s, "Pasto", CX1, -1.2f, SZ0, SX1 + 6f, -0.05f, SZ1 + 6f, "Pasto");
            BB(s, "Vereda_Calle", SX0, -1.2f, SZ0 - 1f, KX0, 0f, SZ1 + 6f, "Concreto");
            BB(s, "Calle_Frente", SX0 - 14f, -0.1f, SZ0 - 12f, SX0 - 1f, 0f, SZ1 + 6f, "Asfalto");
            BB(s, "Acera_Frente", SX0 - 1f, -0.1f, SZ0 - 1f, SX0, 0.12f, SZ1 + 6f, "Concreto");
            BB(s, "Calle_Lateral", SX0 - 1f, -0.1f, SZ0 - 12f, SX1 + 6f, 0f, SZ0 - 1f, "Asfalto");
            BB(s, "Acera_Lateral", KX0, -0.1f, SZ0 - 1f, SX1 + 6f, 0.12f, SZ0, "Concreto");
            int nl = 0;
            for (float z = SZ0 - 10f; z < SZ1 + 4f; z += 6f)
                BB(s, "LineaCalleFrente_" + (nl++), SX0 - 7.55f, 0f, z, SX0 - 7.45f, 0.01f, z + 3f, "LineaBlanca", false);
            nl = 0;
            for (float x = SX0; x < SX1 + 4f; x += 6f)
                BB(s, "LineaCalleLateral_" + (nl++), x, 0f, SZ0 - 6.55f, x + 3f, 0.01f, SZ0 - 6.45f, "LineaBlanca", false);
            BB(s, "Plaza_Frente", CX1, -0.1f, SZ0, XF, 0f, ZPL, "Adoquin");
            BB(s, "Plaza_Encuentro", KX0, -0.1f, SZ0, CX0, 0f, ZPL, "Adoquin");
            // Donde estaba el canal anterior ahora todo es ladrillo
            BB(s, "Ladrillo_Calle", KX0, -0.1f, ZPL, -65.6f, 0f, SZ1, "Adoquin");
            BB(s, "Estacionamiento", XF, -0.1f, SZ0, 34f, 0f, Z0, "Adoquin");
            // Todo es ladrillo entre el edificio y la cancha, en el patio de atrás (junto a la cancha) y detrás del edificio
            BB(s, "Ladrillo_Cancha", XF, -0.1f, Z1, 8.5f, 0f, 15.2f, "Adoquin");
            BB(s, "Ladrillo_Patio", 8.5f, -0.1f, Z1, 39.5f, 0f, 27f, "Adoquin");
            BB(s, "Plazuela_Fondo", X1, -0.1f, Z0, 48f, 0f, Z1, "Adoquin");
            BB(s, "Plazuela_Fondo_Lado", 39.5f, -0.1f, Z1, 48f, 0f, 11f, "Adoquin");

            // Canal delante del edificio, paralelo al frente, con un puente peatonal frente a la entrada
            var cn = G(r, "Canal");
            BB(cn, "Fondo", CX0, -1.2f, SZ0, CX1, -1.0f, CZ1, "Concreto");
            BB(cn, "Muro_Edificio", CX1 - 0.15f, -1.0f, SZ0, CX1, -0.02f, CZ1, "Concreto");
            BB(cn, "Muro_Encuentro", CX0, -1.0f, SZ0, CX0 + 0.15f, -0.02f, CZ1, "Concreto");
            BB(cn, "Muro_Extremo", CX0 + 0.15f, -1.0f, CZ1 - 0.15f, CX1 - 0.15f, -0.02f, CZ1, "Concreto");
            BB(cn, "Agua", CX0 + 0.15f, -0.95f, SZ0, CX1 - 0.15f, -0.88f, CZ1 - 0.15f, "Agua", false);
            BB(cn, "Puente", CX0, -0.25f, -PUENTE, CX1, 0f, PUENTE, "Concreto");
            foreach (var lado in new[] { -1f, 1f })
                Baranda(cn, "BarandaPuente_" + (lado < 0f ? "1" : "2"), new Vector3(CX0, 0f, lado * PUENTE), new Vector3(CX1, 0f, lado * PUENTE), 1.0f, "Malla", "Aluminio");
            foreach (var x in new[] { CX0 - 0.05f, CX1 + 0.05f })
            {
                string nb = x < (CX0 + CX1) / 2f ? "Encuentro" : "Edificio";
                Baranda(cn, "Baranda_" + nb + "_1", new Vector3(x, 0f, SZ0), new Vector3(x, 0f, -PUENTE), 1.0f, "Malla", "Aluminio");
                Baranda(cn, "Baranda_" + nb + "_2", new Vector3(x, 0f, PUENTE), new Vector3(x, 0f, SZ1), 1.0f, "Malla", "Aluminio");
            }

            // Tinglado azul a lo largo de la vereda de la calle y señal de velocidad máxima
            TingladoVereda(r, "Tinglado_Vereda", SX0 + 0.6f, KX0 - 0.8f, -24f, 40f, 17, 2.8f);
            SenalVelocidad(r, KX0 - 0.5f, 13.5f);

            // Árboles en jardineras y césped a los lados del paso al pórtico
            var veg = G(r, "Vegetacion");
            BB(veg, "Cesped_Entrada_O", -45f, 0f, -8f, -40.5f, 0.012f, -2.4f, "Pasto", false);
            BB(veg, "Cesped_Entrada_E", -45f, 0f, 2.4f, -40.5f, 0.012f, 8f, "Pasto", false);
            float[,] arboles =
            {
                { -42.7f, -5.4f }, { -42.7f, 5.4f }, { -61f, 11f }, { -61f, -12f }, { -42f, -21f },               // plaza del frente
                { -22f, 12.6f }, { -6f, 12.6f }, { 10f, 12.6f },                                                   // junto a la cancha
                { 35f, -5.5f }, { 35f, 9f }, { 46f, 11f }, { 46f, -5.5f },                                        // plazuela del fondo
                { -60f, 20f }, { -55f, 30f }, { -60f, 40f }, { 16f, 22f }, { 28f, 34f }, { 40f, 24f }, { 44f, 40f }, // pasto de la cancha
            };
            for (int i = 0; i < arboles.GetLength(0); i++)
                Inst(P("Patio/Jardinera"), veg, arboles[i, 0], 0f, arboles[i, 1], (i * 37f) % 360f, "Jardinera_" + i);

            var mob = G(r, "Bancas");
            float[,] bancas = { { -56f, 11.5f, 0f }, { -62.5f, -8f, 90f }, { -62.5f, 8f, 90f }, { -16f, 11.7f, 0f } };
            for (int i = 0; i < bancas.GetLength(0); i++)
                Inst(P("Patio/Banca_Concreto"), mob, bancas[i, 0], 0f, bancas[i, 1], bancas[i, 2], "Banca_" + i);
            float[,] mesas = { { 40f, -3.5f }, { 40f, 5.5f }, { 45.5f, 1f } };   // plazuela del fondo
            for (int i = 0; i < mesas.GetLength(0); i++) MesaConcreto(mob, "Mesa_Fondo_" + i, mesas[i, 0], mesas[i, 1]);

            // Mesas con sillas y palmeras del patio de ladrillo, según el dibujo del usuario
            float[,] mesasPatio =
            {
                { 27.3f, 22.6f }, { 35.4f, 23.2f }, { 27.5f, 17.8f }, { 35.6f, 18.4f },
                { 27.6f, 13.3f }, { 35.6f, 13.7f }, { 14.6f, 12.2f }, { 5.4f, 12.4f },
            };
            for (int i = 0; i < mesasPatio.GetLength(0); i++)
                MesaConcreto(mob, "Mesa_Patio_" + i, mesasPatio[i, 0], mesasPatio[i, 1]);
            Inst(P("Patio/Palmera"), veg, 31.4f, 0f, 20.6f, 0f, "Palmera_1");
            Inst(P("Patio/Palmera"), veg, 31.6f, 0f, 16.2f, 20f, "Palmera_2");

            var pos = G(r, "Postes");
            float[,] postes = { { -43.5f, -9f }, { -43.5f, 12f }, { -66.5f, 0f }, { -26f, 10.6f }, { -10f, 10.6f }, { 6f, 10.6f }, { 22f, 10.6f }, { 40f, 13f }, { -28f, -21f }, { 26f, -21f } };
            for (int i = 0; i < postes.GetLength(0); i++)
                Inst(P("Patio/Poste_Luz"), pos, postes[i, 0], 0f, postes[i, 1], i % 2 == 0 ? 0f : 180f, "Poste_" + i);

            // Astas con banderas, en fila paralela al canal, del lado del estacionamiento
            var astas = G(r, "Astas");
            string[][] franjas =
            {
                new[] { "BanderaRoja", "BanderaAmarilla", "BanderaVerde" },
                new[] { "BanderaVerde", "Blanco", "BanderaVerde" },
                new[] { "PanelAzul", "Blanco", "PanelAzul" },
            };
            for (int i = 0; i < 3; i++)
            {
                const float xa = -43.8f;
                float z = -10.5f - i * 2.4f;
                Cil(astas, "Base_" + i, xa, 0f, z, 0.6f, 0.3f, "Concreto");
                Cil(astas, "Asta_" + i, xa, 0f, z, 0.1f, 9f, "Aluminio");
                for (int f = 0; f < 3; f++)
                    BB(astas, $"Bandera_{i}_{f}", xa - 0.02f, 8.9f - (f + 1) * 0.33f, z - 1.55f, xa + 0.02f, 8.9f - f * 0.33f, z - 0.05f, franjas[i][f], false);
            }

            // Tinglados: uno con mesas en la plaza y otro largo para motos frente al estacionamiento
            var ti = G(r, "Mesas_Plaza");
            MesaConcreto(ti, "Mesa_0", -61.5f, -21f);
            MesaConcreto(ti, "Mesa_1", -56.5f, -21f);
            Tinglado(r, "Tinglado_Motos", -20f, 20f, -27f, -22f, 9, 2.6f);

            // Punto de encuentro: en la plaza, frente al pórtico
            var pe = G(r, "PuntoEncuentro");
            const float px0 = -64f, px1 = -52f, pz0 = -6f, pz1 = 6f;
            float pcx = (px0 + px1) / 2f, pcz = (pz0 + pz1) / 2f;
            BB(pe, "Area", px0, 0f, pz0, px1, 0.01f, pz1, "VerdeEncuentro", false);
            BB(pe, "Borde_1", px0, 0f, pz0, px1, 0.014f, pz0 + 0.3f, "LineaBlanca", false);
            BB(pe, "Borde_2", px0, 0f, pz1 - 0.3f, px1, 0.014f, pz1, "LineaBlanca", false);
            BB(pe, "Borde_3", px0, 0f, pz0 + 0.3f, px0 + 0.3f, 0.014f, pz1 - 0.3f, "LineaBlanca", false);
            BB(pe, "Borde_4", px1 - 0.3f, 0f, pz0 + 0.3f, px1, 0.014f, pz1 - 0.3f, "LineaBlanca", false);
            var suelo = Texto(pe, "Texto_Suelo", "PUNTO DE ENCUENTRO", new Vector3(pcx, 0.02f, pcz), 0f, 14f, Color.white, 11f, 1.6f);
            suelo.transform.localRotation = Quaternion.Euler(90f, -90f, 0f);   // se lee al salir del edificio
            BB(pe, "Cartel_Poste", px1 + 0.1f, 0f, pz1 - 1.6f, px1 + 0.3f, 2.6f, pz1 - 1.4f, "MetalGris");
            BB(pe, "Cartel", px1 + 0.16f, 2.0f, pz1 - 2.5f, px1 + 0.24f, 3.0f, pz1 - 0.5f, "VerdeEncuentro");
            Texto(pe, "Cartel_Texto_Edificio", "PUNTO DE\nENCUENTRO", new Vector3(px1 + 0.25f, 2.5f, pz1 - 1.5f), -90f, 3.5f, Color.white, 1.8f, 0.9f);
            Texto(pe, "Cartel_Texto_Calle", "PUNTO DE\nENCUENTRO", new Vector3(px1 + 0.15f, 2.5f, pz1 - 1.5f), 90f, 3.5f, Color.white, 1.8f, 0.9f);
            var zona = new GameObject("ZonaPuntoEncuentro");
            zona.transform.SetParent(pe, false);
            zona.transform.localPosition = new Vector3(pcx, 1f, pcz);
            var bc = zona.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(px1 - px0, 2f, pz1 - pz0);

            // Cancha con malla alta al costado del edificio (lado +Z); se entra por un portón frente a la vereda
            var ca = G(r, "Cancha");
            const float cx0 = -40f, cx1 = 8f, cz0 = 15.5f, cz1 = 41.5f;
            float ccx = (cx0 + cx1) / 2f, ccz = (cz0 + cz1) / 2f;
            BB(ca, "Piso", cx0, -0.1f, cz0, cx1, 0.02f, cz1, "CanchaPiso");
            BB(ca, "Linea_Lateral1", cx0 + 1f, 0.02f, cz0 + 1f, cx1 - 1f, 0.026f, cz0 + 1.1f, "LineaBlanca", false);
            BB(ca, "Linea_Lateral2", cx0 + 1f, 0.02f, cz1 - 1.1f, cx1 - 1f, 0.026f, cz1 - 1f, "LineaBlanca", false);
            BB(ca, "Linea_Fondo1", cx0 + 1f, 0.02f, cz0 + 1.1f, cx0 + 1.1f, 0.026f, cz1 - 1.1f, "LineaBlanca", false);
            BB(ca, "Linea_Fondo2", cx1 - 1.1f, 0.02f, cz0 + 1.1f, cx1 - 1f, 0.026f, cz1 - 1.1f, "LineaBlanca", false);
            BB(ca, "Linea_Centro", ccx - 0.05f, 0.02f, cz0 + 1.1f, ccx + 0.05f, 0.026f, cz1 - 1.1f, "LineaBlanca", false);
            foreach (var xArco in new[] { cx0 + 1f, cx1 - 1f })
            {
                float sgn = xArco < ccx ? -1f : 1f;
                var arco = G(ca, xArco < ccx ? "Arco_1" : "Arco_2", xArco, 0f, ccz);
                BB(arco, "Palo_1", -0.05f, 0f, -1.55f, 0.05f, 2f, -1.45f, "Blanco");
                BB(arco, "Palo_2", -0.05f, 0f, 1.45f, 0.05f, 2f, 1.55f, "Blanco");
                BB(arco, "Travesano", -0.05f, 1.95f, -1.55f, 0.05f, 2.05f, 1.55f, "Blanco", false);
                BB(arco, "Red", sgn * 0.8f - 0.01f, 0f, -1.5f, sgn * 0.8f + 0.01f, 2f, 1.5f, "Malla");
            }
            ValladoCancha(ca, cx0 - 0.5f, cz0 - 0.5f, cx1 + 0.5f, cz1 + 0.5f, -25.5f, -22.5f);

            // Estacionamiento junto a la galería (también frente al pórtico): líneas amarillas, topes y un lugar para discapacitados
            var es = G(r, "Estacionamiento");
            const float ez0 = Z0 - 0.6f, ez1 = Z0 - 5.6f;
            int nLineas = 24;
            for (int i = 0; i < nLineas; i++)
            {
                float x = -33.5f + i * 2.6f;
                BB(es, "Linea_" + i, x - 0.06f, 0f, ez1, x + 0.06f, 0.01f, ez0, "Amarillo", false);
                if (i + 1 < nLineas)
                    BB(es, "Tope_" + i, x + 0.5f, 0f, ez0 - 0.75f, x + 2.1f, 0.12f, ez0 - 0.6f, "Amarillo");
            }
            BB(es, "Discapacitados", -33.44f, 0f, ez1, -30.96f, 0.008f, ez0, "AzulDiscapacitado", false);

            return r.gameObject;
        }

        // Tinglado largo sobre una vereda (largo en Z), con el techo más bajo del lado x0
        static void TingladoVereda(Transform p, string n, float x0, float x1, float z0, float z1, int postes, float alto)
        {
            var t = G(p, n);
            for (int i = 0; i < postes; i++)
                for (int j = 0; j < 2; j++)
                {
                    float z = z0 + 0.3f + i * (z1 - z0 - 0.6f) / (postes - 1), x = j == 0 ? x0 + 0.3f : x1 - 0.3f;
                    BB(t, $"Poste_{i}_{j}", x - 0.08f, 0f, z - 0.08f, x + 0.08f, j == 0 ? alto : alto + 0.5f, z + 0.08f, "MetalGris");
                }
            var techo = B(t, "Techo", new Vector3((x0 + x1) / 2f, alto + 0.28f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.8f, 0.06f, z1 - z0 + 0.6f), "TechoAzul");
            techo.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(0.5f, x1 - x0 - 0.6f) * Mathf.Rad2Deg);
        }

        // Señal de velocidad máxima (20 km/h), mirando hacia la plaza
        static void SenalVelocidad(Transform p, float x, float z)
        {
            var g = G(p, "Senal_Velocidad", x, 0f, z);
            Cil(g, "Poste", 0f, 0f, 0f, 0.07f, 2.7f, "MetalGris");
            BB(g, "Placa_Borde", 0.04f, 1.85f, -0.33f, 0.07f, 2.75f, 0.33f, "RojoIncendio", false);
            BB(g, "Placa", 0.07f, 1.92f, -0.27f, 0.09f, 2.68f, 0.27f, "Blanco", false);
            Texto(g, "Texto", "20\nkm/h", new Vector3(0.1f, 2.3f, 0f), -90f, 2.2f, Color.black, 0.5f, 0.7f);
        }

        // Mesa de concreto con dos bancas (plazas y tinglados)
        static void MesaConcreto(Transform p, string n, float x, float z)
        {
            var m = G(p, n, x, 0f, z);
            BB(m, "Tablero", -1.0f, 0.7f, -0.45f, 1.0f, 0.78f, 0.45f, "Concreto", false);
            BB(m, "Pie", -0.2f, 0f, -0.2f, 0.2f, 0.7f, 0.2f, "Concreto", false);
            Col(m, new Vector3(0f, 0.39f, 0f), new Vector3(2.0f, 0.78f, 0.9f));
            Inst(P("Patio/Banca_Concreto"), m, 0f, 0f, -0.95f, 0f, "Banca_1");
            Inst(P("Patio/Banca_Concreto"), m, 0f, 0f, 0.95f, 0f, "Banca_2");
        }

        // Tinglado de techo metálico inclinado (más alto en el lado z1)
        static Transform Tinglado(Transform p, string n, float x0, float x1, float z0, float z1, int cols, float alto)
        {
            var t = G(p, n);
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < 2; j++)
                {
                    float x = x0 + 0.3f + i * (x1 - x0 - 0.6f) / (cols - 1), z = j == 0 ? z0 + 0.3f : z1 - 0.3f;
                    BB(t, $"Poste_{i}_{j}", x - 0.1f, 0f, z - 0.1f, x + 0.1f, j == 0 ? alto : alto + 0.6f, z + 0.1f, "MetalGris");
                }
            var techo = B(t, "Techo", new Vector3((x0 + x1) / 2f, alto + 0.33f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.6f, 0.06f, z1 - z0 + 0.8f), "TechoMetal");
            techo.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(0.6f, z1 - z0 - 0.6f) * Mathf.Rad2Deg, 0f, 0f);
            return t;
        }

        // Malla alta de la cancha, con un portón en el lado del edificio (entre gx0 y gx1)
        static void ValladoCancha(Transform p, float xa, float za, float xb, float zb, float gx0, float gx1)
        {
            var g = G(p, "Malla");
            Valla(g, "LadoEdificio_1", new Vector3(xa, 0f, za), new Vector3(gx0, 0f, za), 4f);
            Valla(g, "LadoEdificio_2", new Vector3(gx1, 0f, za), new Vector3(xb, 0f, za), 4f);
            Valla(g, "LadoLejano", new Vector3(xa, 0f, zb), new Vector3(xb, 0f, zb), 4f);
            Valla(g, "Extremo_1", new Vector3(xa, 0f, za), new Vector3(xa, 0f, zb), 4f);
            Valla(g, "Extremo_2", new Vector3(xb, 0f, za), new Vector3(xb, 0f, zb), 4f);
        }

        static void Valla(Transform p, string n, Vector3 a, Vector3 b, float alto, bool colision = true)
        {
            var g = G(p, n);
            float largo = (b - a).magnitude;
            int np = Mathf.Max(1, Mathf.CeilToInt(largo / 4f));
            Barra(g, "Malla", a + Vector3.up * (alto * 0.5f), b + Vector3.up * (alto * 0.5f), 0.02f, alto, "Malla", colision);
            for (int i = 0; i <= np; i++)
            {
                var q = Vector3.Lerp(a, b, (float)i / np);
                Cil(g, "Poste_" + i, q.x, -0.05f, q.z, 0.08f, alto + 0.1f, "MetalNegro", false);
            }
        }

        // Paredes invisibles alrededor del área caminable; valla visible en los lados que no dan a la calle
        static GameObject ArmarLimites()
        {
            var r = G(null, "Limites");
            var inv = G(r, "ParedesInvisibles");
            float cx = (SX0 + SX1) / 2f, cz = (SZ0 + SZ1) / 2f, lx = SX1 - SX0 + 2f, lz = SZ1 - SZ0 + 2f;
            Invisible(inv, "Calle_Frente", new Vector3(SX0 - 0.5f, 5f, cz), new Vector3(1f, 12f, lz));
            Invisible(inv, "Fondo", new Vector3(SX1 + 0.5f, 5f, cz), new Vector3(1f, 12f, lz));
            Invisible(inv, "Calle_Lateral", new Vector3(cx, 5f, SZ0 - 0.5f), new Vector3(lx, 12f, 1f));
            Invisible(inv, "Detras_Cancha", new Vector3(cx, 5f, SZ1 + 0.5f), new Vector3(lx, 12f, 1f));
            var va = G(r, "Valla");
            Valla(va, "Fondo", new Vector3(SX1, -0.05f, SZ0), new Vector3(SX1, -0.05f, SZ1), 2.2f, false);
            Valla(va, "Detras_Cancha", new Vector3(KX0, -0.05f, SZ1), new Vector3(SX1, -0.05f, SZ1), 2.2f, false);
            return r.gameObject;
        }

        static void Invisible(Transform p, string n, Vector3 c, Vector3 s)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = c;
            go.AddComponent<BoxCollider>().size = s;
        }

        // ------------------------------------------------------------------ ver un piso a la vez
        // Para revisar el modelo piso por piso: deja activo solo un piso, sin el de arriba (que le hace de techo).
        // La elección se guarda en EditorPrefs y "Generar todo" la respeta. Antes de jugar o compilar, volver a "Todos".
        const string PREF_PISO = "Proyecto.Edificio.PisoVisible";
        [MenuItem("Proyecto/Edificio/Ver piso/Todos", false, 100)] static void VerTodos() => VerPiso(-1);
        [MenuItem("Proyecto/Edificio/Ver piso/Planta baja", false, 101)] static void VerPB() => VerPiso(0);
        [MenuItem("Proyecto/Edificio/Ver piso/Piso 1", false, 102)] static void VerP1() => VerPiso(1);
        [MenuItem("Proyecto/Edificio/Ver piso/Piso 2", false, 103)] static void VerP2() => VerPiso(2);
        [MenuItem("Proyecto/Edificio/Ver piso/Piso 3", false, 104)] static void VerP3() => VerPiso(3);
        [MenuItem("Proyecto/Edificio/Ver piso/Piso 4", false, 105)] static void VerP4() => VerPiso(4);

        // n = -1: todos los pisos y el techo; 0: planta baja; 1 a 4: ese piso
        public static void VerPiso(int n)
        {
            EditorPrefs.SetInt(PREF_PISO, n);
            AplicarPisoVisible();
            var esc = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
        }

        static void AplicarPisoVisible()
        {
            var raiz = GameObject.Find("Edificio/Pisos");
            if (raiz == null) return;
            int n = EditorPrefs.GetInt(PREF_PISO, -1);
            string nombre = n < 0 ? null : (n == 0 ? "Piso_PB" : "Piso_" + n);
            foreach (Transform t in raiz.transform) t.gameObject.SetActive(nombre == null || t.name == nombre);
        }

        // ------------------------------------------------------------------ prueba de rutas
        // Construye una NavMesh temporal (agente de radio 0,3 m) con los colliders de la escena abierta
        // y calcula la ruta desde un punto de cada ambiente hasta el punto de encuentro. No guarda nada.
        [MenuItem("Proyecto/Edificio/Probar rutas")]
        public static void ProbarRutasMenu() => Debug.Log(ProbarRutas());

        public static string ProbarRutas()
        {
            // Si se está viendo un solo piso, se activan todos mientras dura la prueba
            var ocultos = new List<GameObject>();
            var pisosRaiz = GameObject.Find("Edificio/Pisos");
            if (pisosRaiz != null)
                foreach (Transform t in pisosRaiz.transform)
                    if (!t.gameObject.activeSelf) { ocultos.Add(t.gameObject); t.gameObject.SetActive(true); }
            var triggers = new List<GameObject>();
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
                if (c.isTrigger) triggers.Add(c.gameObject);
            foreach (var g in triggers) g.SetActive(false);
            var conf = UnityEngine.AI.NavMesh.CreateSettings();
            conf.agentRadius = 0.3f;
            conf.agentHeight = 1.8f;
            conf.agentClimb = 0.4f;
            conf.agentSlope = 45f;
            var limites = new Bounds(new Vector3((SX0 + SX1) / 2f, 10f, (SZ0 + SZ1) / 2f), new Vector3(SX1 - SX0 + 4f, 26f, SZ1 - SZ0 + 4f));
            var fuentes = new List<UnityEngine.AI.NavMeshBuildSource>();
            UnityEngine.AI.NavMeshBuilder.CollectSources(limites, ~0, UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<UnityEngine.AI.NavMeshBuildMarkup>(), fuentes);
            foreach (var g in triggers) g.SetActive(true);
            var datos = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(conf, fuentes, limites, Vector3.zero, Quaternion.identity);
            var inst = UnityEngine.AI.NavMesh.AddNavMeshData(datos);
            var filtro = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = conf.agentTypeID, areaMask = UnityEngine.AI.NavMesh.AllAreas };
            var destino = PUNTO_ENCUENTRO;
            int ok = 0, total = 0;
            var informe = new System.Text.StringBuilder();
            string Ruta(Vector3 origen)
            {
                total++;
                if (!UnityEngine.AI.NavMesh.SamplePosition(origen + Vector3.up * 0.3f, out var h, 0.8f, filtro)) return "sin malla";
                var ruta = new UnityEngine.AI.NavMeshPath();
                UnityEngine.AI.NavMesh.CalculatePath(h.position, destino, filtro, ruta);
                float largo = 0f;
                for (int i = 1; i < ruta.corners.Length; i++) largo += Vector3.Distance(ruta.corners[i - 1], ruta.corners[i]);
                bool completa = ruta.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                if (completa) ok++;
                return (completa ? "ok" : "INCOMPLETA") + $" ({largo:F0} m)";
            }
            // Ambientes del hall de planta baja que no están en los programas de las aulas
            informe.AppendLine("PB Sala de Docentes 1: " + Ruta(new Vector3(-33.3f, 0f, 3.0f)));
            informe.AppendLine("PB Sala de Docentes 2: " + Ruta(new Vector3(-28.8f, 0f, 2.6f)));
            informe.AppendLine("PB Biblioteca (lectura): " + Ruta(new Vector3(-1.2f, 0f, 1.0f)));
            informe.AppendLine("PB Biblioteca (atencion): " + Ruta(new Vector3(-8.7f, 0f, 2.5f)));
            informe.AppendLine("PB paso junto al blindex: " + Ruta(new Vector3(20.5f, 0f, 3.0f)));
            informe.AppendLine("PB paso de los baños: " + Ruta(new Vector3(26.5f, 0f, ZSE)));
            informe.AppendLine("PB Baño de varones: " + Ruta(new Vector3(27.2f, 0f, 4.5f)));
            informe.AppendLine("PB Baño de damas: " + Ruta(new Vector3(27.2f, 0f, -4.5f)));
            for (int n = 1; n <= 4; n++)
            {
                for (int lado = 0; lado < 2; lado++)
                {
                    bool este = lado == 1;
                    var prog = este ? ProgramaEste(n) : ProgramaOeste(n);
                    for (int k = 0; k < prog.Length; k++)
                    {
                        var a = prog[k];
                        if (a.tipo == Tipo.AuditorioCont) continue;
                        float c = (XN + k * M + FinModulo(k)) / 2f;
                        // Punto libre del ambiente: centro de la franja junto al pasillo
                        float zl = este ? PZ + 1.0f : -(PZ + 1.0f);
                        string estado = Ruta(new Vector3(c, n * H, zl));
                        informe.AppendLine($"{(n == 0 ? "PB" : "P" + n)} {(este ? "E" : "O")}{k} {a.nombre}: {estado}");
                    }
                }
                informe.AppendLine($"P{n} Baño de varones: " + Ruta(new Vector3(27.2f, n * H, 4.5f)));
                informe.AppendLine($"P{n} Baño de damas: " + Ruta(new Vector3(27.2f, n * H, -4.5f)));
            }
            inst.Remove();
            UnityEngine.AI.NavMesh.RemoveSettings(conf.agentTypeID);
            Object.DestroyImmediate(datos);
            foreach (var g in ocultos) g.SetActive(false);
            return $"Rutas completas al punto de encuentro: {ok} de {total}\n" + informe;
        }

        // ------------------------------------------------------------------ escena
        public static void MontarEscena()
        {
            var esc = EditorSceneManager.GetActiveScene();
            if (esc.path != ESCENA) esc = EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            foreach (var go in esc.GetRootGameObjects()) Object.DestroyImmediate(go);

            var raiz = G(null, "Edificio");
            var pisos = G(raiz, "Pisos");
            Inst(P("Pisos/Piso_PB"), pisos, 0f, 0f, 0f, 0f);
            for (int n = 1; n <= 4; n++) Inst(P("Pisos/Piso_" + n), pisos, 0f, n * H, 0f, 0f);
            Inst(P("Pisos/Techo"), pisos, 0f, 5f * H, 0f, 0f);
            Inst(P("Patio/Patio"), raiz, 0f, 0f, 0f, 0f);
            Inst(P("Limites/Limites"), raiz, 0f, 0f, 0f, 0f);

            var ascensores = G(raiz, "Ascensores");
            for (int i = 0; i < 2; i++)
            {
                var a = G(ascensores, "Ascensor_" + i, CentroCabina(i), 0f, (ZG - 0.1f + ZA) / 2f);
                var comp = a.gameObject.AddComponent<Ascensor>();
                comp.cabina = i;
                comp.alturaPiso = H;
            }

            var amb = G(raiz, "Ambiente");
            var sol = new GameObject("Sol");
            sol.transform.SetParent(amb, false);
            sol.transform.rotation = Quaternion.Euler(50f, 60f, 0f);   // ilumina el frente y el lado del estacionamiento
            var luz = sol.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.3f;
            luz.color = new Color(1f, 0.96f, 0.9f);
            luz.shadows = LightShadows.Soft;
            RenderSettings.sun = luz;
            if (RenderSettings.skybox == null)
                RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            AplicarPisoVisible();

            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
        }
    }
}
