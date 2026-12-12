Shader "Custom/Comics"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        
        [Header(Shadow)]
        _ShadowColor ("Shadow Color", Color) = (0.2, 0.1, 0.3, 1) // Темно-фиолетовый для глубины
        _ShadowThreshold ("Shadow Threshold", Range(-1, 1)) = 0.1 
        
        [Header(Specular)]
        _SpecColor ("Specular Color", Color) = (1,1,1,1)
        _SpecSize ("Specular Size", Range(0, 1)) = 0.98

        [Header(Rim Light)]
        _RimColor ("Rim Color", Color) = (1,1,1,1)
        _RimPower ("Rim Power", Range(0.1, 1)) = 0.9

        [Header(Outline)]
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.2)) = 0.08 // Сделали контур толще!
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        // ==========================================
        // ПРОХОД 1: ЖИРНАЯ ОБВОДКА (INVERTED HULL)
        // ==========================================
        Pass
        {
            Name "Outline"
            Cull Front 

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionHCS : SV_POSITION; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Выдавливаем вершины в пространстве объекта
                float3 offsetPos = IN.positionOS.xyz + IN.normalOS * _OutlineWidth;
                OUT.positionHCS = TransformObjectToHClip(offsetPos);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }

        // ==========================================
        // ПРОХОД 2: ОСНОВНОЙ ЦВЕТ (TOON SHADING)
        // ==========================================
        Pass
        {
            Name "Base"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl" 

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _ShadowColor;
                float _ShadowThreshold;
                float4 _SpecColor;
                float _SpecSize;
                float4 _RimColor;
                float _RimPower;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = positionInputs.positionCS;
                OUT.positionWS = positionInputs.positionWS;
                OUT.normalWS = normalInputs.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                
                // Усиливаем контраст базовой текстуры (опционально)
                half3 baseColor = baseTex.rgb * _BaseColor.rgb;

                Light mainLight = GetMainLight();
                float NdotL = dot(IN.normalWS, mainLight.direction);
                
                // РЕЗКИЙ ПОРОГ СВЕТА/ТЕНИ (Квантование)
                float lightStep = step(_ShadowThreshold, NdotL);
                
                // Цвет на свету и в тени (без фонового засвета!)
                half3 litColor = baseColor * mainLight.color;
                half3 shadowColor = baseColor * _ShadowColor.rgb;
                
                // Если мы на свету — берем litColor, если в тени — shadowColor
                half3 finalColor = lerp(shadowColor, litColor, lightStep);

                // --- БЛИК (Specular) ---
                float3 viewDir = normalize(GetCameraPositionWS() - IN.positionWS);
                float3 halfVector = normalize(mainLight.direction + viewDir);
                float NdotH = dot(IN.normalWS, halfVector);
                
                // Блик появляется ТОЛЬКО если мы на светлой стороне (lightStep) и если угол идеален
                float specular = step(_SpecSize, NdotH) * lightStep; 
                finalColor = lerp(finalColor, _SpecColor.rgb, specular);

                // --- КОНТУРНЫЙ СВЕТ (Rim Light) ---
                float NdotV = dot(IN.normalWS, viewDir);
                float rim = 1.0 - saturate(NdotV); 
                rim = smoothstep(_RimPower, _RimPower + 0.02, rim) * lightStep; 
                finalColor = lerp(finalColor, _RimColor.rgb, rim);

                // Защита от белого пересвета
                finalColor = saturate(finalColor);

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}