Shader "SolarVoyager/SoftParticleAdditive"
{
    // URP-compatible additive particle shader with procedural soft circular radial falloff
    // so particles never render as hard squares.
    Properties
    {
        [HDR] _Tint ("Tint Color", Color) = (1, 1, 1, 1)
        _Softness ("Edge Softness", Range(0.8, 5.0)) = 2.4
        _Intensity ("Intensity", Range(0.0, 4.0)) = 0.85
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+15" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SoftParticleAdditive"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Softness;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float dist = length(i.uv - 0.5) * 2.0;
                if (dist >= 1.0) discard;

                float radial = pow(saturate(1.0 - dist), _Softness);
                float alpha = radial * i.color.a * _Tint.a;
                half3 rgb = i.color.rgb * _Tint.rgb * _Intensity;
                return half4(rgb, saturate(alpha));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
