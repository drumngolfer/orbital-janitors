// Unlit-style planet with its own sun direction, a soft day/night line and a glowing atmosphere rim.
Shader "OrbitalJanitors/Planet"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        _SunDir ("Direction to its sun", Vector) = (0.8, 0.35, -0.5, 0)
        _Rim ("Atmosphere", Color) = (0.35, 0.95, 0.95, 1)
        _Brightness ("Brightness", Float) = 1.1
        _Night ("Night side", Color) = (0.01, 0.025, 0.05, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _SunDir; fixed4 _Rim, _Night; float _Brightness;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 wp : TEXCOORD2; };
            v2f vert (appdata_base v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord;
                o.n = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.wp);
                float day = smoothstep(-0.12, 0.65, dot(n, normalize(_SunDir.xyz)));
                float rim = pow(1 - saturate(dot(n, view)), 2.6);
                float3 c = tex2D(_MainTex, i.uv).rgb * _Brightness * day + _Night.rgb;
                return fixed4(c + _Rim.rgb * rim * (0.08 + 1.3 * day), 1);
            }
            ENDCG
        }
    }
}
