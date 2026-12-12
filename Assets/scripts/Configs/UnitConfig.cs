using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Описывает здоровье, геометрию построения, движение ведомых и область поиска противников. Начальные
    /// параметры бойца и настройки размещения читаются разными компонентами.
    /// </summary>
    [CreateAssetMenu(menuName="Game/Unit Config", fileName="UnitConfig")]
    public sealed class UnitConfig : ScriptableObject
    {
         /// <summary>База здоровья бойца при создании и при пересчёте характеристик.</summary>
         [field: Tooltip("Базовый запас HP одного бойца. При выдаче из пула текущее здоровье полностью восстанавливается до рассчитанного максимума.")]
         [field: SerializeField, Min(1f)] public float HitPoints { get; private set; } = 3f;

         /// <summary>Расчётный радиус для расстановки и порог остановки ведомого у своей точки.</summary>
         [field: Tooltip("Радиус бойца в единицах мира. При размещении центры стараются разнести на два радиуса; ведомый останавливается в одном радиусе от своей точки.")]
         [field: SerializeField, Min(0.01f)] public float UnitRadius {get; private set;} = 0.3f;

         /// <summary>
         /// Сохранённый параметр радиуса поиска. Текущие кольца <c>UnitPlacement</c> строятся по
         /// <see cref="UnitRadius"/>.
         /// </summary>
         [field: Tooltip("Резервный радиус поиска места. Сейчас не используется: расстояние до первого кольца равно двум Unit Radius.")]
         [field: SerializeField, Min(0.01f)] public float SearchRadius {get; private set;} = 0.3f;

         /// <summary>Лимит случайных кандидатов перед переходом к запасной точке.</summary>
         [field: Tooltip("Сколько позиций проверить при добавлении бойца. Каждые четыре попытки кольцо расширяется. Если места нет, используется First Spawn Offset.")]
         [field: SerializeField, Min(1)] public int PlacementAttempts {get; private set;} = 16; 

         /// <summary>
         /// Дистанция автоматического поиска цели; сравнение строгое и не зависит от дальности луча.
         /// </summary>
         [field: Tooltip("Радиус обнаружения живых врагов в единицах мира. Цель должна быть ближе этой границы. Дальность самого луча задаёт Range в Weapon Config.")]
         [field: SerializeField, Min(0.1f)] public float FindEnemyRadius {get; private set;} = 2f;

         /// <summary>Сохранённый предел радиуса, который алгоритм расширения колец сейчас не читает.</summary>
         [field: Tooltip("Резервная граница поиска места в единицах мира. Сейчас кольца ограничены числом Placement Attempts, а не этим полем.")]
         [field: SerializeField, Min(0.1f)] public float MaxSearchRadius {get; private set;} = 1f;

         /// <summary>Базовая скорость догоняющего бойца, до поправки на уровень отряда.</summary>
         [field: Tooltip("Скорость ведомого на пути к точке строя, в единицах мира в секунду. Умножается на бонус уровня; у лидера своя скорость в Player Config.")]
         [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 2f;
    }

    
}