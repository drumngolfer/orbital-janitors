// Painted surface + layered procedural grime, blended by a per-object dirt mask (red channel, 1 = dirty).
// The clean texture's alpha is how shiny the paint is.
Shader "OrbitalJanitors/Dirtable"
{
    Properties
    {
        _Color ("Clean Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Clean Texture (alpha = gloss)", 2D) = "white" {}
        [NoScaleOffset][Normal] _BumpMap ("Clean Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _Glossiness ("Clean Smoothness", Range(0, 1)) = 0.65
        _Metallic ("Clean Metallic", Range(0, 1)) = 0.0
        _DirtColor ("Grime Color A", Color) = (0.24, 0.19, 0.12, 1)
        _DirtColor2 ("Grime Color B", Color) = (0.18, 0.26, 0.1, 1)
        _DirtCover ("Grime Cover (lower lets paint ghost through)", Range(0, 1)) = 0.93
        _Streak ("Vertical Drips", Range(0, 1)) = 0
        _DirtBump ("Grime Lumpiness", Range(0, 2)) = 0.8
        _DirtGloss ("Grime Smoothness", Range(0, 1)) = 0.12
        _MaskTex ("Dirt Mask (set by script)", 2D) = "white" {}
        _NoiseScale ("Noise Scale (set by script)", Vector) = (10, 10, 0, 0)
        _FlashColor ("Completion Flash Color", Color) = (0.45, 0.9, 1, 1)
        _Flash ("Flash Amount (set by script)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex, _BumpMap, _MaskTex;
        fixed4 _Color, _DirtColor, _DirtColor2, _FlashColor;
        half _Glossiness, _Metallic, _Flash, _DirtCover, _Streak, _DirtBump, _DirtGloss, _BumpScale;
        float4 _NoiseScale;
        float _PlainGrime; // set for everything at once by the quality setting: dirt without lumps
        float _ShowDirt; // set for everything at once while a player holds Q

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_MaskTex;
        };

        float Hash(float2 p)
        {
            float3 q = frac(float3(p.xyx) * 0.1031);
            q += dot(q, q.yzx + 33.33);
            return frac((q.x + q.y) * q.z);
        }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
            return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x),
                        lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
        }

        float Grime(float2 np)
        {
            const float2x2 R = float2x2(0.8, -0.6, 0.6, 0.8); // turn each layer so no grid shows
            float blot = ValueNoise(np) * 0.48 + ValueNoise(mul(R, np) * 2.7 + 7.7) * 0.3 + ValueNoise(mul(R, np.yx) * 6.1 + 3.1) * 0.22;
            float drip = ValueNoise(np * float2(2.6, 0.22)) * 0.6 + ValueNoise(np * float2(7.0, 0.4) + 4.4) * 0.4;
            return lerp(blot, blot * 0.55 + drip * 0.45, _Streak);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float mask = tex2D(_MaskTex, IN.uv_MaskTex).r;
            float2 np = IN.uv_MaskTex * _NoiseScale.xy + _NoiseScale.zw; // runs on across panel seams
            float2 gp = np * 26.0;
            float distant = saturate(length(fwidth(gp)) * 1.2 - 0.2);
            float2 cp = mul(float2x2(0.82, -0.57, 0.57, 0.82), np) * 9.0;
            float closeUp = 1.0 - saturate(length(fwidth(cp)) * 1.6 - 0.25);
            fixed4 paint = tex2D(_MainTex, IN.uv_MainTex);
            fixed3 clean = paint.rgb * _Color.rgb;
            float3 cleanN = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);

            // Clean already? Then none of the dirt has to be worked out.
            o.Albedo = clean;
            o.Normal = cleanN;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness * paint.a;
            o.Emission = _FlashColor.rgb * _Flash;
            o.Alpha = 1;
            UNITY_BRANCH
            if (mask > 0.001)
            {
            float g0 = Grime(np), n = g0;
            // Fine grit, faded out with distance so it never shimmers.
            float speck = lerp(ValueNoise(gp) * 0.6 + ValueNoise(gp * 2.3 + 9.1) * 0.4, 0.5, distant);

            // Crusty mid-size clumps, for when your nose is against it.
            const float2x2 Q = float2x2(0.6, -0.8, 0.8, 0.6);
            float2 cq = mul(Q, cp) * 2.3 + 5.1, cr = mul(Q, cq) * 2.4 + 1.7;
            float clump = lerp(0.5, ValueNoise(cp) * 0.4 + ValueNoise(cq) * 0.35 + ValueNoise(cr) * 0.25, closeUp);
            n = saturate(n + (clump - 0.5) * 0.3);

            // Grime is thicker where noise is high, so edges look scrubbed rather than perfectly round.
            float thick = saturate(mask * (0.55 + 0.9 * n));
            float dirt = smoothstep(0.05, 0.42, thick);

            fixed3 grime = lerp(_DirtColor.rgb, _DirtColor2.rgb, smoothstep(0.3, 0.68, n));
            grime *= (0.72 + 0.56 * speck) * (0.7 + 0.6 * clump);

            // Freshly rinsed rim around the grime reads as wet.
            float wet = smoothstep(0.0, 0.05, mask) * (1.0 - dirt);

            float2 slope = 0;
            UNITY_BRANCH
            if (_PlainGrime < 0.5)
            {
                float e = 0.06, ce = 0.12, c0 = ValueNoise(cp);
                slope = float2(Grime(np + float2(e, 0)) - g0, Grime(np + float2(0, e)) - g0) / e;
                slope += float2(ValueNoise(cp + float2(ce, 0)) - c0, ValueNoise(cp + float2(0, ce)) - c0) / ce * 1.5 * closeUp;
            }
            float3 dirtN = normalize(float3(-slope * _DirtBump * 0.22, 1));

            o.Albedo = lerp(clean * (1.0 - 0.18 * wet), grime, dirt * _DirtCover);
            o.Normal = normalize(lerp(cleanN, dirtN, dirt * 0.85));
            o.Metallic = lerp(_Metallic, 0.0, dirt);
            o.Smoothness = lerp(lerp(_Glossiness * paint.a, 0.9, wet * 0.6), _DirtGloss, dirt);
            o.Emission = _FlashColor.rgb * _Flash + float3(1, 0.42, 0.05) * (_ShowDirt * smoothstep(0.02, 0.12, mask));
            }
        }
        ENDCG
    }
    FallBack "Diffuse"
}
