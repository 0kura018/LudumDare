using UnityEngine;
using System.Collections;

public class EnemyTower : MonoBehaviour
{
    [SerializeField] private EchoLocationCircle _pingLocationCircle;
    [SerializeField] private GameObject _door;
    [SerializeField] public float PingFrequency = 2f;
    private EchoZoneController _echoZoneController;
    private RadioController _radioController;
    private int _hp = 3;
    private Coroutine _pingCoroutine;
    public bool IsDead => _hp <= 0;

    private void OnEnable()
    {
        _hp = 5;
        if (_door != null) _door.SetActive(true);
        PingFrequency = Random.Range(0.2f, 5f);
        if (_pingCoroutine != null) StopCoroutine(_pingCoroutine);
        _pingCoroutine = StartCoroutine(Ping());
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
    
    public void CloseSound()
    {
        _hp--;
        if (_hp <= 0)
        {
            if (_door != null) _door.SetActive(false);
            GameManager.Instance?.NotifyTowerDead(this);
            gameObject.SetActive(false);
        }
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerPing"))
            if(other.GetComponent<EchoLocationCircle>() != null)
                if(other.GetComponent<EchoLocationCircle>().PingFrequency >= PingFrequency - 0.75f 
                   && other.GetComponent<EchoLocationCircle>().PingFrequency <= PingFrequency + 0.75f)
                    CloseSound();
    }
}
