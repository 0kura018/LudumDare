using UnityEngine;
using System.Collections;

public class GoldPing : MonoBehaviour
{
    [SerializeField] private EchoLocationCircle _pingLocationCircle;
    [SerializeField] public float PingFrequency = 2f;
    private EchoZoneController _echoZoneController;
    private RadioController _radioController;
    private int _hp = 3;

    private void Awake()
    {
        _echoZoneController = FindObjectOfType<EchoZoneController>();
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
            float freq = PingFrequency*2;
            float maxDist = 5f, speed = 1f;
            if (_radioController != null)
                (maxDist, speed) = _radioController.GetPingParams(PingFrequency);

            EchoLocationCircle circle = Instantiate(_pingLocationCircle, transform.position, Quaternion.identity);
            circle.PingFrequency = freq;
            circle.PingMaxDistance = maxDist;
            circle.PingSpeed = speed;
            _echoZoneController.AddEchoLocationCircle(circle);
            yield return new WaitForSeconds(freq*1.5f);
        }
    }
    private IEnumerator PPing()
    {
        int i = 4;
        while (i > 0)
        {
            float freq = PingFrequency/2;
            float maxDist = 5f, speed = 1f;
            if (_radioController != null)
                (maxDist, speed) = _radioController.GetPingParams(PingFrequency);

            EchoLocationCircle circle = Instantiate(_pingLocationCircle, transform.position, Quaternion.identity);
            circle.PingFrequency = freq;
            circle.PingMaxDistance = maxDist/2;
            circle.PingSpeed = speed*2;
            _echoZoneController.AddEchoLocationCircle(circle);
            yield return new WaitForSeconds(freq*2);
            i--;
        }
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerPing"))
            StartCoroutine(PPing());
    }
}