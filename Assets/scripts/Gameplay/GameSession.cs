using Game.Core;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Owns the run state, round timer and win/lose rules.</summary>
    public sealed class GameSession : MonoBehaviour
    {
        private GameEvents _events;
        private float _duration;
        private float _elapsed;
        private float _snapshotTimer;
        private int _units;
        private int _kills;
        private GameState _state;
        private bool _subscribed;

        public GameSnapshot Snapshot { get; private set; }

        public void Initialize(GameEvents events, float duration)
        {
            Unsubscribe();
            _events = events;
            _duration = Mathf.Max(1f, duration);
            _state = GameState.Running;
            Snapshot = new GameSnapshot(_state, _duration, 0, 0);
            _events.StartRequested += OnStartRequested;
            _events.ArmyChanged += OnArmyChanged;
            _events.EnemyDied += OnEnemyDied;
            _subscribed = true;
        }

        private void Update()
        {
            if (_events == null || !_events.IsRunning || _state != GameState.Running) return;

            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration)
            {
                _elapsed = _duration;
                Finish(GameResult.Win);
                return;
            }

            _snapshotTimer += Time.deltaTime;
            if (_snapshotTimer < 0.1f) return;
            _snapshotTimer = 0f;
            PublishSnapshot();
        }

        private void OnStartRequested()
        {
            if (_state == GameState.Running && _events.IsRunning) return;

            _state = GameState.Running;
            Time.timeScale = 1f;
            _elapsed = 0f;
            _snapshotTimer = 0f;
            _units = 0;
            _kills = 0;
            _events.Begin();
            PublishSnapshot();
        }

        private void OnArmyChanged(int count)
        {
            _units = count;
            if (_state == GameState.Running && _events.IsRunning && count <= 0)
            {
                Finish(GameResult.Lose);
                return;
            }

            PublishSnapshot();
        }

        private void OnEnemyDied(Enemy.Enemy enemy) => _kills++;

        private void Finish(GameResult result)
        {
            if (_state != GameState.Running) return;

            _state = result == GameResult.Win ? GameState.Won : GameState.Lost;
            Time.timeScale = 0f;
            _events.End(result);
            PublishSnapshot();
        }

        private void PublishSnapshot()
        {
            Snapshot = new GameSnapshot(
                _state, Mathf.Max(0f, _duration - _elapsed), _units, _kills);
            _events.PublishSnapshot(Snapshot);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (_events == null || !_subscribed) return;
            _subscribed = false;
            _events.StartRequested -= OnStartRequested;
            _events.ArmyChanged -= OnArmyChanged;
            _events.EnemyDied -= OnEnemyDied;
        }
    }
}
