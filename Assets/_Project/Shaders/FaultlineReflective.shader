Shader "FAULTLINE/ReflectiveSurface"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.75, 0.94, 1.0, 1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        _ReflectionTex ("Planar Reflection Tex", 2D) = "black" {}
        _ReflectionStrength ("Reflection Strength", Range(0.0, 1.0)) = 0.55
        _Distortion ("Normal Distortion", Range(0.0, 0.1)) = 0.03
        _FresnelPower ("Fresnel Power", Range(0.5, 6.0)) = 2.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
                float fogCoord : TEXCOORD4;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_ReflectionTex);
            SAMPLER(sampler_ReflectionTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _BumpMap_ST;
                half _BumpScale;
                half _ReflectionStrength;
                half _Distortion;
                half _FresnelPower;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.screenPos = ComputeScreenPos(posInputs.positionCS);
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 N = normalize(input.normalWS);
                half3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);

                // Simple diffuse + specular lighting
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 L = normalize(mainLight.direction);
                half ndotl = saturate(dot(N, L));
                half3 ambient = SampleSH(N) * albedo.rgb * 0.75;
                half3 diffuse = albedo.rgb * mainLight.color * (ndotl * lerp(0.55, 1.0, mainLight.shadowAttenuation));
                half3 baseCol = ambient + diffuse;

                // Planar reflection sampled in screen space, flipped vertically + normal distortion
                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                screenUV.y = 1.0 - screenUV.y;
                float2 distortUV = saturate(screenUV + normalTS.xy * _Distortion);
                half3 reflCol = SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, distortUV).rgb;

                // Fresnel grazing reflection blend
                half fresnel = lerp(0.28, 1.0, pow(saturate(1.0 - dot(N, V)), _FresnelPower));
                half reflFactor = saturate(_ReflectionStrength * fresnel);

                half3 color = lerp(baseCol, max(baseCol * 0.65, reflCol), reflFactor);
                color = MixFog(color, input.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
