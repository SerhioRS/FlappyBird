Shader "Game/BloodSplat"
{
    Properties
    {
        [MainTexture] _MainTex ("Splat", 2D) = "white" {}
        _Color ("Tint", Color) = (0.62, 0.02, 0.02, 1)
        _EdgeColor ("Ink Edge", Color) = (0.10, 0.00, 0.00, 1)
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
        _Wetness ("Wetness", Range(0, 1)) = 0.55
        _EdgeWidth ("Edge Width", Range(0.001, 0.5)) = 0.12
        _NoiseScale ("Noise Scale", Float) = 7
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "BloodSplat"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _EdgeColor;
                float _Dissolve;
                float _Seed;
                float _Wetness;
                float _EdgeWidth;
                float _NoiseScale;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                return OUT;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 local = frac(p);
                local = local * local * (3.0 - 2.0 * local);

                float a = Hash21(cell);
                float b = Hash21(cell + float2(1.0, 0.0));
                float c = Hash21(cell + float2(0.0, 1.0));
                float d = Hash21(cell + float2(1.0, 1.0));

                return lerp(lerp(a, b, local.x), lerp(c, d, local.x), local.y);
            }

            float Fbm(float2 p)
            {
                float value = 0.0;
                float amplitude = 0.5;

                [unroll]
                for (int i = 0; i < 3; i++)
                {
                    value += amplitude * ValueNoise(p);
                    p = p * 2.03 + 17.1;
                    amplitude *= 0.5;
                }

                return value;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 splat = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                float noise = Fbm(IN.uv * _NoiseScale + _Seed * 37.0);
                float visible = smoothstep(_Dissolve - 0.012, _Dissolve + 0.012, noise);

                // РўС‘РјРЅР°СЏ С‡РµСЂРЅРёР»СЊРЅР°СЏ РєСЂРѕРјРєР° РїРѕСЏРІР»СЏРµС‚СЃСЏ РїСЂСЏРјРѕ РїРµСЂРµРґ СЂР°СЃС‚РІРѕСЂРµРЅРёРµРј СѓС‡Р°СЃС‚РєР°.
                float edgeBand = smoothstep(_Dissolve - _EdgeWidth, _Dissolve, noise) *
                                 (1.0 - smoothstep(_Dissolve, _Dissolve + _EdgeWidth, noise));

                float3 color = splat.rgb * _Color.rgb;
                color = lerp(color, _EdgeColor.rgb, saturate(edgeBand * 1.4));
                color += color * (_Wetness * 0.18) * smoothstep(0.55, 0.9, noise);

                float alpha = splat.a * _Color.a * IN.color.a * visible;
                alpha *= saturate(1.0 - edgeBand * 0.35);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Unlit"
}

