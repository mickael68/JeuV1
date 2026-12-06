// Herbe : touffes de brins générées (GrassField), dessinées en instanciation.
// Couleur de la base à la pointe, variation par touffe, vent, brins qui s'écartent au passage du joueur.
// Double face, ne projette pas d'ombre (trop coûteux) mais en reçoit.
// Fleurs : même shader, le maillage marque tige / pétales / cœur dans uv1.x (0 / 1 / 2) ;
// la couleur des pétales est tirée au hasard par fleur parmi quatre teintes.
Shader "TheEchoesBelow/Grass"
{
    Properties
    {
        _BaseColor ("Base des brins", Color) = (0.06, 0.1, 0.04, 1)
        _TipColor ("Pointe des brins", Color) = (0.32, 0.42, 0.18, 1)
        _DryColor ("Brins secs (variation)", Color) = (0.42, 0.38, 0.2, 1)
        _DryAmount ("Part de brins secs", Range(0, 1)) = 0.2
        _WindStrength ("Force du vent", Range(0, 1)) = 0.12
        _WindSpeed ("Vitesse du vent", Range(0, 5)) = 1.3
        _WindScale ("Taille des rafales (m)", Float) = 9
        _WindDir ("Direction du vent (xz)", Vector) = (1, 0, 0.4, 0)
        _PushStrength ("Écartement au passage", Range(0, 1)) = 0.6
        _Smoothness ("Brillance", Range(0, 1)) = 0.15
        _Translucency ("Transluminescence", Range(0, 1)) = 0.35
        _PetalA ("Pétales 1", Color) = (0.9, 0.85, 0.8, 1)
        _PetalB ("Pétales 2", Color) = (0.95, 0.8, 0.15, 1)
        _PetalC ("Pétales 3", Color) = (0.6, 0.3, 0.75, 1)
        _PetalD ("Pétales 4", Color) = (0.85, 0.15, 0.15, 1)
        _CenterColor ("Cœur des fleurs", Color) = (0.95, 0.7, 0.1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _TipColor, _DryColor, _PetalA, _PetalB, _PetalC, _PetalD, _CenterColor;
            float4 _WindDir;
            float _DryAmount, _WindStrength, _WindSpeed, _WindScale, _PushStrength, _Smoothness, _Translucency;
        CBUFFER_END
        float4 _GrassPusher; // xyz : pieds du joueur, w : rayon (posé par GrassField)

        float GrassHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

        // Position monde du sommet, après vent et écartement. h = hauteur relative du sommet dans le brin (0 → 1).
        float3 GrassDisplace(float3 positionOS, float h, out float3 root)
        {
            float3 p = TransformObjectToWorld(positionOS);
            root = TransformObjectToWorld(float3(0, 0, 0));
            float bend = h * h;

            float2 dir = normalize(_WindDir.xz + 1e-4);
            float t = _Time.y * _WindSpeed;
            float phase = dot(root.xz, dir) / max(_WindScale, 0.1);
            float gust = sin(t - phase * 6.2832) * 0.6 + sin(t * 2.3 - phase * 13.0 + root.x * 0.7) * 0.25 + 0.35;
            float flutter = sin(t * 7.0 + (root.x + root.z) * 3.1 + positionOS.x * 20.0) * 0.08;
            p.xz += dir * (gust + flutter) * _WindStrength * bend;

            float3 d = root - _GrassPusher.xyz;
            float dist = length(d.xz);
            if (_GrassPusher.w > 0 && dist < _GrassPusher.w && abs(d.y) < 1.5)
            {
                float k = (1 - dist / _GrassPusher.w) * _PushStrength * bend;
                p.xz += normalize(d.xz + 1e-4) * k * 0.5;
                p.y -= k * 0.25;
            }
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;      // y : hauteur dans le brin
                float2 uv1 : TEXCOORD1;     // x : 0 tige, 1 pétale, 2 cœur (fleurs)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 tint       : TEXCOORD2;  // x : hauteur, y : sec, z : clair/sombre
                half fogFactor    : TEXCOORD3;
                float2 part       : TEXCOORD4;  // x : partie de la fleur, y : teinte tirée
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 root;
                float3 p = GrassDisplace(v.positionOS.xyz, v.uv.y, root);
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float r = GrassHash(root.xz);
                float patch = GrassHash(floor(root.xz / 3.0));            // plaques plus sèches
                o.tint = float3(v.uv.y, saturate((r * 0.6 + patch * 0.6) - (1 - _DryAmount)), GrassHash(root.zx + 7.3));
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.part = float2(v.uv1.x, GrassHash(root.xz * 1.37 + 3.1));
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float h = i.tint.x;
                half3 tip = lerp(_TipColor.rgb, _DryColor.rgb, i.tint.y);
                half3 albedo = lerp(_BaseColor.rgb, tip, smoothstep(0.0, 1.0, h)) * lerp(0.8, 1.15, i.tint.z);
                bool bloom = i.part.x > 0.5;
                if (bloom)
                {
                    float k = i.part.y;
                    half3 petal = k < 0.25 ? _PetalA.rgb : k < 0.5 ? _PetalB.rgb : k < 0.75 ? _PetalC.rgb : _PetalD.rgb;
                    albedo = (i.part.x > 1.5 ? _CenterColor.rgb : petal) * lerp(0.85, 1.1, i.tint.z);
                    h = 1;
                }

                // Même éclairage des deux faces (sinon le revers des brins, tourné vers l'ombre, sort noir),
                // normale surtout vers le haut : la pelouse s'éclaire comme un tapis
                float3 n = normalize(i.normalWS);
                n = normalize(lerp(n, float3(0, 1, 0), 0.75));

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.alpha = 1;
                s.smoothness = _Smoothness * h;
                s.occlusion = bloom ? 1.0 : lerp(0.6, 1.0, h);                          // le pied des touffes reste dans l'ombre
                s.normalTS = half3(0, 0, 1);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fogFactor;
                d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                half4 c = UniversalFragmentPBR(d, s);

                // Lumière qui traverse les brins (contre-jour du soleil / de la lune)
                Light ml = GetMainLight(d.shadowCoord);
                half back = saturate(dot(d.viewDirectionWS, -ml.direction));
                c.rgb += albedo * ml.color * ml.shadowAttenuation * back * back * _Translucency * h;

                c.rgb = MixFog(c.rgb, d.fogCoord);
                c.a = 1;
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 DepthVert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 root;
                return TransformWorldToHClip(GrassDisplace(v.positionOS.xyz, v.uv.y, root));
            }
            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Off

            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V DNVert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 root;
                o.positionCS = TransformWorldToHClip(GrassDisplace(v.positionOS.xyz, v.uv.y, root));
                o.normalWS = normalize(lerp(TransformObjectToWorldNormal(v.normalOS), float3(0, 1, 0), 0.75));
                return o;
            }
            half4 DNFrag(V i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
