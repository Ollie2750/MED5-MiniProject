using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ArrowLauncher : MonoBehaviour
{
    [Header("Launch Settings")]
    [SerializeField] private float _speed = 10f;

    [Header("Visual Effects")]
    [SerializeField] private GameObject _trailSystem;

    private Rigidbody _rigidBody;
    private bool _inAir = false;
    private XRPullInteractable _pullInteractable;

    private void Awake()
    {
        InitializeComponents();
        SetPhysics(false);
    }

    private void InitializeComponents()
    {
        _rigidBody = GetComponent<Rigidbody>();

        if (_rigidBody == null)
            Debug.LogError($"Rigidbody component not found on Arrow {gameObject.name}", this);
    }

    public void Initialize(XRPullInteractable pullInteractable)
    {
        if (_pullInteractable != null)
            _pullInteractable.PullActionReleased -= Release;

        _pullInteractable = pullInteractable;

        if (_pullInteractable != null)
            _pullInteractable.PullActionReleased += Release;
    }

    private void OnDestroy()
    {
        if (_pullInteractable != null)
            _pullInteractable.PullActionReleased -= Release;
    }

    private void Release(float value)
    {
        if (_pullInteractable != null)
            _pullInteractable.PullActionReleased -= Release;

        transform.SetParent(null);
        _inAir = true;
        SetPhysics(true);

        if (_rigidBody == null)
        {
            Debug.LogError("Cannot launch arrow: Rigidbody is missing.", this);
            return;
        }

        Vector3 force = transform.forward * value * _speed;
        _rigidBody.AddForce(force, ForceMode.Impulse);
        StartCoroutine(RotateWithVelocity());

        if (_trailSystem != null)
            _trailSystem.SetActive(true);
    }

    private IEnumerator RotateWithVelocity()
    {
        yield return new WaitForFixedUpdate();

        while (_inAir)
        {
            if (_rigidBody != null && _rigidBody.linearVelocity.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(
                    _rigidBody.linearVelocity,
                    transform.up);
            }

            yield return null;
        }
    }

    public void StopFlight()
    {
        _inAir = false;
        SetPhysics(false);

        if (_trailSystem != null)
            _trailSystem.SetActive(false);
    }

    private void SetPhysics(bool enabled)
    {
        if (_rigidBody == null)
            return;

        _rigidBody.isKinematic = !enabled;
        _rigidBody.useGravity = enabled;
    }
}
