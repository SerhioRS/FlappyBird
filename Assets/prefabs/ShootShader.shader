// Непрозрачный проход URP без расчёта освещения. Цвет поверхности задают
// текстура и цвет материала; скрипты игры этот шейдер напрямую не вызывают.
Shader "Custom/ShootShader"
{
    Properties
    {
        /// <summary>Покомпонентный множитель цвета текстуры. Белый сохраняет исходный цвет.</summary>
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        /// <summary>Основная текстура материала. Без назначенной карты используется белая.</summary>
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            /// <summary>Данные вершины из геометрии модели до преобразования камерой.</summary>
            struct Attributes
            {
                /// <summary>Положение в локальной системе координат объекта.</summary>
                float4 positionOS : POSITION;
                /// <summary>Исходная пара координат первого UV-канала сетки.</summary>
                float2 uv : TEXCOORD0;
            };

            /// <summary>Результат вершинной стадии для растеризации и интерполяции UV.</summary>
            struct Varyings
            {
                /// <summary>Позиция в однородных координатах пространства отсечения.</summary>
                float4 positionHCS : SV_POSITION;
                /// <summary>UV с учётом масштаба и смещения основной текстуры.</summary>
                float2 uv : TEXCOORD0;
            };

            // Текстура содержит пиксели, а связанный с ней сэмплер задаёт правила
            // фильтрации и обработки координат за пределами карты.
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            // Параметры одного материала лежат в UnityPerMaterial. В _BaseMap_ST
            // компоненты xy задают масштаб UV, а zw — смещение рисунка.
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            /// <summary>Переводит вершину в пространство отсечения и применяет настройки UV материала.</summary>
            /// <param name="IN">Локальное положение вершины и исходные UV.</param>
            /// <returns>Положение для растеризатора и преобразованные UV для фрагментной стадии.</returns>
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Функция URP учитывает трансформ модели, вид и проекцию камеры.
                // Деление на однородную координату выполняется позднее в конвейере.
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                // Применяем Tiling и Offset до интерполяции, а не для каждого пикселя.
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            /// <summary>Формирует цвет фрагмента из текстуры и оттенка материала.</summary>
            /// <param name="IN">Интерполированные координаты текущего фрагмента.</param>
            /// <returns>RGBA после покомпонентного умножения, без вычисления освещения.</returns>
            half4 frag(Varyings IN) : SV_Target
            {
                // Альфа тоже умножается, но проход не включает смешивание с фоном:
                // само по себе уменьшение её значения не делает поверхность прозрачной.
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                return color;
            }
            ENDHLSL
        }
    }
}
