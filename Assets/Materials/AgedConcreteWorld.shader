Shader "Which Way Is Down/Aged Concrete Wall"
{
    Properties
    {
        [MainColor] _BaseColor ("Concrete Color", Color) = (0.20, 0.21, 0.22, 1)
        _PatternScale ("Pattern Scale (per meter)", Range(0.1, 3)) = 0.8
        _NoiseAmount ("Surface Noise", Range(0, 0.3)) = 0.08
        _StainAmount ("Aged Stains", Range(0, 0.35)) = 0.10
        [HideInInspector] _BaseMap ("Base Map", 2D) = "white" {}
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Back
        ZWrite On

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _PatternScale;
                float _NoiseAmount;
                float _StainAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 scaledObjectPosition : TEXCOORD2;
                half3 normalOS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.normalOS = input.normalOS;

                // Physical axis lengths keep the pattern scale uniform on differently sized cubes.
                float3 sizeInMeters = float3(
                    length(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0))),
                    length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0))),
                    length(mul((float3x3)unity_ObjectToWorld, float3(0, 0, 1))));
                output.scaledObjectPosition = input.positionOS.xyz * sizeInMeters * _PatternScale;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 blend = frac(p);
                blend = blend * blend * (3.0 - 2.0 * blend);
                float a = lerp(Hash(cell), Hash(cell + float2(1, 0)), blend.x);
                float b = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), blend.x);
                return lerp(a, b, blend.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = abs(input.normalOS);
                float3 p = input.scaledObjectPosition;
                float2 surface = n.x > n.z && n.x > n.y ? p.zy :
                                 n.z > n.y ? p.xy : p.xz;

                float fine = Noise(surface * 2.4);
                float mottling = Noise(surface * 0.65 + float2(3.7, 8.1));
                float age = Noise(float2(surface.x * 0.23, surface.y * 0.11) + float2(11.2, 5.6));
                float stain = smoothstep(0.55, 0.82, age);
                float shade = 1.0 + (fine - 0.5) * _NoiseAmount
                                  + (mottling - 0.5) * _NoiseAmount * 0.7
                                  - stain * _StainAmount;
                half3 albedo = _BaseColor.rgb * shade;

                half3 normal = normalize(input.normalWS);
                half3 diffuse = max(SampleSH(normal), half3(0.12, 0.12, 0.12));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                diffuse += mainLight.color * mainLight.distanceAttenuation * mainLight.shadowAttenuation
                           * saturate(dot(normal, mainLight.direction));
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light light = GetAdditionalLight(lightIndex, input.positionWS);
                        diffuse += light.color * light.distanceAttenuation * light.shadowAttenuation
                                   * saturate(dot(normal, light.direction));
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(albedo * diffuse, input.fogFactor), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
