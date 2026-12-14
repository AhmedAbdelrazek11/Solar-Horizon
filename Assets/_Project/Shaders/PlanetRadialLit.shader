Shader "SolarVoyager/PlanetRadialLit"
{
    Properties
    {
        _BaseMap ("Surface Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.96, 0.89, 1)
        _SunIntensity ("Sun Intensity", Range(0, 3)) = 1.32
        _TerminatorSoftness ("Terminator Softness", Range(0.02, 0.4)) = 0.14
        _AmbientColor ("Deep Space Ambient", Color) = (0.28, 0.32, 0.40, 1)
        _NightRimColor ("Night Side Rim Color", Color) = (0.26, 0.36, 0.54, 1)
        _NightRimPower ("Night Rim Power", Range(1, 8)) = 3.0
        _NightRimIntensity ("Night Rim Intensity", Range(0, 1.5)) = 0.48
        _DayRimColor ("Day Atmosphere Tint", Color) = (0.5, 0.7, 1.0, 1)
        _DayRimPower ("Day Rim Power", Range(1, 8)) = 3.8
        _DayRimIntensity ("Day Rim Intensity", Range(0, 1.5)) = 0.26
        _SpecularIntensity ("Specular Intensity", Range(0, 1)) = 0.08
        _SpecularPower ("Specular Power", Range(4, 128)) = 28
        _DistanceFalloff ("Distance Falloff Strength", Range(0, 0.5)) = 0.20
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Back
        ZWrite On

        Pass
        {
            Name "PlanetRadialForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _SunWorldPosition;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _SunColor;
                half _SunIntensity;
                half _TerminatorSoftness;
                half4 _AmbientColor;
                half4 _NightRimColor;
                half _NightRimPower;
                half _NightRimIntensity;
                half4 _DayRimColor;
                half _DayRimPower;
                half _DayRimIntensity;
                half _SpecularIntensity;
                half _SpecularPower;
                half _DistanceFalloff;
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
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));

                float3 toSun = _SunWorldPosition.xyz - i.positionWS;
                float sunDist = max(length(toSun), 1.0);
                float3 L = toSun / sunDist;

                float distT = saturate((sunDist - 400.0) / 5200.0);
                float distAtten = lerp(1.0 + _DistanceFalloff * 0.55, 1.0 - _DistanceFalloff, distT);

                float NdotL = dot(N, L);
                float softHalf = smoothstep(-_TerminatorSoftness, _TerminatorSoftness * 1.4, NdotL);
                float diffuse = saturate(NdotL * 0.88 + 0.12) * softHalf;

                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), _SpecularPower) * _SpecularIntensity * softHalf;

                float NdotV = saturate(dot(N, V));
                half3 ambient = albedo * _AmbientColor.rgb;
                half3 nightRim = _NightRimColor.rgb * pow(1.0 - NdotV, _NightRimPower) * (1.0 - smoothstep(-0.25, 0.25, NdotL)) * _NightRimIntensity * (0.35 + 0.65 * albedo);
                half3 dayRim = _DayRimColor.rgb * pow(1.0 - NdotV, _DayRimPower) * smoothstep(-0.15, 0.55, NdotL) * _DayRimIntensity;

                half3 col = albedo * _SunColor.rgb * (diffuse * _SunIntensity * distAtten)
                          + _SunColor.rgb * (spec * distAtten)
                          + ambient + nightRim + dayRim;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
