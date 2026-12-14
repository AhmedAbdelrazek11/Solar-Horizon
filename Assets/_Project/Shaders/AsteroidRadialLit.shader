Shader "SolarVoyager/AsteroidRadialLit"
{
    Properties
    {
        _BaseMap ("Rock Texture", 2D) = "white" {}
        _BaseColor ("Rock Color", Color) = (0.76, 0.74, 0.72, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.96, 0.90, 1)
        _SunIntensity ("Sun Intensity", Range(0, 2)) = 1.15
        _AmbientColor ("Space Ambient", Color) = (0.24, 0.27, 0.33, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Back
        ZWrite On

        Pass
        {
            Name "AsteroidRadialForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _SunWorldPosition;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _SunColor;
                half _SunIntensity;
                half4 _AmbientColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float3 N = normalize(i.normalWS);
                float3 L = normalize(_SunWorldPosition.xyz - i.positionWS);

                float NdotL = dot(N, L);
                float diff = saturate(NdotL * 0.9 + 0.1) * smoothstep(-0.15, 0.2, NdotL);

                half3 col = albedo * (_AmbientColor.rgb + _SunColor.rgb * (diff * _SunIntensity));
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
