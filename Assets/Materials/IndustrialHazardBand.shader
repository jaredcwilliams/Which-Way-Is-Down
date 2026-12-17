Shader "VisualRefinement/Industrial Hazard Band"
{
    Properties
    {
        _YellowColor("Worn yellow paint", Color) = (0.84, 0.57, 0.12, 1)
        _BlackColor("Black paint", Color) = (0.055, 0.06, 0.065, 1)
        _Wear("Paint wear", Range(0, 1)) = 0.5
        _SurfaceOffset("Surface offset", Float) = 0.003
        [HideInInspector] _MapX("Map X", Vector) = (1, 0, 0, 0)
        [HideInInspector] _MapY("Map Y", Vector) = (0, 1, 0, 0)
        [HideInInspector] _MapZ("Map Z", Vector) = (0, 0, 1, 0)
        [HideInInspector] _BandData("Band", Vector) = (0, 0.2, 0.13, 0)
        [HideInInspector] _RadialData("Rounded mapping", Vector) = (0, 0, 1, 1)
        [HideInInspector] _RoundedRepeats("Rounded repeats", Float) = 1
        [HideInInspector] _WallPanels("Wall panel seams", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest+5" }
        Cull Back
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _YellowColor, _BlackColor;
            float4 _MapX, _MapY, _MapZ, _BandData, _RadialData;
            float _Wear, _SurfaceOffset, _RoundedRepeats, _WallPanels;
        CBUFFER_END
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 mapPosition : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionWS : TEXCOORD2;
            float4 screenPosition : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Varyings Vert(Attributes input)
        {
            Varyings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 p = input.positionOS.xyz;
            output.mapPosition = float3(dot(p, _MapX.xyz), dot(p, _MapY.xyz), dot(p, _MapZ.xyz));
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.positionWS = TransformObjectToWorld(p) + normalize(output.normalWS) * _SurfaceOffset;
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.screenPosition = ComputeScreenPos(output.positionCS);
            return output;
        }
        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }
        float Noise2(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                        lerp(Hash21(i + float2(0, 1)), Hash21(i + 1), f.x), f.y);
        }
        // Band and panel masks are evaluated from the source mesh surface.
        // Copied vertices are offset only a few millimetres to prevent z-fighting.
        void SurfaceMasks(Varyings input, out float u, out float v,
            out float band, out float joint, out float bolt)
        {
            float3 p = input.mapPosition;
            float3 n = cross(ddx(p), ddy(p));
            n *= rsqrt(max(dot(n, n), 1e-12));
            clip(0.85 - abs(n.y)); // do not paint over platform tops or undersides
            u = abs(n.x) > abs(n.z) ? p.z : p.x;
            if (_BandData.w > 0.5)
            {
                float2 radial = (p.xz - _RadialData.xy) / max(_RadialData.zw, float2(0.001, 0.001));
                float theta = atan2(radial.y, radial.x) / 6.28318530718;
                u = theta * _RoundedRepeats * (2 * _BandData.z);
            }
            v = p.y - _BandData.x;
            band = step(_BandData.x, p.y) * step(p.y, _BandData.y);
            float2 size = float2(2.0, 1.6);
            float2 cell = frac(float2(u, p.y) / size);
            float2 distanceToGrid = min(cell, 1 - cell) * size;
            float aa = max(max(fwidth(u), fwidth(p.y)), 0.002);
            joint = (1 - smoothstep(0.009, 0.009 + aa, min(distanceToGrid.x, distanceToGrid.y))) * _WallPanels;
            bolt = (1 - smoothstep(0.023, 0.023 + aa, length(distanceToGrid))) * _WallPanels;
            clip(max(band, max(joint, bolt)) - 0.04);
        }
        half4 Frag(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float u, v, band, joint, bolt;
            SurfaceMasks(input, u, v, band, joint, bolt);
            float height = max(_BandData.y - _BandData.x, 0.01);
            float phase = (u + v) / max(_BandData.z, 0.005);
            float wave = sin(phase * 3.14159265359);
            float aa = max(fwidth(phase) * 3.14159265359, 0.015);
            float yellow = smoothstep(-aa, aa, wave);
            float2 wearPosition = float2(u, v) / height;
            float fine = Hash21(floor(wearPosition * 55));
            float coarse = Noise2(wearPosition * 6);
            float edgeDistance = min(saturate(v / height), 1 - saturate(v / height));
            float chippedEdge = (1 - smoothstep(0.015, 0.12, edgeDistance)) * step(0.53, coarse);
            float chip = saturate(step(0.977, fine) + chippedEdge) * _Wear;
            half3 paint = lerp(_BlackColor.rgb, _YellowColor.rgb, yellow);
            paint *= lerp(1, 0.72 + 0.28 * coarse, _Wear);
            paint = lerp(paint, half3(0.19, 0.18, 0.16), chip);
            half3 seams = half3(0.012, 0.016, 0.019);
            seams = lerp(seams, half3(0.12, 0.13, 0.14), bolt);
            half3 color = lerp(seams, paint, band);
            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = input.screenPosition;
            #else
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #endif
            Light mainLight = GetMainLight(shadowCoord);
            half diffuse = saturate(dot(normalize(input.normalWS), mainLight.direction));
            half3 illumination = half3(0.48, 0.48, 0.48) +
                0.6 * mainLight.color * diffuse * mainLight.shadowAttenuation;
            return half4(color * illumination, 1);
        }
        half4 DepthFrag(Varyings input) : SV_Target
        {
            float u, v, band, joint, bolt;
            SurfaceMasks(input, u, v, band, joint, bolt);
            return 0;
        }
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment DepthFrag
            ENDHLSL
        }
    }
    Fallback Off
}
