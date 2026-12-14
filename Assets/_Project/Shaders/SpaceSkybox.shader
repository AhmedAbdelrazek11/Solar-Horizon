Shader "SolarVoyager/SpaceSkybox"
{
    // Cinematic space skybox: the existing Milky Way cubemap as a soft backdrop,
    // plus sparse pinpoint stars and subtle nebula clouds on deep black space.
    Properties
    {
        [Header(Milky Way Backdrop)]
        [NoScaleOffset] _MilkyWay ("Milky Way Cubemap", Cube) = "black" {}
        _MilkyWayTint ("Tint", Color) = (0.92, 0.95, 1.0, 1)
        _MilkyWayExposure ("Exposure", Range(0, 4)) = 0.48
        _MilkyWayContrast ("Contrast", Range(0.5, 4)) = 2.0
        _BlackPoint ("Black Point", Range(0, 0.4)) = 0.08

        [Header(Procedural Stars)]
        _StarDensity ("Density", Range(15, 200)) = 65
        _StarBrightness ("Brightness", Range(0, 30)) = 6.5
        _StarSize ("Size", Range(0.02, 0.35)) = 0.075
        _StarCoverage ("Coverage", Range(0.01, 0.5)) = 0.06
        _TwinkleSpeed ("Twinkle Speed", Range(0, 5)) = 0.9

        [Header(Nebula)]
        _NebulaColorA ("Color A", Color) = (0.14, 0.26, 0.65, 1)
        _NebulaColorB ("Color B", Color) = (0.55, 0.20, 0.42, 1)
        _NebulaIntensity ("Intensity", Range(0, 2)) = 0.14
        _NebulaScale ("Scale", Range(0.5, 8)) = 2.0

        [Header(Orientation)]
        _Rotation ("Rotation (Y)", Range(0, 360)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURECUBE(_MilkyWay); SAMPLER(sampler_MilkyWay);

            CBUFFER_START(UnityPerMaterial)
                half4 _MilkyWayTint;
                half _MilkyWayExposure, _MilkyWayContrast, _BlackPoint;
                float _StarDensity, _StarBrightness, _StarSize, _StarCoverage, _TwinkleSpeed;
                half4 _NebulaColorA, _NebulaColorB;
                half _NebulaIntensity, _NebulaScale;
                float _Rotation;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings  { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            float3 RotateY(float3 v, float deg)
            {
                float r = radians(deg), s = sin(r), c = cos(r);
                return float3(c * v.x - s * v.z, v.y, s * v.x + c * v.z);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = RotateY(v.positionOS.xyz, _Rotation);
                return o;
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash13(i), n100 = Hash13(i + float3(1,0,0));
                float n010 = Hash13(i + float3(0,1,0)), n110 = Hash13(i + float3(1,1,0));
                float n001 = Hash13(i + float3(0,0,1)), n101 = Hash13(i + float3(1,0,1));
                float n011 = Hash13(i + float3(0,1,1)), n111 = Hash13(i + float3(1,1,1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                            lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                float a = 0.5, s = 0.0;
                [unroll] for (int i = 0; i < 4; i++) { s += a * ValueNoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return s;
            }

            half3 StarColor(float t)
            {
                half3 warm = half3(1.0, 0.74, 0.48);
                half3 white = half3(1.0, 0.98, 0.94);
                half3 blue = half3(0.65, 0.80, 1.0);
                return t < 0.5 ? lerp(warm, white, t * 2.0) : lerp(white, blue, (t - 0.5) * 2.0);
            }

            half3 StarLayer(float3 dir, float density, float size, float coverage, float bright)
            {
                float3 p = dir * density;
                float3 cell = floor(p);
                half3 col = 0;
                [unroll] for (int z = -1; z <= 1; z++)
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float3 c = cell + float3(x, y, z);
                    float3 h = Hash33(c);
                    if (h.x > coverage) continue;
                    float3 starPos = c + 0.2 + 0.6 * Hash33(c + 11.7);
                    float d = length(p - starPos);
                    float core = 1.0 - smoothstep(size * 0.2, size, d);
                    float halo = exp(-d * d / (size * size * 3.0)) * 0.14;
                    float mag = pow(h.y, 4.0) * 0.85 + 0.15;
                    float tw = 0.82 + 0.18 * sin(_Time.y * _TwinkleSpeed * (1.0 + h.z * 2.5) + h.y * 40.0);
                    col += StarColor(h.z) * (core + halo) * mag * tw * bright;
                }
                return col;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dir);

                half3 mw = SAMPLE_TEXTURECUBE(_MilkyWay, sampler_MilkyWay, dir).rgb;
                mw = max(mw - _BlackPoint, 0) / (1.0 - _BlackPoint);
                mw = pow(mw, _MilkyWayContrast) * _MilkyWayExposure * _MilkyWayTint.rgb;

                float n = Fbm(dir * _NebulaScale);
                float mask = smoothstep(0.45, 0.85, Fbm(dir * _NebulaScale * 0.5 + 7.3));
                half3 neb = lerp(_NebulaColorA.rgb, _NebulaColorB.rgb, saturate(n * 1.4 - 0.2)) * pow(n, 3.0) * mask * _NebulaIntensity;

                // Crisp pinpoint stars (faint background field + sparse bright stars)
                half3 stars = StarLayer(dir, _StarDensity, _StarSize, _StarCoverage, _StarBrightness * 0.35);
                stars += StarLayer(dir, _StarDensity * 0.42, _StarSize * 0.85, _StarCoverage * 0.55, _StarBrightness);

                return half4(mw + neb + stars, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
