Shader "SolarVoyager/ThrusterPlume"
{
    // Additive plasma exhaust plume for spacecraft thrusters.
    // Assumes a unit sphere (or tapered mesh) stretched along -Z from nozzle (+0.5) to tail (-0.5).
    Properties
    {
        [HDR] _CoreColor ("Core Color", Color) = (2.2, 3.2, 4.5, 1)
        [HDR] _EdgeColor ("Edge Color", Color) = (0.15, 0.65, 3.0, 1)
        _Intensity ("Intensity", Range(0, 8)) = 1.5
        _ScrollSpeed ("Scroll Speed", Range(0, 40)) = 16.0
        _NoiseScale ("Noise Scale", Range(1, 20)) = 6.0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ThrusterPlume"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _EdgeColor;
                half _Intensity;
                float _ScrollSpeed;
                float _NoiseScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 posOS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.posOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                // Smooth volumetric falloff from center to outer edge
                float fresnel = pow(abs(dot(n, v)), 1.55);

                // Axial progress: 0 at nozzle (+0.5 Z), 1 at tail tip (-0.5 Z)
                float axial = saturate(0.5 - i.posOS.z);
                float env = smoothstep(0.0, 0.16, axial) * pow(1.0 - axial, 1.35);

                // Scrolling plasma turbulence + Mach shock diamonds
                float2 scrollUV = float2(i.uv.x * _NoiseScale, axial * _NoiseScale - _Time.y * _ScrollSpeed * 0.25);
                float plasma = Noise2D(scrollUV) * 0.55 + Noise2D(scrollUV * 2.1 + 3.7) * 0.45;
                float shock = 0.72 + 0.28 * sin(axial * 22.0 - _Time.y * _ScrollSpeed);

                half3 col = lerp(_EdgeColor.rgb, _CoreColor.rgb, saturate(fresnel * 1.15 - axial * 0.35));
                half alpha = env * fresnel * (0.65 + 0.55 * plasma) * shock * _Intensity;
                return half4(col * alpha, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
