using UnityEngine;
using System.Collections.Generic;

public class UnitManager : MonoBehaviour
{
    [SerializeField] private Unit _unitPrefab;
    [SerializeField] private float _spawnOffset = 0.3f;
    private Player _player;

    private void Awake()
    {
        _player = FindAnyObjectByType<Player>();
    }


    public void Spawn(int count, Transform parent, Vector3 origin)
    {
        if (_unitPrefab == null || count <= 0 || parent == null || _player == null) return;

        for (int i = 0; i < count && _player.Units.Count < _player.MaxUnitsCount; i++)
        {
            Vector3 pos = origin;
            pos.x += Random.Range(-_spawnOffset, _spawnOffset);
            pos.z += Random.Range(-_spawnOffset, _spawnOffset);

            Instantiate(_unitPrefab, pos, Quaternion.identity, parent);

            _player.AddUnit(_unitPrefab);
        }
    }


    public static void DestroyUnits(List<Unit> units, int count)
    {
        if (units == null || count <= 0) return;

        for (int i = 0; i < count && units.Count > 0; i++)
        {
            int last = units.Count - 1;
            Unit unit = units[last];
            units.RemoveAt(last);

            if (unit != null) Destroy(unit.gameObject);
        }
    }


}
