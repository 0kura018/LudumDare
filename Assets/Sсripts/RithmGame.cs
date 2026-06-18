using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using System;

[System.Serializable]
public class PatternData
{
    [TextArea(3, 10)]
    public string Pattern;
}


public class RithmGame : MonoBehaviour
{
    [Header("Rhythm")]
    public float Bpm = 120f;
    public float BaseSpeed = 300f; 

    [TextArea(3, 10)]
    public string Pattern = "1 2 3 4 4 4 2 3 1 3 1234 32 12 (s0.3)[32]";
    
    public List<PatternData> Patterns = new List<PatternData>();

    [Header("References")]
    public RectTransform[] SpawnPoints = new RectTransform[4]; 
    public GameObject[] NotePrefabs = new GameObject[4]; 
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI MultiplierText;
    public TextMeshProUGUI SpamStateText;

    [Header("Hit Zone")]
    public float HitZoneY = -300f;      
    public float MissThreshold = 120f;  
    public float PerfectWindow = 30f;   
    public float HitWindow = 80f;       

    [Header("Score")]
    public int ScorePerfect = 200;
    public int ScoreGood    = 150;
    public int ScoreMiss    = -25;
    public int ScoreError   = -75;

    [Header("Input Keys (Lanes 1–4)")]
    public KeyCode[] LaneKeys = { KeyCode.D, KeyCode.F, KeyCode.J, KeyCode.K };

    [Header("Spam Protection")]
    public int SpamMissCount = 6;
    public float SpamWindow = 0.75f;
    public float SpamLockDuration = 0.35f;

    [Header("Audio")]
    public AudioSource HitSoundSource;
    public AudioClip HitSound;
    public AudioSource MusicSource;
    [Range(0f, 1f)] public float DuckAmount = 0.3f;
    public float DuckDuration = 0.15f;
    public float DuckFade = 0.25f;

    

    private List<ScheduledNote> _schedule;
    private int _nextIndex;
    private float _startTime;

    private readonly Queue<float> _missTimestamps = new Queue<float>();
    private float _inputLockedUntil;

    private int _score;
    private int _combo;
    private int _maxScore;
    private bool _gameComplete;
    private float _musicBaseVolume;
    private Coroutine _duckCoroutine;

    public int Score => _score;
    public int Combo => _combo;
    public int MaxScore => _maxScore;

    public event System.Action<int, int> OnCompleted;

    
    public void ApplySetup(string newPattern, float newBpm, float newNoteSpeed)
    {
        Pattern = newPattern;
        Bpm = newBpm;
        BaseSpeed = newNoteSpeed;
    }

    public void ResetState()
    {
        foreach (var note in RhythmNote.ActiveNotes)
            if (note != null) Destroy(note.gameObject);
        RhythmNote.ActiveNotes.Clear();
        _missTimestamps.Clear();
        _inputLockedUntil = 0f;
        _score = 0;
        _combo = 0;
        _gameComplete = false;
        if (_duckCoroutine != null) { StopCoroutine(_duckCoroutine); _duckCoroutine = null; }
        if (MusicSource != null) MusicSource.volume = _musicBaseVolume;
        _schedule = BuildSchedule();
        _nextIndex = 0;
        _startTime = Time.time;
    }

    struct ScheduledNote
    {
        public float Time;
        public int[] Lanes;
        public float Speed;
    }

    

    void OnEnable()
    {
        RhythmNote.OnNoteFellThrough += HandleNoteFell;
        
        _nextIndex = 0;
        _gameComplete = false;
        _startTime = Time.time;
    }

    void OnDisable()
    {
        RhythmNote.OnNoteFellThrough -= HandleNoteFell;
        foreach (var note in RhythmNote.ActiveNotes)
            if (note != null) Destroy(note.gameObject);
        RhythmNote.ActiveNotes.Clear();
        
        if (MusicSource != null) MusicSource.volume = _musicBaseVolume;
        _duckCoroutine = null;
    }

    void Start()
    {
        RhythmNote.ActiveNotes.Clear();
        _missTimestamps.Clear();
        _inputLockedUntil = 0f;
        _score = 0;
        _combo = 0;
        _gameComplete = false;

        if (MusicSource != null)
            _musicBaseVolume = MusicSource.volume;

        _schedule = BuildSchedule();
        _nextIndex = 0;
        _startTime = Time.time;
    }

    void Update()
    {
        if (_gameComplete) return;

        float elapsed = Time.time - _startTime;

        while (_nextIndex < _schedule.Count && elapsed >= _schedule[_nextIndex].Time)
            Spawn(_schedule[_nextIndex++]);

        if (Time.time >= _inputLockedUntil)
            for (int i = 0; i < LaneKeys.Length && i < 4; i++)
                if (Input.GetKeyDown(LaneKeys[i]))
                    TryHit(i + 1);

        if (ScoreText != null)
            ScoreText.text = _score.ToString();

        if (MultiplierText != null)
        {
            float mult = GetMultiplier();
            MultiplierText.text = $"x{mult:F1}";
        }

        if (SpamStateText != null)
        {
            if (Time.time < _inputLockedUntil)
                SpamStateText.text = $"BLOCKED ({(_inputLockedUntil - Time.time):F1}с)";
            else
                SpamStateText.text = "";
        }

        
        if (_nextIndex >= _schedule.Count && RhythmNote.ActiveNotes.Count == 0 && !_gameComplete)
        {
            _gameComplete = true;
            Debug.Log($"[RithmGame] Игра завершена: {_score}/{_maxScore}");
            OnCompleted?.Invoke(_score, _maxScore);
        }
    }

    

    void Spawn(ScheduledNote note)
    {
        foreach (int lane in note.Lanes)
        {
            if (lane < 1 || lane > 4) continue;
            var prefab = NotePrefabs[lane - 1];
            if (prefab == null) continue;
            var go = Instantiate(prefab, transform);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = SpawnPoints[lane - 1].anchoredPosition;
            go.GetComponent<RhythmNote>().Init(lane, note.Speed, HitZoneY, MissThreshold);
        }
    }

    

    void TryHit(int lane)
    {
        RhythmNote best = null;
        float bestDist = float.MaxValue;

        foreach (var note in RhythmNote.ActiveNotes)
        {
            if (note.Lane != lane) continue;
            float d = Mathf.Abs(note.CanvasY - HitZoneY);
            if (d < bestDist) { bestDist = d; best = note; }
        }

        if (best != null && bestDist <= HitWindow)
        {
            bool perfect = bestDist <= PerfectWindow;
            int baseScore = perfect ? ScorePerfect : ScoreGood;
            int gained = Mathf.RoundToInt(baseScore * GetMultiplier());

            _combo++;
            _score += gained;

            if (HitSoundSource != null && HitSound != null)
                HitSoundSource.PlayOneShot(HitSound);

            Debug.Log($"{(perfect ? "PERFECT" : "GOOD")}  lane={lane}  +{gained}  combo={_combo}  score={_score}");

            RhythmNote.ActiveNotes.Remove(best);
            Destroy(best.gameObject);
        }
        else
        {
            _combo = 0;
            _score += ScoreError;
            RegisterSpamMiss();
            DuckMusicOnce();
            Debug.Log($"ERROR  lane={lane}  {ScoreError}  score={_score}");
        }
    }

    void HandleNoteFell(int lane)
    {
        _combo = 0;
        _score += ScoreMiss;
        DuckMusicOnce();
        Debug.Log($"MISS (fell)  lane={lane}  {ScoreMiss}  score={_score}");
    }

    

    float GetMultiplier()
    {
        if (_combo >= 20) return 2.0f;
        if (_combo >= 10) return 1.5f;
        if (_combo >=  5) return 1.2f;
        return 1.0f;
    }

    

    void RegisterSpamMiss()
    {
        float now = Time.time;
        _missTimestamps.Enqueue(now);

        while (_missTimestamps.Count > 0 && now - _missTimestamps.Peek() > SpamWindow)
            _missTimestamps.Dequeue();

        if (_missTimestamps.Count >= SpamMissCount)
        {
            _inputLockedUntil = now + SpamLockDuration;
            _missTimestamps.Clear();
            Debug.Log($"Input locked for {SpamLockDuration}s");
        }
    }

    

    void DuckMusicOnce()
    {
        if (MusicSource == null) return;
        if (_duckCoroutine != null) StopCoroutine(_duckCoroutine);
        _duckCoroutine = StartCoroutine(DuckRoutine());
    }

    IEnumerator DuckRoutine()
    {
        float low = _musicBaseVolume * (1f - DuckAmount);
        MusicSource.volume = low;
        yield return new WaitForSeconds(DuckDuration);

        float t = 0f;
        while (t < DuckFade)
        {
            t += Time.deltaTime;
            MusicSource.volume = Mathf.Lerp(low, _musicBaseVolume, t / DuckFade);
            yield return null;
        }
        MusicSource.volume = _musicBaseVolume;
        _duckCoroutine = null;
    }

    

    List<ScheduledNote> BuildSchedule()
    {
        float beatSec = 60f / Bpm;
        float t = 0f;
        var list = new List<ScheduledNote>();
        int totalNotes = 0;
        
        int i = UnityEngine.Random.Range(0, Patterns.Count);
        Pattern = Patterns.Count > 0 ? Patterns[i].Pattern : Pattern;
        foreach (var tok in Tokenize(Pattern))
        {
            if (tok.Beat != "0")
            {
                int[] Lanes = ParseLanes(tok.Beat);
                list.Add(new ScheduledNote { Time = t, Lanes = Lanes, Speed = tok.Speed });
                totalNotes += Lanes.Length;
            }
            t += beatSec;
        }

        _maxScore = totalNotes * ScorePerfect;
        return list;
    }

    struct Token { public string Beat; public float Speed; }

    List<Token> Tokenize(string src)
    {
        var tokens   = new List<Token>();
        int i        = 0;
        float pend   = BaseSpeed;
        bool hasPend = false;

        while (i < src.Length)
        {
            char c = src[i];
            if (c == ' ') { i++; continue; }

            if (c == '(' && i + 1 < src.Length && src[i + 1] == 's')
            {
                int close = src.IndexOf(')', i);
                if (close < 0) { i++; continue; }
                string val = src.Substring(i + 2, close - i - 2);
                if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float s))
                {
                    pend = BaseSpeed * s;
                    hasPend = true;
                }
                i = close + 1;
                continue;
            }

            if (c == '[')
            {
                int close = src.IndexOf(']', i);
                if (close < 0) { i++; continue; }
                string content = src.Substring(i + 1, close - i - 1);
                float spd = hasPend ? pend : BaseSpeed;
                hasPend = false;
                foreach (string part in content.Split(' '))
                    if (part.Length > 0)
                        tokens.Add(new Token { Beat = part, Speed = spd });
                i = close + 1;
                continue;
            }

            if (char.IsDigit(c))
            {
                int start = i;
                while (i < src.Length && char.IsDigit(src[i])) i++;
                tokens.Add(new Token
                {
                    Beat  = src.Substring(start, i - start),
                    Speed = hasPend ? pend : BaseSpeed
                });
                hasPend = false;
                continue;
            }

            i++;
        }

        return tokens;
    }

    static int[] ParseLanes(string Beat)
    {
        var Lanes = new int[Beat.Length];
        for (int i = 0; i < Beat.Length; i++)
            Lanes[i] = Beat[i] - '0';
        return Lanes;
    }

    

    void OnDrawGizmos()
    {
        if (SpawnPoints == null || SpawnPoints.Length == 0) return;

        float worldHitY = transform.TransformPoint(new Vector3(0f, HitZoneY, 0f)).y;
        float scaleY    = transform.lossyScale.y;
        float scaleX    = transform.lossyScale.x;
        float perfectH  = PerfectWindow * scaleY;
        float goodH     = HitWindow     * scaleY;

        
        float minX = float.MaxValue, maxX = float.MinValue;
        for (int i = 0; i < SpawnPoints.Length && i < 4; i++)
        {
            if (SpawnPoints[i] == null) continue;
            float x = SpawnPoints[i].position.x;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
        }
        if (minX == float.MaxValue) return;

        float pad     = 20f * scaleX;
        float centerX = (minX + maxX) * 0.5f;
        float width   = (maxX - minX) + pad * 2f;

        
        Gizmos.color = new Color(1f, 1f, 0f, 0.15f);
        Gizmos.DrawCube(new Vector3(centerX, worldHitY, 0f), new Vector3(width, goodH * 2f, 0.01f));
        Gizmos.color = new Color(1f, 1f, 0f, 0.8f);
        Gizmos.DrawWireCube(new Vector3(centerX, worldHitY, 0f), new Vector3(width, goodH * 2f, 0.01f));

        
        Gizmos.color = new Color(0f, 1f, 0f, 0.25f);
        Gizmos.DrawCube(new Vector3(centerX, worldHitY, 0f), new Vector3(width, perfectH * 2f, 0.01f));
        Gizmos.color = new Color(0f, 1f, 0f, 0.9f);
        Gizmos.DrawWireCube(new Vector3(centerX, worldHitY, 0f), new Vector3(width, perfectH * 2f, 0.01f));

        
        Gizmos.color = Color.white;
        Gizmos.DrawLine(new Vector3(minX - pad, worldHitY, 0f), new Vector3(maxX + pad, worldHitY, 0f));
    }
}
