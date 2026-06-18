using System;
using UnityEngine;
using System.Collections;

public class PingEnemy : MonoBehaviour
{
    [SerializeField] protected float _pingSpeed = 0.6f;
        [SerializeField] protected float _pingMaxDistance = 7f;
        [SerializeField] private EchoLocationCircle _pingLocationCircle;
        [SerializeField] public float PingFrequency = 2f;
        
        [SerializeField] private EchoZoneController _echoZoneController;
        private void Awake()
        {
            _echoZoneController = FindObjectOfType<EchoZoneController>();
        }
    
        private void Start()
        {
            
        }
    
        private void Ping()
        {
            EchoLocationCircle circle = Instantiate(_pingLocationCircle, transform.position, Quaternion.identity);
            circle.PingFrequency = PingFrequency;
            circle.PingMaxDistance = _pingMaxDistance * 1.25f;
            circle.PingSpeed = _pingSpeed;
            _echoZoneController.AddEchoLocationCircle(circle);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("PlayerPing") || other.CompareTag("GoldPing"))
            {
                Ping();
            }
        }
}
