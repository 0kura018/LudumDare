using System.Collections.Generic;
using UnityEngine;

public class EchoZoneController : MonoBehaviour
{
    [SerializeField] private GameObject _transition;
    [SerializeField] private Transform _spawmPosition;
    [SerializeField] private PlayerController _playerController;

    private List<EchoLocationCircle> _echoLocationCircles = new List<EchoLocationCircle>();

    public void AddEchoLocationCircle(EchoLocationCircle circle)
    {
        _echoLocationCircles.Add(circle);
    }
    public void Die()
    {
        _transition.SetActive(true);
        _playerController.enabled = false;
        Invoke("Spawn", 1.75f);
    }

    public void Spawn()
    {
        _playerController.transform.position = _spawmPosition.position;
        _playerController.enabled = true;

        

        for (int i = 0; i < _echoLocationCircles.Count; i++)
        {
            if(_echoLocationCircles[i] == null)
            {
                continue;
            }
            Destroy(_echoLocationCircles[i].gameObject);
        }
        for (int i = 0; i < _echoLocationCircles.Count; i++)
        {
            if(_echoLocationCircles[i] == null)
            {
                _echoLocationCircles.RemoveAt(i);
                i--;
            }
        }
    }
}
