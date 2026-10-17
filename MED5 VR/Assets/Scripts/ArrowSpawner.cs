using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ArrowSpawner : MonoBehaviour
{
    [SerializeField] private GameObject _arrowPrefab;
    [SerializeField] private GameObject _notchPoint;
    [SerializeField] private float _spawnDelay = 1f;

    private XRGrabInteractable _bow;
    private XRPullInteractable _pullInteractable;
    private bool _arrowNotched = false;
    private GameObject _currentArrow = null;

    private void Start()
    {
        _bow = GetComponent<XRGrabInteractable>();
        _pullInteractable = GetComponentInChildren<XRPullInteractable>();

        if (_pullInteractable != null)
            _pullInteractable.PullActionReleased += NotchEmpty;
    }

    private void OnDestroy()
    {
        if (_pullInteractable != null)
            _pullInteractable.PullActionReleased -= NotchEmpty;
    }

    private void Update()
    {
        if (_bow != null && _bow.isSelected && !_arrowNotched)
        {
            _arrowNotched = true;
            StartCoroutine(DelayedSpawn());
        }

        if (_bow != null && !_bow.isSelected && _currentArrow != null)
        {
            Destroy(_currentArrow);
            NotchEmpty(1f);
        }
    }

    private void NotchEmpty(float value)
    {
        _arrowNotched = false;
        _currentArrow = null;
    }

    private IEnumerator DelayedSpawn()
    {
        yield return new WaitForSeconds(_spawnDelay);

        // The bow may have been released while the delay was running.
        if (_bow == null || !_bow.isSelected || _arrowPrefab == null || _notchPoint == null)
        {
            NotchEmpty(0f);
            yield break;
        }

        _currentArrow = Instantiate(_arrowPrefab, _notchPoint.transform);

        ArrowLauncher launcher = _currentArrow.GetComponent<ArrowLauncher>();
        if (launcher != null && _pullInteractable != null)
            launcher.Initialize(_pullInteractable);
    }
}
