using TMPro;
using UnityEngine;
using System.Collections.Generic;

public class RadioController : MonoBehaviour
{
    [Range(87500f, 100000f)][SerializeField] private float _frequency = 87500f;

    [SerializeField] private float _pingFrequencyMin = 0.2f;
    [SerializeField] private float _pingFrequencyMax = 5f;
    [SerializeField] private float _scrollSensitivity = 2500f;
    [SerializeField] private float _mouseDragSensitivity = 500f;

    [SerializeField] private float _pingMaxDistanceMin = 7f;
    [SerializeField] private float _pingMaxDistanceMax = 22f;
    [SerializeField] private float _pingSpeedMin = 0.3f;
    [SerializeField] private float _pingSpeedMax = 1.2f;

    [Header("Frequency Dials")]
    [SerializeField] private Transform[] _dialTransforms;
    [SerializeField] private RectTransform[] _dialRects;
    [SerializeField] private TextMeshProUGUI[] _frequencyTexts;
    [SerializeField] private float _dialMinAngle = -135f;
    [SerializeField] private float _dialMaxAngle = 135f;

    [Header("Volume Knobs")]
    [SerializeField] private Transform[] _volumeKnobTransforms;
    [SerializeField] private RectTransform[] _volumeKnobRects;
    [SerializeField] private float _volumeKnobDragSensitivity = 1f;
    [SerializeField] private float _volumeKnobMinAngle = -135f;
    [SerializeField] private float _volumeKnobMaxAngle = 135f;

    [Header("Radio Audio")]
    [SerializeField] private AudioClip _staticClip;
    [SerializeField][Range(0f, 1f)] private float _melodyChance = 0.75f;

    [System.Serializable]
    private class BandConfig { public AudioClip MelodyClip; }
    [SerializeField] private BandConfig[] _bands = new BandConfig[5];

    private const float FullHalf = 100f;
    private const float FadeHalf = 200f;
    private static readonly float[] _bandStarts = { 87500f, 90000f, 92500f, 95000f, 97500f };
    private const float BandWidth = 2500f;

    public float PingFrequency { get; private set; }
    public float PingMaxDistance { get; private set; }

    private struct Station { public float CenterFreq; public AudioSource Source; }
    private Station[] _stations;
    private AudioSource _staticSource;
    [SerializeField] [Range(0f, 1f)] private float _masterVolume = 0.3f;
    [SerializeField] private Camera _uiCamera;

    private bool _draggingDial;
    private bool _draggingVolume;

    private void Awake()
    {
        _staticSource = gameObject.AddComponent<AudioSource>();
        _staticSource.clip = _staticClip;
        _staticSource.loop = true;
        _staticSource.volume = 1f;
        _staticSource.Play();

        _stations = new Station[0];
        AudioListener.volume = _masterVolume;
        UpdateValues();
        UpdateVolumeKnobs();
    }

    public void SetActiveBands(int[] activeIndices)
    {
        if (_stations != null)
            foreach (var s in _stations)
                if (s.Source != null) Destroy(s.Source);

        var active = new List<Station>();
        foreach (int idx in activeIndices)
        {
            if (idx < 0 || idx >= _bands.Length) continue;
            if (_bands[idx].MelodyClip == null) continue;

            var src = gameObject.AddComponent<AudioSource>();
            src.clip = _bands[idx].MelodyClip;
            src.loop = true;
            src.volume = 0f;
            src.Play();
            active.Add(new Station { CenterFreq = _bandStarts[idx] + BandWidth * 0.5f, Source = src });
        }
        _stations = active.ToArray();
    }

    private void Update()
    {
        HandleFrequencyInput();
        HandleVolumeInput();

        string freqStr = (_frequency / 1000).ToString("F1") + " MHz";
        if (_frequencyTexts != null)
            foreach (var t in _frequencyTexts)
                if (t != null) t.text = freqStr;

        UpdateVolumes();
    }

    private void HandleFrequencyInput()
    {
        bool hovering = IsMouseOverAny(_dialRects);

        if (Input.GetMouseButtonDown(0) && hovering) _draggingDial = true;
        if (Input.GetMouseButtonUp(0)) _draggingDial = false;

        float delta = 0f;
        if (hovering) delta += Input.GetAxis("Mouse ScrollWheel") * _scrollSensitivity;
        if (_draggingDial) delta += Input.GetAxis("Mouse Y") * _mouseDragSensitivity;

        if (delta != 0f)
        {
            _frequency = Mathf.Clamp(_frequency + delta, 87500f, 100000f);
            UpdateValues();
        }
    }

    private void HandleVolumeInput()
    {
        bool hovering = IsMouseOverAny(_volumeKnobRects);

        if (Input.GetMouseButtonDown(0) && hovering) _draggingVolume = true;
        if (Input.GetMouseButtonUp(0)) _draggingVolume = false;

        if (!_draggingVolume) return;

        float delta = Input.GetAxis("Mouse Y") * _volumeKnobDragSensitivity;
        if (delta == 0f) return;

        _masterVolume = Mathf.Clamp01(_masterVolume + delta);
        AudioListener.volume = _masterVolume;
        UpdateVolumeKnobs();
    }

    public void DisableBand(int bandIndex)
    {
        if (_stations == null) return;
        float target = _bandStarts[bandIndex] + BandWidth * 0.5f;
        var remaining = new System.Collections.Generic.List<Station>();
        foreach (var s in _stations)
        {
            if (Mathf.Approximately(s.CenterFreq, target))
            { if (s.Source != null) Destroy(s.Source); }
            else
                remaining.Add(s);
        }
        _stations = remaining.ToArray();
    }

    public float GetStationPingFrequency(int bandIndex)
    {
        if (_stations != null)
        {
            float target = _bandStarts[bandIndex] + BandWidth * 0.5f;
            foreach (var s in _stations)
                if (Mathf.Approximately(s.CenterFreq, target))
                {
                    float t = Mathf.InverseLerp(87500f, 100000f, s.CenterFreq);
                    return Mathf.Lerp(_pingFrequencyMax, _pingFrequencyMin, t);
                }
        }
        float tf = Mathf.InverseLerp(87500f, 100000f, _bandStarts[bandIndex] + BandWidth * 0.5f);
        return Mathf.Lerp(_pingFrequencyMax, _pingFrequencyMin, tf);
    }

    public (float maxDistance, float speed) GetPingParams(float pingFreq)
    {
        float t = Mathf.InverseLerp(_pingFrequencyMax, _pingFrequencyMin, pingFreq);
        return (Mathf.Lerp(_pingMaxDistanceMax, _pingMaxDistanceMin, t),
                Mathf.Lerp(_pingSpeedMax, _pingSpeedMin, t));
    }

    private void UpdateValues()
    {
        float t = Mathf.InverseLerp(87500f, 100000f, _frequency);
        PingFrequency = Mathf.Lerp(_pingFrequencyMax, _pingFrequencyMin, t);
        PingMaxDistance = Mathf.Lerp(_pingMaxDistanceMax, _pingMaxDistanceMin, t);

        float angle = Mathf.Lerp(_dialMinAngle, _dialMaxAngle, t);
        if (_dialTransforms != null)
            foreach (var dial in _dialTransforms)
                if (dial != null) dial.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void UpdateVolumeKnobs()
    {
        float angle = Mathf.Lerp(_volumeKnobMinAngle, _volumeKnobMaxAngle, _masterVolume);
        if (_volumeKnobTransforms != null)
            foreach (var knob in _volumeKnobTransforms)
                if (knob != null) knob.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void UpdateVolumes()
    {
        float maxMelodyVol = 0f;
        foreach (var s in _stations)
        {
            float dist = Mathf.Abs(_frequency - s.CenterFreq);
            float vol;
            if (dist <= FullHalf)
                vol = 1f;
            else if (dist < FadeHalf)
            {
                float ft = (dist - FullHalf) / (FadeHalf - FullHalf);
                vol = 1f - Mathf.SmoothStep(0f, 1f, ft);
            }
            else
                vol = 0f;

            s.Source.volume = vol;
            if (vol > maxMelodyVol) maxMelodyVol = vol;
        }
        _staticSource.volume = 1f - maxMelodyVol;
    }

    
    private bool IsMouseOverAny(RectTransform[] rects)
    {
        if (rects == null) return false;
        foreach (var rect in rects)
            if (rect != null && rect.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, _uiCamera))
                return true;
        return false;
    }
}
