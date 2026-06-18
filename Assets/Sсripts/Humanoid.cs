using UnityEngine;

public class Humanoid : MonoBehaviour
{
    private float _speed;
    private float _arrivalThreshold;

    private Transform[] _zones;
    private int _currentZone = -1;
    private Vector3 _destination;

    private bool _running;
    private Vector3 _runTarget;

    public void Init(Transform[] zones, int startZoneIndex, float speed, float arrivalThreshold, Sprite sprite)
    {
        _zones = zones;
        _speed = speed;
        _arrivalThreshold = arrivalThreshold;
        _currentZone = startZoneIndex;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null && sprite != null) sr.sprite = sprite;
        var img = GetComponent<UnityEngine.UI.Image>();
        if (img != null && sprite != null) img.sprite = sprite;

        PickDestination();
    }

    public void RunTo(Vector3 target)
    {
        _running = true;
        _runTarget = target;
    }

    void PickDestination()
    {
        if (_zones == null || _zones.Length <= 1) return;

        int next;
        do { next = Random.Range(0, _zones.Length); }
        while (next == _currentZone);

        _currentZone = next;
        _destination = _zones[next].position;
    }

    void Update()
    {
        if (_running)
        {
            transform.position = Vector3.MoveTowards(transform.position, _runTarget, _speed * Time.deltaTime);
            if (Vector3.Distance(transform.position, _runTarget) < _arrivalThreshold)
                Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, _destination, _speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, _destination) < _arrivalThreshold)
            Destroy(gameObject);
    }
}
