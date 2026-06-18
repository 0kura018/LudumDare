using UnityEngine;
using System.Collections;

public class PlayerPing : MonoBehaviour
{
    [SerializeField] protected float _pingSpeed = 1f;
    [SerializeField] protected float _pingMaxDistance = 12f;
    [SerializeField] private RadioController _radioController;
    [SerializeField] private EchoLocationCircle _pingLocationCircle;

    private EchoZoneController _echoZoneController;
    private void Awake()
    {
        _echoZoneController = FindObjectOfType<EchoZoneController>();
        if (_radioController == null)
            _radioController = FindObjectOfType<RadioController>();
    }

    private void Start()
    {
        StartCoroutine(Ping());

    }

    private IEnumerator Ping()
    {
        while (true)
        {
            float freq = _radioController != null ? _radioController.PingFrequency : 2f;
            yield return new WaitForSeconds(freq);
            EchoLocationCircle circle = Instantiate(_pingLocationCircle, transform.position, Quaternion.identity);
            circle.PingFrequency = freq;
            circle.PingMaxDistance = _radioController != null ? _radioController.PingMaxDistance : _pingMaxDistance;
            circle.PingSpeed = _pingSpeed;
            _echoZoneController.AddEchoLocationCircle(circle);
            
        }
    }


    
}
