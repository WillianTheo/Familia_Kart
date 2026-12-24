Shader "KartFamilia/SkyGradient"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.22, 0.50, 0.92, 1)
        _MidColor ("Mid", Color) = (0.45, 0.70, 0.97, 1)
        _HorizonColor ("Horizon", Color) = (0.86, 0.90, 0.96, 1)
        _BottomColor ("Bottom", Color) = (0.58, 0.74, 0.58, 1)
        _SunDir ("SunDir", Vector) = (0.43, 0.72, -0.55, 0)
        _SunColor ("SunColor", Color) = (1.0, 0.82, 0.48, 1)
        _WarmColor ("WarmHorizon", Color) = (1.0, 0.78, 0.52, 1)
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
            fixed4 _MidColor;
            fixed4 _HorizonColor;
            fixed4 _BottomColor;
            float4 _SunDir;
            fixed4 _SunColor;
            fixed4 _WarmColor;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            // Dither de 1/255: sem ele o degrade do ceu mostra faixas
            // (banding) nas telas de celular, justamente onde o
            // diorama pede ceu de maquete pintada a mao.
            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                // Tres paradas: horizonte creme fino, meio saturado
                // de ceu de brinquedo, zenite mais fundo para as
                // nuvens brancas e o solzinho se destacarem.
                fixed4 col = lerp(_HorizonColor, _MidColor,
                    smoothstep(0.015, 0.22, h));
                col = lerp(col, _TopColor, smoothstep(0.18, 0.62, h));
                col = lerp(_BottomColor, col, smoothstep(-0.16, 0.015, h));
                float3 sunDir = normalize(_SunDir.xyz);
                float s = max(dot(d, sunDir), 0.0);
                // Calor dourado perto do horizonte do lado do sol:
                // tarde de quintal sem virar por-do-sol (o pastel
                // do cenario continua mandando).
                float horizonBand = smoothstep(0.28, 0.0, abs(h - 0.02));
                col.rgb = lerp(col.rgb, _WarmColor.rgb,
                    pow(s, 3.0) * horizonBand * 0.38);
                // Disco alinhado com a luz direcional (e com o
                // solzinho de maquete, que mora na mesma direcao):
                // nucleo pequeno, halo medio e veu largo bem fraco.
                col.rgb += _SunColor.rgb * (pow(s, 700.0) * 1.15
                    + pow(s, 90.0) * 0.30 + pow(s, 7.0) * 0.10);
                col.rgb += (hash12(i.pos.xy) - 0.5) / 255.0;
                return col;
            }
            ENDCG
        }
    }
}
