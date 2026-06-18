using System;
using UnityEngine;
using System.Collections;
using UnityEngine.Serialization;

public class EchoLocationCircle : MonoBehaviour
{
    [SerializeField] public float PingMaxDistance = 10f;
    [SerializeField] public float PingSpeed = 1f;
    [SerializeField] public float PingFrequency = 2f;
    

    private float _baseRadius = 1f;
    private SpriteRenderer _sr;
    private SpriteMask _mask;

    private float _timer = 0;
    void Start()
    {
        GetComponent<AudioSource>().volume = Math.Min(0.65f, Math.Max(0.25f, (1 * PingFrequency)));
        _baseRadius = gameObject.transform.localScale.x;
        _sr = GetComponentInChildren<SpriteRenderer>();
        _mask = GetComponent<SpriteMask>();
        StartCoroutine(PingMe());
    }


    private IEnumerator PingMe()
    {
        while(true)
        {
            float offset = _baseRadius * 0.1f * PingSpeed;
            yield return new WaitForFixedUpdate();
            if (gameObject.transform.localScale.x <= _baseRadius * PingMaxDistance)
            {
                gameObject.transform.localScale = new Vector3(gameObject.transform.localScale.x + offset,
                    gameObject.transform.localScale.x + offset, gameObject.transform.localScale.x + offset);
            }
            else
            {
                StartCoroutine(FadeAndDestroy());
                yield break;
            }
        }
    }

    private IEnumerator FadeAndDestroy()
    {
        Color c = _sr.color;
        float startAlpha = c.a;
        float startCutoff = _mask != null ? _mask.alphaCutoff : 0f;
        float elapsed = 0f;
        while (elapsed < 0.2f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / 0.2f);
            c.a = Mathf.Lerp(startAlpha, 0f, t);
            _sr.color = c;
            if (_mask != null)
                _mask.alphaCutoff = Mathf.Lerp(startCutoff, 1f, t);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerPing"))
        {
            if (gameObject.CompareTag("DoorPing"))
            {
                if (other.GetComponent<EchoLocationCircle>().PingFrequency >= PingFrequency - 0.75f
                    && other.GetComponent<EchoLocationCircle>().PingFrequency <= PingFrequency + 0.75f)
                {
                    StartCoroutine(FadeAndDestroy());
                }
            }
        }
    }
}

enum Type
{
    ENEMY,
    PLAYER,
    DOOR,
    MUSIC
}