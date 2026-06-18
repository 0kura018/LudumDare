using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Unity.VisualScripting;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [System.Serializable]
    public class LocationData
    {
        public string LocationName;
        public EnemyTower Tower;
        public GameObject ZoneIndicator;
        public Transform SpawnPoint;
    }

    
    [SerializeField] private LocationData[] _locations = new LocationData[5];
    [SerializeField] private RithmGame _rhythmGame;
    [SerializeField] private RadioController _radioController;
    [SerializeField] private HumanoidSpawner _humanoidSpawner;
    [SerializeField] private TextMeshProUGUI _victoryText;
    [SerializeField] private TextMeshProUGUI _dayTextUi;
    [SerializeField] private GameObject _defeatScreen;
    [SerializeField] private GameObject _restartScreen;
    [SerializeField] private TextMeshProUGUI _defeatText;
    public string DayText = "1";
    [Range(1, 3)] public int MinThreats = 1;
    [Range(1, 3)] public int MaxThreats = 3;
    [SerializeField] private int _totalRounds = 3;
    public bool MatchFrequencyToRadio;

    [Header("Босс")]
    [SerializeField] private DialogueManager _bossVictoryDialogue;
    [SerializeField] private List<DialogueLine> _bossVictoryLines = new List<DialogueLine>();
    [SerializeField] private Button _bossVictoryScreen;

    private int _livingTowers;
    private bool _rhythmPassed;
    private bool _rhythmRunning;
    private int _completedRounds;
    private int _selectedLocationIndex = -1;
    private readonly List<int> _freeLocationIndices = new List<int>();
    private bool _bossMode;

    void Awake()
    {
        Instance = this;
        _bossMode = FindObjectOfType<BossController>() != null;

        if (_rhythmGame != null)
            _rhythmGame.gameObject.SetActive(false);

        CreateUIIfNeeded();
    }

    void Start()
    {
        SelectThreats();
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.R) && Input.GetKey(KeyCode.LeftControl) && Input.GetKey(KeyCode.LeftShift))
            ResetGame();
        if(Input.GetKey(KeyCode.Alpha1) && Input.GetKey(KeyCode.Alpha2) && Input.GetKey(KeyCode.Alpha8) && Input.GetKey(KeyCode.LeftControl))
            if(_bossMode)
                OnBossWin();
            else
                OnWin();
    }
    void CreateUIIfNeeded()
    {
        if (_defeatScreen != null) _defeatScreen.SetActive(false);
    }

    void SelectThreats()
    {
        
        int count = _bossMode ? _locations.Length : Mathf.Clamp(int.Parse(DayText), 1, _locations.Length);

        
        var shuffled = new List<int>();
        for (int i = 0; i < _locations.Length; i++) shuffled.Add(i);
        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = shuffled[i]; shuffled[i] = shuffled[j]; shuffled[j] = tmp;
        }

        _livingTowers = count;
        _freeLocationIndices.Clear();
        var threatBands = new List<int>();

        for (int i = 0; i < shuffled.Count; i++)
        {
            int locationIndex = shuffled[i];
            bool isThreat = i < count;
            LocationData loc = _locations[locationIndex];

            if (loc.Tower != null)
                loc.Tower.gameObject.SetActive(isThreat);
            if (loc.ZoneIndicator != null)
            {
                loc.ZoneIndicator.SetActive(false);
                SetZoneIndicatorColor(locationIndex, Color.white);
            }

            if (isThreat)
                threatBands.Add(locationIndex);
            else
                _freeLocationIndices.Add(locationIndex);

            Debug.Log($"[GameManager] Локация {loc.LocationName} (индекс {locationIndex}): {(isThreat ? "УГРОЗА" : "свободна")}");
        }

        _radioController?.SetActiveBands(threatBands.ToArray());
        SpawnWanderingHumanoids();

        if (MatchFrequencyToRadio && _radioController != null)
            foreach (int locationIndex in threatBands)
            {
                LocationData loc = _locations[locationIndex];
                if (loc.Tower != null)
                    loc.Tower.PingFrequency = _radioController.GetStationPingFrequency(locationIndex);
            }
    }

    

    public bool HasLivingTowers() => _livingTowers > 0;

    public int[] GetFreeLocationIndices() => _freeLocationIndices.ToArray();

    public int[] GetAllLocationIndices()
    {
        var all = new int[_locations.Length];
        for (int i = 0; i < _locations.Length; i++) all[i] = i;
        return all;
    }

    public string GetLocationName(int locationIndex)
    {
        if (locationIndex < 0 || locationIndex >= _locations.Length) return "";
        return _locations[locationIndex].LocationName;
    }

    public void SetZoneIndicator(int locationIndex, bool active)
    {
        if (locationIndex < 0 || locationIndex >= _locations.Length) return;
        var indicator = _locations[locationIndex].ZoneIndicator;
        if (indicator != null)
            indicator.SetActive(active);
    }

    

    
    public void TryStartRhythmGame(int locationIndex)
    {
        if (_bossMode) return; 
        if (_rhythmRunning || _rhythmGame == null) return;
        if (_livingTowers > 0) return;

        if (!_freeLocationIndices.Contains(locationIndex))
        {
            OnLose();
            return;
        }

        _selectedLocationIndex = locationIndex;
        _rhythmPassed = false;
        _rhythmRunning = true;
        _rhythmGame.OnCompleted += HandleRhythmComplete;
        _rhythmGame.gameObject.SetActive(true);
    }

    void HandleRhythmComplete(int score, int maxScore)
    {
        _rhythmGame.OnCompleted -= HandleRhythmComplete;
        _rhythmPassed = score * 2 >= maxScore;
        

        Debug.Log($"[GameManager] Ритм-игра: {score}/{maxScore} — {(_rhythmPassed ? "ПРОЙДЕНА" : "провалена")}");

        if (!_rhythmPassed)
        {
            
            OnLose();
        }
        else
        {
            _rhythmRunning = false;
            RunHumanoidsToTarget();
            CheckWin();
        }
    }

    public void NotifyTowerDead(EnemyTower Tower)
    {
        _livingTowers--;
        Debug.Log($"[GameManager] Башня уничтожена. Осталось: {_livingTowers}");

        for (int i = 0; i < _locations.Length; i++)
        {
            if (_locations[i].Tower == Tower)
            {
                _radioController?.DisableBand(i);
                SetZoneIndicatorColor(i, Color.red);
                break;
            }
        }

        CheckWin();
    }

    void SetZoneIndicatorColor(int locationIndex, Color color)
    {
        if (locationIndex < 0 || locationIndex >= _locations.Length) return;
        var indicator = _locations[locationIndex].ZoneIndicator;
        if (indicator == null) return;
        var sr = indicator.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = color;
        var img = indicator.GetComponent<Image>();
        if (img != null) img.color = color;
    }

    void SpawnWanderingHumanoids()
    {
        if (_humanoidSpawner == null) return;
        var spawnPoints = new Transform[_locations.Length];
        var isThreat = new bool[_locations.Length];
        for (int i = 0; i < _locations.Length; i++)
        {
            spawnPoints[i] = _locations[i].SpawnPoint;
            isThreat[i] = !_freeLocationIndices.Contains(i);
        }
        _humanoidSpawner.SpawnWandering(spawnPoints, isThreat);
    }

    void RunHumanoidsToTarget()
    {
        if (_humanoidSpawner == null || _selectedLocationIndex < 0) return;
        var target = _locations[_selectedLocationIndex].SpawnPoint;
        _humanoidSpawner.StartWaves(target);
    }

    void CheckWin()
    {
        if (_bossMode)
        {
            if (_livingTowers <= 0)
            {
                _bossVictoryScreen.onClick.Invoke();
                OnBossWin();
            }
        }
        else
        {
            if (_livingTowers <= 0 && _rhythmPassed)
                OnWin();
        }
    }

    void OnBossWin()
    {
        if (_bossVictoryDialogue != null && _bossVictoryLines.Count > 0)
            _bossVictoryDialogue.StartDialogue(_bossVictoryLines, () => Application.Quit());
        else
            Application.Quit();
    }

    void OnWin()
    {
        _completedRounds++;
        Debug.Log($"[GameManager] ПОБЕДА! Раунд {_completedRounds}/{_totalRounds}");
        _victoryText.text = "WIN WIN";
        _victoryText.gameObject.SetActive(true);
        Invoke("CloseRithm", 4f);
    }

    void CloseRithm()
    {
        if (_rhythmGame != null) _rhythmGame.gameObject.SetActive(false);

        if (_completedRounds >= _totalRounds)
        {
            SceneManager.LoadScene("BOSS");
            return;
        }

        DayText = (_completedRounds + 1).ToString();
        _dayTextUi.text = "DAY " + DayText;
        if (_completedRounds < _totalRounds)
            _restartScreen.SetActive(true);
        Invoke("ResetGame", 2.5f);
    }

    public void ResetGame()
    {
        
        if (_victoryText != null) _victoryText.gameObject.SetActive(false);

        _rhythmPassed = false;
        _rhythmRunning = false;
        
        
        if (_rhythmGame != null) _rhythmGame.ResetState();
        FindObjectOfType<ZoneSelector>()?.ResetState();
        FindObjectOfType<EchoZoneController>()?.Spawn();

        SelectThreats();
    }
    void OnLose()
    {
        Debug.Log("[GameManager] ПОРАЖЕНИЕ!");
        if (_defeatScreen != null)
        {
            _defeatScreen.SetActive(true);
            if (_defeatText != null)
                _defeatText.text = "LOSE";
        }
        Invoke("RetryAfterLoss", 2.5f);
    }

    void RetryAfterLoss()
    {
        _rhythmGame.gameObject.SetActive(false);
        if (_defeatScreen != null) _defeatScreen.SetActive(false);
        _rhythmPassed = false;
        _rhythmRunning = false;
        if (_rhythmGame != null) _rhythmGame.ResetState();
        FindObjectOfType<ZoneSelector>()?.RefreshKeepSelection();
    }
}
