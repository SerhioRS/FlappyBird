Shader "Game/MuzzleFlash"
{
    Properties
    {
        _Color ("Outer Color", Color) = (1.6, 0.55, 0.08, 1)
        _CoreColor ("Core Color", Color) = (6, 4, 2, 1)
        _Intensity ("Intensity", Float) = 1
        _Falloff ("Falloff", Range(0.5, 8)) = 2.5
        _Star ("Star", Range(0, 1)) = 0.55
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
            Name "MuzzleFlash"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _CoreColor;
                float _Intensity;
                float _Falloff;
                float _Star;
            CBUFFER_END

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
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float radius = length(p);

                float core = saturate(1.0 - radius);
                float spikes = pow(saturate(1.0 - abs(p.x)), 12.0) +
                               pow(saturate(1.0 - abs(p.y)), 12.0);

                float alpha = saturate(pow(core, _Falloff) + spikes * _Star * core);
                float3 color = lerp(_CoreColor.rgb, _Color.rgb, saturate(radius * 1.6));
                color *= alpha * _Intensity * IN.color.rgb;

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Particles/Unlit"
}
