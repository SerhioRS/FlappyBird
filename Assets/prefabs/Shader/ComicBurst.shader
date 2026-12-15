Shader "Game/ComicBurst"
{
    Properties
    {
        _Color ("Burst Color", Color) = (4, 3.2, 1.2, 1)
        _InkColor ("Ink Color", Color) = (0.05, 0.02, 0.00, 1)
        _Progress ("Progress", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
        _Spikes ("Spikes", Range(3, 12)) = 5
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
            Name "ComicBurst"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _InkColor;
                float _Progress;
                float _Seed;
                float _Spikes;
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
                float angle = atan2(p.y, p.x);

                float star = 0.52 + 0.34 * pow(abs(cos(angle * _Spikes + _Seed)), 3.0);
                float fill = step(radius, star);
                float outline = step(abs(radius - star), 0.045);

                // Полутон внутри звезды: мелкие чернильные точки в шахматном порядке.
                float dots = step(0.62, frac((p.x * 11.0 + p.y * 11.0) + _Seed));
                dots *= step(radius, star * 0.92);

                float3 color = lerp(_Color.rgb, _InkColor.rgb, outline);
                color = lerp(color, _InkColor.rgb, dots * 0.45);

                float alpha = saturate(fill + outline) * saturate(_Progress) * IN.color.a;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Unlit"
}
