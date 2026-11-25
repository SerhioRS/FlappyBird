using UnityEngine;

public class Buffs : MonoBehaviour
{
    [SerializeField] private int _currentScore;
    [SerializeField] private int _startScore = 0;
    [SerializeField] private float _moveSpeed = 2f;
    [SerializeField] public Player Player;
    public int CurrentScore => _currentScore;


    private void Start() {
        _startScore = Random.Range(0, 3);
        _currentScore = _startScore;
    }

    public void IncrementScore () {
        _currentScore += 1;
    }

    public void DecrementScore () {
        _currentScore -= 1;
    }

    public void SetStartScore(int score) {
        _startScore = score;
    }

    private void Update() {
        transform.position += Vector3.right * _moveSpeed * Time.deltaTime;
    }

}
