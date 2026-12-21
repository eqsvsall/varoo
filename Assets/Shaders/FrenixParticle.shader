Shader "Frenix/Particle"
{
    // Partikel cipratan/buih: lingkaran lembut dihitung di shader (tanpa tekstur).
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Particle"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END
            float _FrenixLight;

            struct Attributes { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 cs : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.cs = TransformObjectToHClip(i.pos.xyz);
                o.col = i.col;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 u = i.uv * 2.0 - 1.0;
                float a = saturate(1.0 - dot(u, u));
                a = a * a;
                float3 c = i.col.rgb * _Tint.rgb * (0.30 + 0.70 * _FrenixLight);
                c = MixFog(c, i.fog);
                return half4(c, a * i.col.a * _Tint.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
