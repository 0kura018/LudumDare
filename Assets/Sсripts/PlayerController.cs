using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 3f;
    
    [SerializeField] private EchoZoneController _echoZoneController;
    private Rigidbody2D _rb;

    private void Awake()
    {
        if (_echoZoneController == null)
            _echoZoneController = FindObjectOfType<EchoZoneController>();
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
    }

    private void Start()
    {
        _echoZoneController.Spawn();
    }

    private void FixedUpdate()
    {
        Vector2 moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        Vector2 direction = moveInput.sqrMagnitude > 1f ? moveInput.normalized : moveInput;
        _rb.MovePosition(_rb.position + direction * (_moveSpeed * Time.fixedDeltaTime));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("EnemyPing"))
        {
            _echoZoneController.Die();
        }
    }
}