// Full-screen brush filter (Kuwahara) with a little canvas grain, so the frame reads as a painting.
Shader "Hidden/Moshak/PaintFilter"
{
    Properties { _Brush ("Brush strokes", 2D) = "gray" {} _Radius ("Radius", Float) = 3 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D(_Brush); SAMPLER(sampler_Brush);
            float _Radius;

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 px = 1.0 / _ScreenParams.xy;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float3 s = SAMPLE_TEXTURE2D_LOD(_Brush, sampler_Brush, uv * float2(aspect, 1) * 2.3, 0).rgb;
                uv += (s.rg - 0.5) * px * 1.5;           // wobbly edges, like a hand did them

                float3 best = 0; float least = 1e9;
                int r = (int)_Radius;
                for (int q = 0; q < 4; q++)
                {
                    float2 dir = float2(q == 0 || q == 2 ? -1 : 1, q < 2 ? -1 : 1);
                    float3 sum = 0, sq = 0;
                    for (int x = 0; x <= r; x++)
                    for (int y = 0; y <= r; y++)
                    {
                        float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(x, y) * dir * px, 0).rgb;
                        sum += c; sq += c * c;
                    }
                    float n = (r + 1) * (r + 1);
                    float3 mean = sum / n;
                    float variance = dot(abs(sq / n - mean * mean), 1);
                    if (variance < least) { least = variance; best = mean; }
                }
                float grain = SAMPLE_TEXTURE2D_LOD(_Brush, sampler_Brush, i.texcoord * float2(aspect, 1) * 5.1, 0).b;
                float3 sharp = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord, 0).rgb;
                // soft wash with the detail left in, so the colour looks bled into wet paper
                float3 wash = lerp(best, sharp, 0.4);
                // pencil-ink edges where the colour changes quickly
                float l0 = dot(sharp, float3(0.3, 0.59, 0.11));
                float lx = dot(SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord + float2(px.x * 1.5, 0), 0).rgb, float3(0.3, 0.59, 0.11));
                float ly = dot(SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord + float2(0, px.y * 1.5), 0).rgb, float3(0.3, 0.59, 0.11));
                float edge = saturate((abs(lx - l0) + abs(ly - l0)) * 5.0 - 0.12);
                float3 ink = float3(0.10, 0.07, 0.12);
                wash = lerp(wash, wash * ink * 3.0, edge * 0.32 * (0.6 + s.b * 0.8));
                // watercolour never goes black: lift the shadows toward blue-violet, keep lights creamy
                float lum = dot(wash, float3(0.3, 0.59, 0.11));
                wash = lerp(wash, wash * 0.8 + float3(0.05, 0.05, 0.095), saturate(1 - lum * 3.0) * 0.6);
                wash = lerp(wash, float3(dot(wash, 0.33).xxx), 0.14);
                // pigment settles in the dark patches, paper tooth shows in the light ones
                float paper = SAMPLE_TEXTURE2D_LOD(_Brush, sampler_Brush, i.texcoord * float2(aspect, 1) * 9.0, 0).g;
                wash *= 1 + (grain - 0.5) * 0.16 * (1.3 - lum) + (paper - 0.5) * 0.07;
                return float4(wash, 1);
            }
            ENDHLSL
        }
    }
}
