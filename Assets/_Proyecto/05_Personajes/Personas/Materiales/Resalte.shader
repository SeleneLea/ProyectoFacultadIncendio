// Borde brillante de las personas por rescatar, visible a través de las paredes.
// Se usa con dos materiales: la máscara marca la silueta (stencil) y el borde pinta solo alrededor.
Shader "Proyecto/Resalte"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.82, 0.15, 0.95)
        _Ancho ("Ancho del borde (m)", Float) = 0.035
        [HideInInspector] _Canales ("Canales", Float) = 15
        [HideInInspector] _Prueba ("Prueba stencil", Float) = 6
        [HideInInspector] _Operacion ("Operacion stencil", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest Always
            ColorMask [_Canales]
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp [_Prueba] Pass [_Operacion] }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Ancho;
                float _Canales, _Prueba, _Operacion;
            CBUFFER_END

            float4 vert(float4 posicion : POSITION) : SV_POSITION
            {
                float3 escala = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21),
                                       length(UNITY_MATRIX_M._m02_m12_m22));
                // Infla la pieza el mismo grosor en metros en los tres ejes
                posicion.xyz += clamp(posicion.xyz * 20.0, -1.0, 1.0) * _Ancho / max(escala, 0.001);
                return TransformObjectToHClip(posicion.xyz);
            }

            half4 frag() : SV_Target
            {
                float pulso = 0.75 + 0.25 * sin(_Time.y * 5.0);
                return half4(_Color.rgb, _Color.a * pulso);
            }
            ENDHLSL
        }
    }
}
