using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HumanoidSpawner : MonoBehaviour
{
    [SerializeField] private GameObject _humanoidPrefab;
    [SerializeField] private RectTransform _canvasParent;
    [SerializeField] private Sprite[] _sprites;
    [SerializeField] private int _freeTimeTotal = 4;
    [SerializeField] private int _dangerTimeTotal = 20;
    [SerializeField] private float _spawnInterval = 1.5f;
    [SerializeField] private float _moveSpeed = 150f;
    [SerializeField] private float _arrivalThreshold = 8f;

    [Header("Waves (after rhythm game)")]
    [SerializeField] private int _waveCount = 4;
    [SerializeField] private int _humanoidsPerWave = 5;
    [SerializeField] private float _waveDelay = 1.5f;
    [SerializeField] private float _waveRunSpeed = 350f;

    private readonly List<Humanoid> _active = new List<Humanoid>();
    private Transform[] _spawnPoints;
    private Transform[] _waveSpawnPoints;
    private int _targetCount;
    private float _spawnTimer;

    void Update()
    {
        if (_spawnPoints == null) return;

        _active.RemoveAll(h => h == null);
        if (_active.Count >= _targetCount) return;

        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer > 0f) return;
        _spawnTimer = _spawnInterval;

        SpawnOne();
    }

    public void SpawnWandering(Transform[] spawnPoints, bool[] isThreat)
    {
        ClearAll();

        
        var valid = new System.Collections.Generic.List<Transform>();
        if (spawnPoints != null)
            foreach (var p in spawnPoints)
                if (p != null) valid.Add(p);
        _spawnPoints = valid.ToArray();

        bool anyThreat = false;
        if (isThreat != null)
            foreach (bool t in isThreat)
                if (t) { anyThreat = true; break; }

        _targetCount = anyThreat ? _dangerTimeTotal : _freeTimeTotal;
        _spawnTimer = 0f;
    }

    void SpawnOne()
    {
        if (_humanoidPrefab == null || _canvasParent == null || _spawnPoints == null) return;
        if (_spawnPoints.Length < 2) return;

        int startIdx = PickRandomZone(_spawnPoints, -1);
        if (startIdx < 0) return;

        var go = Instantiate(_humanoidPrefab, _canvasParent);
        go.transform.position = _spawnPoints[startIdx].position;

        var h = go.GetComponent<Humanoid>();
        if (h != null)
        {
            Sprite sprite = _sprites != null && _sprites.Length > 0 ? _sprites[Random.Range(0, _sprites.Length)] : null;
            h.Init(_spawnPoints, startIdx, _moveSpeed + Random.Range(-20f, 20f), _arrivalThreshold, sprite);
            _active.Add(h);
        }
    }

    
    public void StartWaves(Transform target)
    {
        if (target == null) return;

        _waveSpawnPoints = _spawnPoints;
        _spawnPoints = null; 

        _active.RemoveAll(h => h == null);
        foreach (var h in _active)
            h.RunTo(target.position); 

        StopAllCoroutines();
        if (_waveSpawnPoints != null && _waveSpawnPoints.Length >= 1)
            StartCoroutine(WaveRoutine(target));
    }

    IEnumerator WaveRoutine(Transform target)
    {
        for (int w = 0; w < _waveCount; w++)
        {
            for (int i = 0; i < _humanoidsPerWave; i++)
                SpawnOneRunningTo(target);

            if (w < _waveCount - 1)
                yield return new WaitForSeconds(_waveDelay);
        }
    }

    void SpawnOneRunningTo(Transform target)
    {
        if (_humanoidPrefab == null || _canvasParent == null || _waveSpawnPoints == null) return;

        int startIdx = Random.Range(0, _waveSpawnPoints.Length);
        if (_waveSpawnPoints[startIdx] == null) return;

        var go = Instantiate(_humanoidPrefab, _canvasParent);
        go.transform.position = _waveSpawnPoints[startIdx].position;

        var h = go.GetComponent<Humanoid>();
        if (h != null)
        {
            Sprite sprite = _sprites != null && _sprites.Length > 0 ? _sprites[Random.Range(0, _sprites.Length)] : null;
            h.Init(_waveSpawnPoints, startIdx, _waveRunSpeed + Random.Range(-30f, 30f), _arrivalThreshold, sprite);
            h.RunTo(target.position);
            _active.Add(h);
        }
    }

    int PickRandomZone(Transform[] points, int exclude)
    {
        if (points == null || points.Length == 0) return -1;
        if (points.Length == 1) return exclude == 0 ? -1 : 0;
        int idx;
        do { idx = Random.Range(0, points.Length); }
        while (idx == exclude);
        return idx;
    }

    public void ClearAll()
    {
        StopAllCoroutines();
        foreach (var h in _active)
            if (h != null) Destroy(h.gameObject);
        _active.Clear();
        _spawnPoints = null;
        _waveSpawnPoints = null;
    }
}
