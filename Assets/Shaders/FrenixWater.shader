Shader "Frenix/Water"
{
    // Air danau: gelombang (sama dengan WaterWaves.cs), fresnel, pantulan langit + matahari,
    // penyerapan warna menurut kedalaman, refraksi, buih tepi pantai dan jejak perahu.
    // Butuh "Depth Texture" dan "Opaque Texture" aktif di URP asset (dibuat otomatis oleh FrenixBuild).
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.10, 0.42, 0.38, 1)
        _DeepColor ("Deep", Color) = (0.008, 0.07, 0.11, 1)
        _FoamColor ("Foam", Color) = (0.92, 0.97, 0.98, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
            CBUFFER_END

            // dikirim dari C# (Shader.SetGlobal*)
            float _FrenixTime;
            float _FrenixWave;
            float _FrenixLight;
            float4 _FrenixSunDir;
            float4 _FrenixSunColor;
            float4 _FrenixSkyHorizon;
            float4 _FrenixSkyZenith;
            float4 _FrenixBoat;       // xy = posisi, zw = arah (datar, ter-normalisasi)
            float _FrenixBoatSpeed;   // 0..1

            static const float4 WV[4] =
            {
                float4(0.8, 0.6, 0.35, 0.18),
                float4(-0.5, 0.87, 0.52, 0.11),
                float4(0.2, -0.98, 0.90, 0.06),
                float4(-0.95, -0.3, 1.60, 0.03)
            };
            static const float WS[4] = { 1.1, 1.4, 1.9, 2.6 };

            void Waves(float2 p, out float h, out float2 grad)
            {
                h = 0; grad = 0;
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float2 d = normalize(WV[i].xy);
                    float ph = WV[i].z * dot(d, p) + WS[i] * _FrenixTime;
                    h += WV[i].w * sin(ph);
                    grad += WV[i].w * WV[i].z * cos(ph) * d;
                }
                h *= _FrenixWave;
                grad *= _FrenixWave;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i), b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1)), d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            struct Attributes { float4 pos : POSITION; };
            struct Varyings
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float eye : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(i.pos.xyz);
                float dist = distance(wp, _WorldSpaceCameraPos);
                float h; float2 g;
                Waves(wp.xz, h, g);
                wp.y += h * (1.0 - smoothstep(350.0, 1000.0, dist));
                o.ws = wp;
                o.cs = TransformWorldToHClip(wp);
                o.eye = -TransformWorldToView(wp).z;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 wp = i.ws;
                float3 V = normalize(_WorldSpaceCameraPos - wp);
                float dist = distance(wp, _WorldSpaceCameraPos);

                float h; float2 g;
                Waves(wp.xz, h, g);

                // riak halus, memudar dengan jarak supaya tidak berkilau/noise
                float detailFade = 1.0 - smoothstep(40.0, 260.0, dist);
                float2 q = wp.xz * 0.85 + float2(_FrenixTime * 0.30, _FrenixTime * 0.21);
                float2 q2 = wp.xz * 2.3 - float2(_FrenixTime * 0.42, -_FrenixTime * 0.35);
                float2 dn;
                dn.x = Noise(q + float2(0.6, 0)) - Noise(q - float2(0.6, 0));
                dn.y = Noise(q + float2(0, 0.6)) - Noise(q - float2(0, 0.6));
                float2 dn2;
                dn2.x = Noise(q2 + float2(0.3, 0)) - Noise(q2 - float2(0.3, 0));
                dn2.y = Noise(q2 + float2(0, 0.3)) - Noise(q2 - float2(0, 0.3));
                float2 detail = (dn * 0.20 + dn2 * 0.10) * detailFade * (0.6 + 0.6 * _FrenixWave);

                float3 N = normalize(float3(-g.x - detail.x, 1.0, -g.y - detail.y));
                float ndv = saturate(dot(N, V));
                float fres = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);

                // langit (analitik) untuk pantulan
                float3 R = reflect(-V, N);
                R.y = abs(R.y);
                float3 sunDir = normalize(_FrenixSunDir.xyz);
                float3 sky = lerp(_FrenixSkyHorizon.rgb, _FrenixSkyZenith.rgb, pow(saturate(R.y), 0.45));
                float sd = saturate(dot(R, sunDir));
                float3 sunGlint = _FrenixSunColor.rgb * (pow(sd, 900.0) * 40.0 + pow(sd, 90.0) * 0.8 + pow(sd, 8.0) * 0.06);
                float3 reflection = sky + sunGlint;

                // kedalaman + refraksi
                float2 uv = GetNormalizedScreenSpaceUV(i.cs);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float thick = max(0.0, sceneEye - i.eye);
                float2 uv2 = uv + N.xz * 0.035 * saturate(thick * 0.6);
                float eye2 = LinearEyeDepth(SampleSceneDepth(uv2), _ZBufferParams);
                if (eye2 < i.eye) { uv2 = uv; eye2 = sceneEye; }
                float thick2 = max(0.0, eye2 - i.eye);
                float3 under = SampleSceneColor(uv2);

                float3 absorb = exp(-float3(0.42, 0.11, 0.075) * thick2);
                float3 scatter = _ShallowColor.rgb * _FrenixLight * (0.25 + 0.75 * saturate(sunDir.y));
                float3 body = lerp(_DeepColor.rgb * _FrenixLight + scatter * 0.4, under, absorb);
                body += scatter * (1.0 - absorb.g) * 0.55;

                float3 col = lerp(body, reflection, fres);

                // buih tepi pantai
                float shoreN = Noise(wp.xz * 2.6 + _FrenixTime * 0.5) * 0.6 + Noise(wp.xz * 7.0 - _FrenixTime * 0.3) * 0.4;
                float shore = smoothstep(0.55, 0.0, thick) * smoothstep(0.15, 0.7, shoreN + (0.5 - thick) * 0.6);

                // jejak perahu
                float2 bq = wp.xz - _FrenixBoat.xy;
                float2 bd = _FrenixBoat.zw;
                float aft = -dot(bq, bd);
                float side = abs(dot(bq, float2(-bd.y, bd.x)));
                float wake = _FrenixBoatSpeed * smoothstep(0.5, 3.0, aft) * (1.0 - smoothstep(6.0, 55.0, aft))
                           * (0.85 * exp(-1.4 * abs(side - 0.20 * aft - 0.5)) + 0.45 * exp(-0.06 * side * side));
                float wakeN = Noise(wp.xz * 1.7 + _FrenixTime * 0.2) + 0.5 * Noise(wp.xz * 5.3 - _FrenixTime * 0.4);
                wake *= smoothstep(0.55, 1.15, wakeN);

                float foam = saturate(shore * 0.9 + wake);
                col = lerp(col, _FoamColor.rgb * (0.25 + 0.75 * _FrenixLight), foam);

                col = MixFog(col, i.fog);
                float alpha = max(saturate(thick * 7.0), foam);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
