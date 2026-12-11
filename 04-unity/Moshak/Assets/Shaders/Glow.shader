// Additive halos, light shafts and dust.
Shader "Moshak/Glow"
{
    Properties { _BaseColor ("Colour", Color) = (1,0.7,0.4,1) _Shaft ("Shaft", Float) = 0 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float _Shaft;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.c = i.c; return o; }
            float4 frag(V i) : SV_Target
            {
                float a;
                if (_Shaft > 0.5)
                {
                    float x = abs(i.uv.x - 0.5) * 2;
                    float streak = 0.7 + 0.3 * sin(i.uv.x * 23 + sin(i.uv.x * 7 + _Time.y * 0.3) * 3);
                    a = pow(saturate(1 - x), 1.5) * smoothstep(0, 0.9, i.uv.y) * streak;
                }
                else
                {
                    float d = length(i.uv - 0.5) * 2;
                    a = pow(saturate(1 - d), 2.2);
                }
                return float4(_BaseColor.rgb * i.c.rgb * a * _BaseColor.a * i.c.a, 1);
            }
            ENDHLSL
        }
    }
}
