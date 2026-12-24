Shader "KartFamilia/SkyGradient"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.30, 0.58, 0.94, 1)
        _HorizonColor ("Horizon", Color) = (0.82, 0.90, 0.98, 1)
        _BottomColor ("Bottom", Color) = (0.62, 0.78, 0.62, 1)
        _SunDir ("SunDir", Vector) = (-0.45, 0.72, -0.53, 0)
        _SunColor ("SunColor", Color) = (1.0, 0.88, 0.55, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Front
        ZWrite Off
        Fog { Mode Off }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _TopColor;
            fixed4 _HorizonColor;
            fixed4 _BottomColor;
            float4 _SunDir;
            fixed4 _SunColor;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                fixed4 col = lerp(_HorizonColor, _TopColor, smoothstep(0.02, 0.55, h));
                col = lerp(_BottomColor, col, smoothstep(-0.18, 0.02, h));
                float s = max(dot(d, normalize(_SunDir.xyz)), 0.0);
                col.rgb += _SunColor.rgb * (pow(s, 350.0) * 0.9 + pow(s, 10.0) * 0.16);
                return col;
            }
            ENDCG
        }
    }
}
