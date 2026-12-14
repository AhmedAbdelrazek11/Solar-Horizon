Shader "SolarVoyager/SaturnRingRadial"
{
    Properties
    {
        _BaseMap ("Ring Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.96, 0.92, 0.84, 0.92)
        _SunColor ("Sun Color", Color) = (1.0, 0.95, 0.88, 1)
        _SunIntensity ("Sun Intensity", Range(0, 2.5)) = 1.05
        _AmbientColor ("Shadow Ambient", Color) = (0.26, 0.30, 0.38, 1)
        _ShadowSoftness ("Shadow Penumbra", Range(0.01, 0.2)) = 0.05
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "SaturnRingForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _SunWorldPosition;
            float4 _SaturnBodySphere;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _SunColor;
                half _SunIntensity;
                half4 _AmbientColor;
                half _ShadowSoftness;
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
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float3 L = normalize(_SunWorldPosition.xyz - i.positionWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));

                // Analytical ray-sphere shadow cast by Saturn's body onto its rings
                float3 oc = i.positionWS - _SaturnBodySphere.xyz;
                float proj = dot(oc, L);
                float ringShadow = 1.0;
                if (proj < 0.0 && _SaturnBodySphere.w > 0.01)
                {
                    float d2 = max(dot(oc, oc) - proj * proj, 0.0);
                    float perpDist = sqrt(d2);
                    ringShadow = smoothstep(
                        _SaturnBodySphere.w * (1.0 - _ShadowSoftness),
                        _SaturnBodySphere.w * (1.0 + _ShadowSoftness),
                        perpDist);
                }

                float sunLift = lerp(0.58, 1.0, abs(dot(normalize(i.normalWS), L)));
                float fScatter = pow(saturate(dot(-V, L)), 5.0) * 0.16;

                half3 light = _AmbientColor.rgb + _SunColor.rgb * ((_SunIntensity * sunLift + fScatter) * ringShadow);
                return half4(tex.rgb * _BaseColor.rgb * light, tex.a * _BaseColor.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
