Shader "SolarVoyager/PlanetAtmosphere"
{
    // Additive Fresnel shell rendered on a sphere slightly larger than the planet.
    // Smoothly feathers to zero at the outer silhouette so there is no hard sphere edge.
    Properties
    {
        [HDR] _Color ("Atmosphere Color", Color) = (0.45, 0.7, 1.6, 1)
        _Power ("Rim Power", Range(0.5, 12)) = 4.5
        _Intensity ("Intensity", Range(0, 8)) = 1.05
        _DayWrap ("Day Side Wrap", Range(-1, 1)) = 0.25
        _NightFloor ("Night Rim Floor", Range(0, 0.3)) = 0.07
        _SunPosition ("Sun Position (world)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Back

        Pass
        {
            Name "Atmosphere"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _SunWorldPosition;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Power, _Intensity, _DayWrap, _NightFloor;
                float4 _SunPosition;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 sunPos = _SunWorldPosition.w > 0.5 ? _SunWorldPosition.xyz : _SunPosition.xyz;
                float3 l = normalize(sunPos - i.positionWS);

                float ndotv = saturate(dot(n, v));
                // Peak near the planet's surface rim and feather smoothly to 0 at the outer shell grazing edge
                float rim = pow(1.0 - ndotv, _Power) * smoothstep(0.0, 0.28, ndotv);
                float day = lerp(_NightFloor, 1.0, smoothstep(-_DayWrap - 0.2, 0.6, dot(n, l)));
                float scatter = 1.0 + 1.4 * pow(saturate(dot(-v, l)), 6.0);

                return half4(_Color.rgb * rim * day * scatter * _Intensity, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
