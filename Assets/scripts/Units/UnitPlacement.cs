using System.Collections.Generic;
using Game.Configs;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Выбирает точку для нового бойца на расширяющихся кольцах вокруг лидера. Проверяет расстояния до
    /// бойцов, но не коллайдеры окружения или проходимость поверхности.
    /// </summary>
    public sealed class UnitPlacement
    {
        /// <summary>Радиус бойца и предел числа попыток на одно размещение.</summary>
        private readonly UnitConfig _config;
        /// <summary>Смещение первой и запасной позиции относительно выбранной опоры.</summary>
        private readonly Vector3 _firstSpawnOffset;

        /// <summary>Запоминает настройки поиска, не привязываясь к конкретному списку отряда.</summary>
        /// <param name="config">Параметры геометрии отряда.</param>
        /// <param name="firstSpawnOffset">Мировое смещение для пустого отряда или неудачного поиска.</param>
        public UnitPlacement(UnitConfig config, Vector3 firstSpawnOffset)
        {
            _config = config;
            _firstSpawnOffset = firstSpawnOffset;
        }

        /// <summary>Ищет первую подходящую позицию за ограниченное число попыток.</summary>
        /// <param name="units">Текущий состав, в котором элемент 0 задаёт центр колец.</param>
        /// <param name="origin">Опора для первого бойца. При существующем лидере не используется.</param>
        /// <returns>Мировая позиция кандидата либо запасная позиция без проверки на пересечение.</returns>
        public Vector3 FindFreePosition(IReadOnlyList<Unit> units, Vector3 origin)
        {
            if (units == null || units.Count == 0) return origin + _firstSpawnOffset;

            // Два бойца с одинаковым расчётным радиусом могут касаться при расстоянии в один диаметр.
            // Сравнивать будем квадраты, поэтому умножение выполняется один раз.
            Vector3 anchor = units[0].transform.position;
            float minDistance = _config.UnitRadius * 2f;
            float minDistanceSqr = minDistance * minDistance;

            for (int attempt = 0; attempt < _config.PlacementAttempts; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);

                // Деление целочисленное: попытки 0–3 идут по кольцу в один диаметр, 4–7 — в два и так
                // далее. Предел задаёт число попыток, не MaxSearchRadius.
                float ring = minDistance * (1f + attempt / 4);

                // Угол равномерен на окружности. Косинус и синус дают компоненты по X и Z, а высота
                // остаётся такой же, как у лидера.
                Vector3 candidate = anchor + new Vector3(
                    Mathf.Cos(angle) * ring,
                    0f,
                    Mathf.Sin(angle) * ring);

                if (IsFree(units, candidate, minDistanceSqr)) return candidate;
            }

            // Отказа в выдаче нет даже при плотном строе. Запасную позицию возвращаем без повторной
            // проверки IsFree.
            return anchor + _firstSpawnOffset;
        }

        /// <summary>
        /// Проверяет, что от кандидата до каждого существующего бойца выдержана минимальная дистанция.
        /// </summary>
        /// <param name="units">Бойцы, с которыми сравнивается кандидат.</param>
        /// <param name="candidate">Пробная точка в мировых координатах.</param>
        /// <param name="minDistanceSqr">Квадрат минимально допустимого расстояния между центрами.</param>
        /// <returns><c>false</c> при первом нарушении; точное равенство порогу допустимо.</returns>
        private static bool IsFree(IReadOnlyList<Unit> units, Vector3 candidate, float minDistanceSqr)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if ((units[i].transform.position - candidate).sqrMagnitude < minDistanceSqr) return false;
            }

            return true;
        }
    }
}
