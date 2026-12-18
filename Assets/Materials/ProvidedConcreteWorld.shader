Shader "Which Way Is Down/Provided Concrete World"
{
    Properties
    {
        [MainTexture] _BaseMap ("Concrete Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _MetersPerTile ("Meters Per Texture Repeat", Range(1, 16)) = 7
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _MetersPerTile;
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
                float3 positionMeters : TEXCOORD2;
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
                float3 sizeInMeters = float3(
                    length(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0))),
                    length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0))),
                    length(mul((float3x3)unity_ObjectToWorld, float3(0, 0, 1))));
                output.positionMeters = input.positionOS.xyz * sizeInMeters;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = abs(input.normalOS);
                float3 p = input.positionMeters;
                float2 surface = n.x > n.z && n.x > n.y ? p.zy :
                                 n.z > n.y ? p.xy : p.xz;
                float2 uv = surface / _MetersPerTile;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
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
