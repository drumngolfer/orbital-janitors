// Everyday painted props. Same knobs as Unity's Standard shader (colour, texture, bump, shine, glow),
// plus grime from a small 3D dirt mask wrapped around the whole prop (set by DirtMaskSurface).
Shader "OrbitalJanitors/Prop"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Texture", 2D) = "white" {}
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _Glossiness ("Smoothness", Range(0, 1)) = 0.5
        _GlossFromAlpha ("Smoothness comes from texture alpha", Range(0, 1)) = 0
        _Metallic ("Metallic", Range(0, 1)) = 0
        [HDR] _EmissionColor ("Glow", Color) = (0, 0, 0, 1)
        _EmissionMap ("Glow Picture", 2D) = "white" {}
        _DirtColor ("Grime Color A", Color) = (0.19, 0.155, 0.125, 1)
        _DirtColor2 ("Grime Color B", Color) = (0.4, 0.32, 0.21, 1)
        _DirtVolume ("Dirt (set by script)", 3D) = "white" {}
        _HasVolume ("Has dirt (set by script)", Float) = 0
        _FlashColor ("Completion Flash Color", Color) = (0.45, 0.9, 1, 1)
        _Flash ("Flash Amount (set by script)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.5

        sampler2D _MainTex, _BumpMap, _EmissionMap;
        sampler3D _DirtVolume;
        float4x4 _WorldToVolume, _VolumeToHome;
        fixed4 _Color, _DirtColor, _DirtColor2, _FlashColor;
        half4 _EmissionColor;
        half _Glossiness, _GlossFromAlpha, _Metallic, _HasVolume, _Flash, _ShowDirt;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_EmissionMap;
            float3 worldPos;
        };

        float Hash(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }

        float Noise3(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 paint = tex2D(_MainTex, IN.uv_MainTex);
            fixed3 clean = paint.rgb * _Color.rgb;
            half gloss = _Glossiness * lerp(1.0, paint.a * 1.2, _GlossFromAlpha);
            half3 glow = _EmissionColor.rgb * tex2D(_EmissionMap, IN.uv_EmissionMap).rgb;
            half metal = _Metallic;
            float3 bump = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));

            float3 at = mul(_WorldToVolume, float4(IN.worldPos, 1)).xyz;
            float3 np = mul(_VolumeToHome, float4(at, 1)).xyz * 1.7; // the same as worldPos, until it floats away
            float distant = saturate(length(fwidth(np)) * 16.0 - 0.2);
            float mask = _HasVolume > 0.5 ? tex3Dlod(_DirtVolume, float4(at, 0)).r : 0.0;
            UNITY_BRANCH
            if (mask > 0.001) // clean already? Then none of the dirt has to be worked out
            {
                float n = Noise3(np) * 0.5 + Noise3(np * 2.6 + 7.7) * 0.3 + Noise3(np * float3(7.0, 3.0, 7.0) + 3.1) * 0.2;
                float grit = lerp(Noise3(np * 24.0), 0.5, distant);
                n = saturate(n + (grit - 0.5) * 0.22);
                float dirt = smoothstep(0.05, 0.42, saturate(mask * (0.55 + 0.9 * n)));
                float wet = smoothstep(0.0, 0.05, mask) * (1.0 - dirt);
                fixed3 grime = lerp(_DirtColor.rgb, _DirtColor2.rgb, smoothstep(0.3, 0.68, n)) * (0.65 + 0.7 * grit);

                float cover = dirt * 0.8;
                clean = lerp(clean * (1.0 - 0.18 * wet), grime, cover);
                gloss = lerp(lerp(gloss, 0.9, wet * 0.6), 0.14, dirt);
                metal *= 1.0 - dirt;
                glow *= 1.0 - cover * 0.92;
                bump = normalize(lerp(bump, float3(0, 0, 1), dirt * 0.7));
                glow += half3(1, 0.42, 0.05) * (_ShowDirt * smoothstep(0.02, 0.12, mask));
            }

            o.Albedo = clean;
            o.Normal = bump;
            o.Metallic = metal;
            o.Smoothness = gloss;
            o.Emission = glow + _FlashColor.rgb * _Flash;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
