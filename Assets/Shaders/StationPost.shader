// Glow, film-style tone curve and vignette for the whole picture, and smooth edges (FXAA).
Shader "Hidden/OrbitalJanitors/StationPost"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex; float4 _MainTex_TexelSize;
    float _Threshold, _Bloom, _Exposure, _Vignette, _Saturation;

    float3 Box(float2 uv, float s)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-s, -s, s, s);
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb
              + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }
    float4 Bright (v2f_img i) : SV_Target
    {
        float3 c = min(Box(i.uv, 1), 12); float b = max(c.r, max(c.g, c.b));
        return float4(c * max(0, b - _Threshold) / max(b, 1e-4), 1);
    }
    float4 Down (v2f_img i) : SV_Target { return float4(Box(i.uv, 1), 1); }
    float4 Up (v2f_img i) : SV_Target { return float4(Box(i.uv, 0.5), 1); }
    float3 Aces(float3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }
    float4 Final (v2f_img i) : SV_Target
    {
        float2 buv = i.uv;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) buv.y = 1 - buv.y;
        #endif
        float3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_BloomTex, buv).rgb * _Bloom;
        float2 d = i.uv - 0.5;
        c *= _Exposure * (1 - _Vignette * smoothstep(0.1, 0.62, dot(d, d) * 1.4));
        c = Aces(c);
        c = lerp(dot(c, float3(0.2126, 0.7152, 0.0722)).xxx, c, _Saturation);
        float grain = frac(sin(dot(i.pos.xy, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
        return float4(c + grain / 255.0, 1);
    }

    // ---- Smooth edges, in the manner of FXAA: find where brightness jumps, walk along that edge both ways to
    // see how it slopes, and shift the sample by that much. _Pixel.z sharpens a picture that is being stretched.
    float4 _Pixel;
    float3 At(float2 uv) { return tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb; }
    float Eye(float3 c) { return sqrt(dot(saturate(c), float3(0.299, 0.587, 0.114))); }
    float4 Smooth (v2f_img i) : SV_Target
    {
        float2 p = _Pixel.xy, uv = i.uv;
        float3 m = At(uv), cn = At(uv + float2(0, p.y)), cs = At(uv - float2(0, p.y)), ce = At(uv + float2(p.x, 0)), cw = At(uv - float2(p.x, 0));
        float M = Eye(m), N = Eye(cn), S = Eye(cs), E = Eye(ce), W = Eye(cw);
        float lo = min(M, min(min(N, S), min(E, W))), hi = max(M, max(max(N, S), max(E, W))), range = hi - lo;
        float3 crisp = clamp(m + (m - (cn + cs + ce + cw) * 0.25) * _Pixel.z, min(m, min(min(cn, cs), min(ce, cw))), max(m, max(max(cn, cs), max(ce, cw))));
        UNITY_BRANCH
        if (range < max(0.04, hi * 0.1)) return float4(crisp, 1);

        float NE = Eye(At(uv + p)), SW = Eye(At(uv - p)), NW = Eye(At(uv + float2(-p.x, p.y))), SE = Eye(At(uv + float2(p.x, -p.y)));
        float upright = abs(NW + NE - 2 * N) + 2 * abs(W + E - 2 * M) + abs(SW + SE - 2 * S);
        float lying = abs(NW + SW - 2 * W) + 2 * abs(N + S - 2 * M) + abs(NE + SE - 2 * E);
        bool level = lying >= upright; // the edge runs left to right
        float up = level ? N : E, down = level ? S : W;
        float gUp = abs(up - M), gDown = abs(down - M);
        float stepLen = level ? p.y : p.x;
        bool downhill = gDown > gUp;
        if (downhill) stepLen = -stepLen;
        float mean = ((downhill ? down : up) + M) * 0.5, slope = max(gUp, gDown) * 0.25;

        float2 along = level ? float2(p.x, 0) : float2(0, p.y);
        float2 on = uv + (level ? float2(0, stepLen * 0.5) : float2(stepLen * 0.5, 0));
        float2 a = on - along, b = on + along;
        float da = Eye(At(a)) - mean, db = Eye(At(b)) - mean;
        bool endA = abs(da) >= slope, endB = abs(db) >= slope;
        static const float stride[7] = { 1, 1, 1.5, 2, 2, 4, 8 };
        [unroll] for (int k = 0; k < 7; k++)
        {
            if (!endA) { a -= along * stride[k]; da = Eye(At(a)) - mean; endA = abs(da) >= slope; }
            if (!endB) { b += along * stride[k]; db = Eye(At(b)) - mean; endB = abs(db) >= slope; }
        }
        float la = level ? uv.x - a.x : uv.y - a.y, lb = level ? b.x - uv.x : b.y - uv.y;
        float nearest = min(la, lb), d = la < lb ? da : db;
        float shift = (d < 0) != (M - mean < 0) ? 0.5 - nearest / (la + lb) : 0; // only the side that is on the wrong side of the edge

        // Single bright or dark pixels: soften a little by how much they stick out.
        float around = (2 * (N + S + E + W) + NE + NW + SE + SW) / 12, out1 = saturate(abs(around - M) / range);
        float soft = smoothstep(0, 1, out1);
        shift = max(shift, soft * soft * 0.6);
        return float4(At(uv + (level ? float2(0, stepLen * shift) : float2(stepLen * shift, 0))), 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Bright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Down
            ENDCG }
        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Up
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Final
            ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Smooth
            ENDCG }
    }
}
