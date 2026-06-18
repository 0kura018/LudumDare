using TMPro;
using UnityEngine;
using UnityEngine.UI;



public class ZoneSelector : MonoBehaviour
{
    [Header("Start Button (для блокировки до выбора зоны)")]
    [SerializeField] private Button _startButton;

    [Header("Display")]
    [SerializeField] private TextMeshProUGUI _zoneNameText;

    private int[] _freeIndices;
    private int _currentSlot = -1;

    private void Start()
    {
        _freeIndices = GameManager.Instance.GetAllLocationIndices();
        _currentSlot = -1;
        Refresh();
    }

    public void PrevZone()
    {
        if (_freeIndices == null || _freeIndices.Length == 0) return;

        _currentSlot = _currentSlot <= 0
            ? _freeIndices.Length - 1
            : _currentSlot - 1;

        Refresh();
    }

    public void NextZone()
    {
        if (_freeIndices == null || _freeIndices.Length == 0) return;

        _currentSlot = _currentSlot < 0
            ? 0
            : (_currentSlot + 1) % _freeIndices.Length;

        Refresh();
    }

    public void StartRhythm()
    {
        if (_currentSlot < 0) return;

        if (GameManager.Instance.HasLivingTowers())
        {
            if (_zoneNameText != null)
                _zoneNameText.text = "Silence the enemy signal first";
            return;
        }

        GameManager.Instance.TryStartRhythmGame(_freeIndices[_currentSlot]);
    }

    public void ResetState()
    {
        _freeIndices = GameManager.Instance.GetAllLocationIndices();
        _currentSlot = -1;
        Refresh();
    }

    
    public void RefreshKeepSelection()
    {
        _freeIndices = GameManager.Instance.GetAllLocationIndices();
        Refresh();
    }

    private void Refresh()
    {
        bool selected = _currentSlot >= 0;

        if (_startButton != null)
            _startButton.interactable = selected;

        if (_zoneNameText != null)
        {
            _zoneNameText.text = selected
                ? GameManager.Instance.GetLocationName(_freeIndices[_currentSlot])
                : "";
        }

        if (_freeIndices != null)
            for (int i = 0; i < _freeIndices.Length; i++)
                GameManager.Instance.SetZoneIndicator(_freeIndices[i], selected && i == _currentSlot);
    }
}
