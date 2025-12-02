Shader "Custom/AudioReactiveBackground"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.1,0.0,0.2,1)
        _Energy ("Energy", Range(0,1)) = 0
        _RippleSpeed ("Ripple Speed", Range(0,5)) = 1
        _DistortionAmount ("Distortion Amount", Range(0,1)) = 0.2
        _TimeParam ("Time Params", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            ZWrite Off
            Cull Off
            Lighting Off
            Fog { Mode Off }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 pos : SV_POSITION;
            };

            fixed4 _BaseColor;
            float _Energy;
            float _RippleSpeed;
            float _DistortionAmount;
            float _TimeParam;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            // hash-based pseudo noise
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv * 2.0 - 1.0;
                float t = _TimeParam * _RippleSpeed;

                // radial distance from center
                float r = length(uv);

                // radial ripples influenced by energy
                float ripple = sin(8.0 * r - t * (1.0 + 3.0 * _Energy));

                // angular variation
                float angle = atan2(uv.y, uv.x);
                float swirl = sin(angle * 4.0 + t * 0.5);

                // basic pseudo noise
                float2 ncoord = uv * 3.0 + float2(t * 0.2, t * 0.17);
                float noise = hash21(ncoord);

                // distort UV outward/inward with noise and instability
                float distAmt = _DistortionAmount;
                float2 distorted = uv;
                distorted += distAmt * float2(noise - 0.5, ripple * 0.2);

                // recompute radial gradient after distortion
                float rd = length(distorted);
                float vignette = smoothstep(1.3, 0.2, rd);

                // base color modulated by ripples and energy
                float brightnessMod = 0.4 + 0.6 * vignette;
                brightnessMod += 0.25 * ripple * _Energy;
                brightnessMod += 0.15 * swirl * _Energy;

                fixed4 col = _BaseColor * brightnessMod;

                // small highlight ring near some radius
                float ring = smoothstep(0.3, 0.25, abs(rd - 0.4));
                col.rgb += ring * _Energy * 0.3;

                return col;
            }
            ENDCG
        }
    }
    FallBack Off
}
