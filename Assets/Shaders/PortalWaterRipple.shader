Shader "Custom/PortalWaterRipple"
{
    Properties
    {
        [Header(Base)]
        _Color ("Water Tint", Color) = (0.12, 0.38, 0.48, 0.55)
        _Brightness ("Brightness", Range(0.3, 3.0)) = 1.15

        [Header(Ripples)]
        _CoordSpace ("Coord Space (0 Obj / 1 UV)", Float) = 0
        _PlaneAxis ("Plane Axis (0 XY / 1 XZ / 2 YZ)", Float) = 0
        _RippleCenter ("Ripple Center (local)", Vector) = (0, 0, 0, 0)
        _RingDensity ("Ring Density", Range(2, 120)) = 22
        _RingSpeed ("Ring Speed", Float) = 1.6
        _RingSharpness ("Ring Sharpness", Range(0.02, 0.95)) = 0.22
        _RingIntensity ("Ring Intensity", Range(0, 2.5)) = 0.55
        _RingSecondary ("Second Ring Layer", Range(0, 1)) = 0.35

        [Header(Noise)]
        _NoiseScale ("Noise Scale", Float) = 9
        _NoiseSpeed ("Noise Flow XY", Vector) = (0.06, 0.09, 0, 0)
        _NoiseAmount ("Noise Amount", Range(0, 0.35)) = 0.1

        [Header(Fresnel)]
        _RimColor ("Edge Glow", Color) = (0.45, 0.92, 1, 0.75)
        _RimPower ("Edge Power", Range(0.15, 10)) = 3.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }
        LOD 200

        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Brightness;
            half _CoordSpace;
            half _PlaneAxis;
            float4 _RippleCenter;
            half _RingDensity;
            half _RingSpeed;
            half _RingSharpness;
            half _RingIntensity;
            half _RingSecondary;
            half _NoiseScale;
            float4 _NoiseSpeed;
            half _NoiseAmount;
            fixed4 _RimColor;
            half _RimPower;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldN : TEXCOORD1;
                float3 objPos : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            float2 PortalPlaneCoords(float3 objPos, half axis)
            {
                if (axis < 0.5) return objPos.xy;
                if (axis < 1.5) return objPos.xz;
                return objPos.yz;
            }

            float RippleMask(float r, half density, half speed, half sharpness)
            {
                float phase = r * density - _Time.y * speed;
                float w = sin(phase);
                return smoothstep(1.0 - sharpness, 1.0, abs(w));
            }

            float FlowNoise(float2 p)
            {
                float2 q = p * _NoiseScale + _Time.y * _NoiseSpeed.xy;
                float a = sin(q.x + sin(q.y * 1.31)) * 0.5 + 0.5;
                float b = sin(q.y * 1.17 - q.x * 0.73 + _Time.y * 0.4) * 0.5 + 0.5;
                return (a + b) * 0.5;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float4 w = mul(unity_ObjectToWorld, v.vertex);
                o.worldPos = w.xyz;
                o.worldN = UnityObjectToWorldNormal(v.normal);
                o.objPos = v.vertex.xyz;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 coord;
                if (_CoordSpace < 0.5)
                {
                    coord = PortalPlaneCoords(i.objPos, _PlaneAxis);
                }
                else
                {
                    coord = (i.uv - 0.5) * 2.0;
                }

                float2 origin = _RippleCenter.xy;
                float r = length(coord - origin);

                float rings = RippleMask(r, _RingDensity, _RingSpeed, _RingSharpness);
                rings += RippleMask(r, _RingDensity * 1.37, _RingSpeed * 0.92, _RingSharpness * 1.1) * _RingSecondary;

                float n = FlowNoise(coord);
                float3 baseCol = _Color.rgb * _Brightness;
                float3 ringCol = baseCol * (1.4 + n * 2.0);
                float3 col = baseCol + ringCol * (rings * _RingIntensity);
                col += (n - 0.5) * _NoiseAmount;

                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 N = normalize(i.worldN);
                float fres = pow(saturate(1.0 - abs(dot(V, N))), _RimPower);
                col += _RimColor.rgb * fres;

                float alpha = saturate(_Color.a + rings * _RingIntensity * 0.35 + fres * _RimColor.a);
                return fixed4(saturate(col), alpha);
            }
            ENDCG
        }
    }

    FallBack Off
}
