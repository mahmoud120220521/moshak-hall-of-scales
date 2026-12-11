// Hand-painted look: broad light bands broken up by brush strokes, cool shadows, rim light.
Shader "Moshak/Painted"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1,1,1,1)
        _Metal ("Metal", Float) = 0
        _Gloss ("Gloss", Float) = 0.2
        _Emission ("Emission", Float) = 0
        _Brush ("Brush strokes", 2D) = "gray" {}
        _BrushScale ("Brush scale", Float) = 1.6
        _World ("Strokes fixed to the world", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Metal, _Gloss, _Emission, _BrushScale, _World;
            CBUFFER_END
            TEXTURE2D(_Brush); SAMPLER(sampler_Brush);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ws : TEXCOORD0; float3 normalWS : TEXCOORD1;
                float3 paintPos : TEXCOORD2; float3 paintNormal : TEXCOORD3;
                float4 color : COLOR; float fog : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.paintPos = _World > 0.5 ? o.ws : i.positionOS.xyz;
                o.paintNormal = _World > 0.5 ? o.normalWS : i.normalOS;
                o.color = i.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float3 Strokes(float3 p, float3 n)
            {
                float3 w = pow(abs(normalize(n)), 4); w /= w.x + w.y + w.z;
                p *= _BrushScale;
                return SAMPLE_TEXTURE2D(_Brush, sampler_Brush, p.zy).rgb * w.x
                     + SAMPLE_TEXTURE2D(_Brush, sampler_Brush, p.xz).rgb * w.y
                     + SAMPLE_TEXTURE2D(_Brush, sampler_Brush, p.xy).rgb * w.z;
            }

            float Bands(float ndl)
            {
                return smoothstep(-0.25, 0.3, ndl) * 0.65 + smoothstep(0.35, 0.8, ndl) * 0.35;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 s = Strokes(i.paintPos, i.paintNormal) - 0.5;
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.ws));
                float3 albedo = _BaseColor.rgb * i.color.rgb * (1 + s.r * 0.75);
                albedo *= 1 + float3(0.22, 0.0, -0.22) * s.g;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 light = SampleSH(n) * (1 + s.b * 0.4);
                light += sun.color * Bands(dot(n, sun.direction) + s.r * 0.55) * sun.shadowAttenuation;
                float tight = lerp(8, 70, _Gloss);
                float3 spec = sun.color * smoothstep(0.35, 0.7, pow(saturate(dot(n, normalize(sun.direction + v))), tight) + s.b * 0.5) * sun.shadowAttenuation;
                #ifdef _ADDITIONAL_LIGHTS
                uint count = GetAdditionalLightsCount();
                for (uint k = 0; k < count; k++)
                {
                    Light l = GetAdditionalLight(k, i.ws);
                    light += l.color * l.distanceAttenuation * Bands(dot(n, l.direction) + s.r * 0.55);
                    spec += l.color * l.distanceAttenuation * smoothstep(0.35, 0.7, pow(saturate(dot(n, normalize(l.direction + v))), tight) + s.b * 0.5);
                }
                #endif

                float3 col = albedo * light + spec * albedo * _Metal * 1.8;
                float rim = pow(1 - saturate(dot(n, v)), 3);
                col += rim * float3(0.10, 0.22, 0.36) * saturate(0.6 + n.y * 0.6) * (1 + s.r) * (1 - _World * 0.7);
                col += _BaseColor.rgb * _Emission;
                return float4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }
}
