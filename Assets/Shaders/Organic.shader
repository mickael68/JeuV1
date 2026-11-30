// Parois organiques du -9 : surface lisse et humide (sans texture : couleur calculée), veines sombres qui
// rougeoient faiblement au rythme d'un pouls, et la paroi qui « respire » (léger gonflement le long de la normale).
Shader "TheEchoesBelow/Organic"
{
    Properties
    {
        _FleshColor ("Chair", Color) = (0.62, 0.28, 0.26, 1)
        _DeepColor ("Creux", Color) = (0.28, 0.08, 0.08, 1)
        _VeinColor ("Veines", Color) = (0.22, 0.03, 0.06, 1)
        _VeinGlow ("Lueur des veines", Color) = (0.9, 0.08, 0.05, 1)
        _VeinScale ("Taille des veines (m)", Float) = 2.2
        _Smoothness ("Humidité", Range(0, 1)) = 0.78
        _BreathAmp ("Respiration (m)", Float) = 0.05
        _BreathSpeed ("Respiration (vitesse)", Float) = 0.55
        _PulseSpeed ("Pouls (vitesse)", Float) = 0.75
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _FleshColor, _DeepColor, _VeinColor, _VeinGlow;
            float _VeinScale, _Smoothness, _BreathAmp, _BreathSpeed, _PulseSpeed;
        CBUFFER_END

        float Hash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }
        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }
        float Fbm(float3 p) { return Noise(p) * 0.55 + Noise(p * 2.07 + 13.1) * 0.3 + Noise(p * 4.3 + 7.7) * 0.15; }

        float3 Breathe(float3 posWS, float3 nWS)
        {
            float ph = Noise(posWS * 0.12) * 6.2831;
            return posWS + nWS * (sin(_Time.y * _BreathSpeed + ph) * _BreathAmp);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 restWS     : TEXCOORD2;   // position au repos (motif stable pendant la respiration)
                half fogFactor    : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 pw = TransformObjectToWorld(v.positionOS.xyz);
                float3 nw = TransformObjectToWorldNormal(v.normalOS);
                o.restWS = pw;
                pw = Breathe(pw, nw);
                o.positionWS = pw;
                o.normalWS = nw;
                o.positionCS = TransformWorldToHClip(pw);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 p = i.restWS;

                // Veines : crêtes fines d'un bruit (|bruit - 0,5| proche de 0), déformées par un second bruit
                float3 q = p / _VeinScale + Fbm(p * 0.35) * 1.5;
                float v1 = 1.0 - saturate(abs(Noise(q) - 0.5) * 26.0);
                float v2 = 1.0 - saturate(abs(Noise(q * 2.3 + 5.0) - 0.5) * 32.0);
                float vein = saturate(v1 + v2 * 0.5) * smoothstep(0.35, 0.65, Noise(p * 0.21 + 3.0)); // veines par plaques, pas partout

                // Chair : marbrures, creux plus sombres
                float m = Fbm(p * 0.6);
                half3 flesh = lerp(_DeepColor.rgb, _FleshColor.rgb, smoothstep(0.25, 0.75, m));
                half3 albedo = lerp(flesh, _VeinColor.rgb, vein * 0.85);

                // Relief : la normale est perturbée par le bruit (surface bosselée, luisante)
                float e = 0.15;
                float3 g = float3(Fbm((p + float3(e, 0, 0)) * 1.3) - Fbm((p - float3(e, 0, 0)) * 1.3),
                                  Fbm((p + float3(0, e, 0)) * 1.3) - Fbm((p - float3(0, e, 0)) * 1.3),
                                  Fbm((p + float3(0, 0, e)) * 1.3) - Fbm((p - float3(0, 0, e)) * 1.3));
                float3 nn = normalize(n - (g - dot(g, n) * n) * 1.6);

                // Pouls : les veines rougeoient (double battement)
                float t = frac(_Time.y * _PulseSpeed + Noise(p * 0.05) * 0.3);
                float beat = exp(-pow((t - 0.08) / 0.05, 2.0)) + 0.7 * exp(-pow((t - 0.26) / 0.06, 2.0));

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.alpha = 1;
                s.metallic = 0;
                s.smoothness = lerp(_Smoothness, _Smoothness * 0.6, vein);
                s.occlusion = lerp(1.0, 0.6, 1.0 - m);
                s.normalTS = half3(0, 0, 1);
                s.emission = _VeinGlow.rgb * vein * (0.04 + 0.28 * beat) + flesh * 0.035; // la chair luit à peine : jamais noire

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = nn;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fogFactor;
                d.bakedGI = SampleSH(nn) * 0.5;
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, d.fogCoord);
                c.a = 1;
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 ShadowVert(A v) : SV_POSITION
            {
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float3 p = Breathe(TransformObjectToWorld(v.positionOS.xyz), n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
            #else
                float3 l = _LightDirection;
            #endif
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, l));
            #if UNITY_REVERSED_Z
                c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
            #else
                c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return c;
            }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 DepthVert(A v) : SV_POSITION
            {
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                return TransformWorldToHClip(Breathe(TransformObjectToWorld(v.positionOS.xyz), n));
            }
            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Back

            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V DNVert(A v)
            {
                V o;
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(Breathe(TransformObjectToWorld(v.positionOS.xyz), n));
                o.normalWS = n;
                return o;
            }
            half4 DNFrag(V i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
