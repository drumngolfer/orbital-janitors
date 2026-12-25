// Window glass with washable grime: nearly invisible once it's clean.
Shader "OrbitalJanitors/DirtyGlass"
{
    Properties
    {
        _Color ("Glass Tint (alpha = how visible)", Color) = (0.35, 0.75, 0.8, 0.05)
        _DirtColor ("Grime Color A", Color) = (0.17, 0.16, 0.16, 1)
        _DirtColor2 ("Grime Color B", Color) = (0.38, 0.29, 0.22, 1)
        _DirtCover ("Grime Cover", Range(0, 1)) = 0.86
        _MaskTex ("Dirt Mask (set by script)", 2D) = "white" {}
        _NoiseScale ("Noise Scale (set by script)", Vector) = (10, 10, 0, 0)
        _FlashColor ("Completion Flash Color", Color) = (0.45, 0.9, 1, 1)
        _Flash ("Flash Amount (set by script)", Float) = 0
        _Runs ("Grime Runs (narrow, long: down a window)", Vector) = (5, 0.5, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        sampler2D _MaskTex;
        fixed4 _Color, _DirtColor, _DirtColor2, _FlashColor;
        half _DirtCover, _Flash;
        float4 _NoiseScale, _Runs;
        float _ShowDirt;

        struct Input { float2 uv_MaskTex; };

        float Hash(float2 p)
        {
            float3 q = frac(float3(p.xyx) * 0.1031);
            q += dot(q, q.yzx + 33.33);
            return frac((q.x + q.y) * q.z);
        }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p), f = frac(p), u = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float mask = tex2D(_MaskTex, IN.uv_MaskTex).r;
            float2 np = IN.uv_MaskTex * _NoiseScale.xy + _NoiseScale.zw;
            float n = ValueNoise(np) * 0.35 + ValueNoise(np * 2.7 + 7.7) * 0.25 + ValueNoise(np * _Runs.xy + 3.1) * 0.4; // runs down the pane
            float dirt = smoothstep(0.05, 0.42, saturate(mask * (0.55 + 0.9 * n)));
            float thin = smoothstep(0.62, 0.3, n); // light gets through where it's thin

            o.Albedo = lerp(_Color.rgb, lerp(_DirtColor.rgb, _DirtColor2.rgb, smoothstep(0.3, 0.68, n)), dirt);
            o.Metallic = 0;
            o.Smoothness = lerp(0.5, 0.1, dirt);
            float show = _ShowDirt * smoothstep(0.02, 0.12, mask);
            o.Emission = _FlashColor.rgb * _Flash + float3(1, 0.42, 0.05) * show;
            o.Alpha = saturate(lerp(_Color.a, _DirtCover * (1.0 - 0.45 * thin), dirt) + _Flash * 0.3 + show * 0.5);
        }
        ENDCG
    }
    FallBack Off
}
