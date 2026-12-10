using Game.Core.Events;

namespace Game.World
{
    /// <summary>
    /// Точка доступа к сервисам мира для объектов, создаваемых в рантайме
    /// (префабы эффектов, снаряды, декали). Заполняется один раз композиционным корнем —
    /// благодаря этому такие объекты не ищут зависимости в сцене (никакого FindObjectOfType)
    /// и не зависят от порядка Awake/OnEnable.
    /// Живёт в геймплейном слое, чтобы Core оставался независимым от домена.
    /// </summary>
    public static class GameContext
    {
        public static IEventBus Events { get; private set; }
        public static EntityIndex Entities { get; private set; }

        public static bool IsReady => Entities != null;

        public static void Initialize(IEventBus events, EntityIndex entities)
        {
            Events = events;
            Entities = entities;
        }

        public static void Clear()
        {
            Events = null;
            Entities = null;
        }
    }
}
