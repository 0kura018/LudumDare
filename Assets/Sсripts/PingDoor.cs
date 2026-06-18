using UnityEngine;
using System.Collections;

public class PingDoor : MonoBehaviour
{
    [SerializeField] private EchoLocationCircle _pingLocationCircle;
    [SerializeField] private GameObject _door;
    [SerializeField] public float PingFrequency = 2f;
    private EchoZoneController _echoZoneController;
    private RadioController _radioController;
    private int _hp = 2;

    private Coroutine _pingCoroutine;

    private void Start()
    {
        if (_pingCoroutine != null) StopCoroutine(_pingCoroutine);
        _pingCoroutine = StartCoroutine(Ping());
    }

    public void ResetState()
    {
        _hp = 3;
        if (_door != null) _door.SetActive(true);
    }

    private IEnumerator Ping()
    {
        while (true)
        {
            if (_echoZoneController == null) _echoZoneController = FindObjectOfType<EchoZoneController>();
            if (_radioController == null) _radioController = FindObjectOfType<RadioController>();

            float freq = PingFrequency;
            float maxDist = 5f, speed = 1f;
            if (_radioController != null)
                (maxDist, speed) = _radioController.GetPingParams(PingFrequency);

            EchoLocationCircle circle = Instantiate(_pingLocationCircle, transform.position, Quaternion.identity);
            circle.PingFrequency = freq;
            circle.PingMaxDistance = maxDist;
            circle.PingSpeed = speed;
            _echoZoneController.AddEchoLocationCircle(circle);
            yield return new WaitForSeconds(freq);
        }
    }
    
    public void OpenDoor()
    {
        _hp--;
        if(_hp <= 0)
        _door.SetActive(false);
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerPing"))
            if(other.GetComponent<EchoLocationCircle>() != null)
                if(other.GetComponent<EchoLocationCircle>().PingFrequency >= PingFrequency - 0.75f 
                   && other.GetComponent<EchoLocationCircle>().PingFrequency <= PingFrequency + 0.75f)
                    OpenDoor();
    }
}
