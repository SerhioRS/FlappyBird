using System;
using UnityEngine;

public class Buffs : MonoBehaviour
{
    [SerializeField] private int _startScore = 0;
    [SerializeField] private float _moveSpeed = 2f;
    [SerializeField] private Unit _unitPrefab;
    private int _currentScore;
    public int CurrentScore => _currentScore;

    private void OnEnable()
    {
        GameEvents.ScoreChanged += OnScoreChanged;
        GameEvents.UnitPickedUp += OnUnitPickedUp;
    }

    private void OnDisable()
    {
        GameEvents.ScoreChanged -= OnScoreChanged;
        GameEvents.UnitPickedUp -= OnUnitPickedUp;
    }

    public void SetStartScore(int score) => _startScore = score;

    private void OnScoreChanged(int delta) { _currentScore += delta;} 

    private void OnUnitPickedUp(Unit unit)
    {
       if (_unitPrefab == null) return;
       if (_currentScore == 0) return;

       if (_currentScore < 0 )
        {
            GameEvents.RequestUnitsRemoval(-_currentScore);
        }
        else
        {
            unit.GetComponent<UnitManager>().Spawn(_currentScore, Player.PlayerTransform, unit.transform.position);
        }
    }

    private void Start() {
        _currentScore = _startScore;
    }

    private void Update() {
        transform.position += Vector3.right * _moveSpeed * Time.deltaTime;
    }

}
