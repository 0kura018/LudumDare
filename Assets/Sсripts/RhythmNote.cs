using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RhythmNote : MonoBehaviour
{
    public static readonly List<RhythmNote> ActiveNotes = new List<RhythmNote>();
    public static event Action<int> OnNoteFellThrough;

    public int Lane { get; private set; }
    public float CanvasY => _rect.anchoredPosition.y;

    private float _speed;
    private float _missY;
    private bool _dying;
    private RectTransform _rect;
    private Image _img;

    public void Init(int lane, float speed, float hitZoneY, float missThreshold)
    {
        Lane = lane;
        _speed = speed;
        _missY = hitZoneY - missThreshold;
        ActiveNotes.Add(this);
    }

    void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _img = GetComponent<Image>();
    }

    void Update()
    {
        if (_dying) return;

        Vector2 pos = _rect.anchoredPosition;
        pos.y -= _speed * Time.deltaTime;
        _rect.anchoredPosition = pos;

        if (pos.y < _missY)
        {
            OnNoteFellThrough?.Invoke(Lane);
            ActiveNotes.Remove(this);
            _dying = true;
            StartCoroutine(FadeAndDestroy());
        }
    }

    private IEnumerator FadeAndDestroy()
    {
        Color c = _img != null ? _img.color : Color.white;
        float startAlpha = c.a;
        float elapsed = 0f;
        while (elapsed < 0.12f)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(startAlpha, 0f, elapsed / 0.12f);
            if (_img != null) _img.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        ActiveNotes.Remove(this);
    }
}
