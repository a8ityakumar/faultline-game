Shader "FAULTLINE/SubsurfaceScattering"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.9, 0.25, 0.28, 1)
        _ScatterColor ("Subsurface Scatter Color", Color) = (1.0, 0.45, 0.30, 1)
        _Wrap ("Wrap Diffuse", Range(0.0, 1.0)) = 0.55
        _ScatterStrength ("Backlight Strength", Range(0.0, 2.5)) = 1.15
        _ScatterPower ("Backlight Power", Range(0.5, 6.0)) = 2.4
        _RimStrength ("Rim Scatter Strength", Range(0.0, 2.0)) = 0.65
        _RimPower ("Rim Power", Range(0.5, 6.0)) = 2.8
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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ScatterColor;
                half _Wrap;
                half _ScatterStrength;
                half _ScatterPower;
                half _RimStrength;
                half _RimPower;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 N = normalize(input.normalWS);
                half3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 L = normalize(mainLight.direction);

                // 1. Wrap diffuse (light bleeds softly past the shadow terminator)
                half ndotl = dot(N, L);
                half wrapDiffuse = saturate((ndotl + _Wrap) / (1.0 + _Wrap));
                half3 diffuse = albedo.rgb * mainLight.color * (wrapDiffuse * lerp(0.55, 1.0, mainLight.shadowAttenuation));

                // 2. View-dependent backlit subsurface scattering translucency
                half3 backDir = normalize(L + N * 0.45);
                half backLit = pow(saturate(dot(V, -backDir)), _ScatterPower);
                half3 sss = _ScatterColor.rgb * mainLight.color * (backLit * _ScatterStrength);

                // 3. Soft Fresnel rim scattering
                half rim = pow(saturate(1.0 - dot(N, V)), _RimPower);
                half3 rimGlow = _ScatterColor.rgb * (rim * _RimStrength);

                // Ambient fill
                half3 ambient = SampleSH(N) * albedo.rgb * 0.65;

                half3 color = ambient + diffuse + sss + rimGlow;
                color = MixFog(color, input.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
