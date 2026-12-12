using TMPro;
using UnityEngine;

namespace Proyecto.Compartido
{
    /// <summary>Ayudas para crear por código piezas simples, partículas, textos y sonidos.</summary>
    public static class Utiles
    {
        public static GameObject Pieza(PrimitiveType tipo, Transform padre, Vector3 posLocal, Vector3 escala, Material mat, bool colision = false)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localScale = escala;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!colision)
            {
                var c = go.GetComponent<Collider>();
                c.enabled = false;
                Object.Destroy(c);
            }
            return go;
        }

        public static TextMeshPro Letrero(Transform padre, string texto, Vector3 posLocal, float tam, Color color)
        {
            var go = new GameObject("Letrero");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            var t = go.AddComponent<TextMeshPro>();
            t.text = texto;
            t.fontSize = tam;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
            return t;
        }

        /// <summary>Sistema de partículas pequeño y barato, con material propio.</summary>
        public static ParticleSystem Particulas(Transform padre, string nombre, Material mat, Color color,
            float vida, float velocidad, float tam, float porSegundo, int maximo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = vida;
            main.startSpeed = velocidad;
            main.startSize = new ParticleSystem.MinMaxCurve(tam * 0.6f, tam);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = color;
            main.maxParticles = maximo;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = ps.emission;
            emision.rateOverTime = porSegundo;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Cone;
            forma.angle = 12f;
            forma.radius = 0.25f;
            var desvanecer = ps.colorOverLifetime;
            desvanecer.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            desvanecer.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>Tono generado por código (no necesita archivos de audio).</summary>
        public static AudioClip Tono(string nombre, float segundos, System.Func<float, float> onda)
        {
            const int hz = 22050;
            var datos = new float[(int)(hz * segundos)];
            for (int i = 0; i < datos.Length; i++) datos[i] = onda(i / (float)hz);
            var clip = AudioClip.Create(nombre, datos.Length, 1, hz, false);
            clip.SetData(datos, 0);
            return clip;
        }
    }
}
