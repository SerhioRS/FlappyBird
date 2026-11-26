using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 2f;
    [SerializeField] private int _maxUnitsCount = 15;
    public int MaxUnitsCount => _maxUnitsCount;
    private Rigidbody  _rb;
    private Controller _contrtoller;
    private readonly List<Unit> _units = new();
    public IReadOnlyList<Unit> Units => _units;

    public static Transform PlayerTransform;

    public void AddUnit(Unit unit)
    {
        if (_units.Count == _maxUnitsCount) return;
        if (unit != null) _units.Add(unit);
    }

    public void RemoveUnit(Unit unit)
    {
        _units.Remove(unit);
        Destroy(unit.gameObject); 
    }

    public void RemoveUnits(int count) => UnitManager.DestroyUnits(_units, count);

    private void OnEnable()
    {
        GameEvents.UnitDied += RemoveUnit;
        GameEvents.UnitsRemovalRequested += RemoveUnits;
    }

    private void OnDisable()
    {
        GameEvents.UnitDied -= RemoveUnit;   
        GameEvents.UnitsRemovalRequested -= RemoveUnits;     
    }


    private void Awake() {
        _contrtoller = GetComponent<Controller>();
        _rb = GetComponent<Rigidbody>();    
    }

    private void Start()
    {
        PlayerTransform = transform;
    }

    private void FixedUpdate() {
         Vector3 velocity = Vector3.forward * _contrtoller.Horizontal * _moveSpeed;
        _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, _rb.linearVelocity.y, velocity.z);
    }

}
