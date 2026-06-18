using UnityEngine;
using System.Collections;



public class Movable : MonoBehaviour
{
    [SerializeField] private float _dragDelay = 0.3f;

    private RectTransform _rect;
    private Vector2 _lastMousePos;
    private bool _isDragging;
    private bool _canDrag;
    private Canvas _canvas;

    void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();
    }

    void OnEnable()
    {
        _canDrag = false;
        _isDragging = false;
        StartCoroutine(EnableDragAfterDelay());
    }

    IEnumerator EnableDragAfterDelay()
    {
        yield return new WaitForSeconds(_dragDelay);
        _canDrag = true;
    }

    void Update()
    {
        if (_canvas == null || !_canDrag) return;
        Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

        
        if (Input.GetMouseButtonDown(0) && !_isDragging)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(_rect, Input.mousePosition, cam))
            {
                _isDragging = true;
                _lastMousePos = Input.mousePosition;
            }
        }

        
        if (Input.GetMouseButtonUp(0))
            _isDragging = false;

        
        if (_isDragging)
        {
            Vector2 mouseDelta = (Vector2)Input.mousePosition - _lastMousePos;
            _rect.anchoredPosition += mouseDelta / _canvas.rootCanvas.scaleFactor;
            _lastMousePos = Input.mousePosition;
        }
    }
}
