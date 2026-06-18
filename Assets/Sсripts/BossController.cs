using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BossRhythmSetup
{
    [TextArea(1, 3)] public string Pattern;
    public float Bpm = 120f;
    public float NoteSpeed = 300f;
}

public class BossController : MonoBehaviour
{
    [SerializeField] private RithmGame _rhythmGame;
    [SerializeField] private List<BossRhythmSetup> _setups = new List<BossRhythmSetup>();
    [SerializeField] private float _minInterval = 20f;
    [SerializeField] private float _maxInterval = 40f;

    public event System.Action<int, int> OnRhythmComplete;

    private float _timer;

    void Awake()
    {
        
        var dialogue = FindObjectOfType<DialogueManager>();
        if (dialogue != null)
        {
            enabled = false;
            dialogue.OnDialogueEnd += () => enabled = true;
        }
    }

    void OnEnable()
    {
        ResetTimer();
        if (_rhythmGame != null)
            _rhythmGame.OnCompleted += HandleRhythmComplete;
    }

    void OnDisable()
    {
        if (_rhythmGame != null)
            _rhythmGame.OnCompleted -= HandleRhythmComplete;
    }

    void Update()
    {
        if (_rhythmGame == null) return;
        if (_rhythmGame.gameObject.activeSelf) return; 

        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            TriggerRhythm();
            ResetTimer();
        }
    }

    void TriggerRhythm()
    {
        
        if (_rhythmGame.Patterns != null && _rhythmGame.Patterns.Count > 0)
        {
            int i = Random.Range(0, _rhythmGame.Patterns.Count);
            _rhythmGame.Pattern = _rhythmGame.Patterns[i].Pattern;
        }
        _rhythmGame.ResetState();
        _rhythmGame.gameObject.SetActive(true);
    }

    void HandleRhythmComplete(int score, int maxScore)
    {
        
        if(score >= maxScore/3)
        {
            OnRhythmComplete?.Invoke(score, maxScore);
            ResetTimer();
            _rhythmGame.gameObject.SetActive(false);
        }
        else
        {
            OnRhythmComplete?.Invoke(score, maxScore);
            ResetTimer();
            FindAnyObjectByType<EchoZoneController>().Die();
            _rhythmGame.gameObject.SetActive(false);
        }
    }

    void ResetTimer()
    {
        _timer = Random.Range(_minInterval, _maxInterval);
    }

    
    public void TriggerNow() => TriggerRhythm();
}
