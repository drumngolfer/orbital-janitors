// Glow, film-style tone curve and vignette for the whole picture.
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
    }
}
