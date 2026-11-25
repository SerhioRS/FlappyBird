using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 2f;
    private Rigidbody  _rb;

    private Controller _contrtoller;
    

    private void Awake() {
        _contrtoller = GetComponent<Controller>();
        _rb = GetComponent<Rigidbody>();    
    }

    private void FixedUpdate() {
         Vector3 velocity = Vector3.forward * _contrtoller.Horizontal * _moveSpeed;
        _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, _rb.linearVelocity.y, velocity.z);
    }

}
