using System.Collections.Generic;
using UnityEngine;
using TMPro;

[System.Serializable]
public class DialogueLine
{
    public string SpeakerName;
    public Color SpeakerColor;
    [TextArea(2, 5)] public string Message;
}

public class DialogueManager : MonoBehaviour
{
    [SerializeField] private GameObject _dialoguePanel;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private KeyCode _continueKey = KeyCode.Space;
    [SerializeField] private bool _clickAnywhere = true;

    [Header("Диалог (заполни в Inspector)")]
    [SerializeField] private List<DialogueLine> _dialogueLines = new List<DialogueLine>();
    [SerializeField] private bool _playOnStart = true;

    public event System.Action OnDialogueEnd;

    private List<DialogueLine> _lines;
    private int _index;
    private System.Action _onComplete;

    void Start()
    {
        if (_playOnStart && _dialogueLines.Count > 0)
            StartDialogue(_dialogueLines);
    }

    public void StartDialogue(List<DialogueLine> dialogueLines, System.Action onComplete = null)
    {
        _lines = dialogueLines;
        _index = 0;
        _onComplete = onComplete;
        _dialoguePanel?.SetActive(true);
        ShowCurrent();
    }

    void Update()
    {
        if (_dialoguePanel == null || !_dialoguePanel.activeSelf) return;

        bool advance = Input.GetKeyDown(_continueKey)
                    || (_clickAnywhere && Input.GetMouseButtonDown(0));
        if (advance) Advance();
    }

    void ShowCurrent()
    {
        if (_lines == null || _index >= _lines.Count) { End(); return; }
        var line = _lines[_index];
        if (_nameText != null)
        {
            _nameText.text = line.SpeakerName;
            if(line.SpeakerColor != Color.clear)
                _nameText.color = line.SpeakerColor;
        }
        if (_messageText != null) _messageText.text = line.Message;
    }

    void Advance()
    {
        _index++;
        if (_index >= (_lines?.Count ?? 0))
            End();
        else
            ShowCurrent();
    }

    void End()
    {
        _dialoguePanel?.SetActive(false);
        _onComplete?.Invoke();
        OnDialogueEnd?.Invoke();
    }

    public void Skip() => End();
}
