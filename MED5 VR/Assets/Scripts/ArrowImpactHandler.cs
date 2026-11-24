using System.Collections;
using UnityEngine;

public class ArrowImpactHandler : MonoBehaviour
{
    [Header("Impact Settings")]
    [SerializeField] private bool _explodeOnImpact = false;
    [SerializeField] private float _stickDuration = 3f;
    [SerializeField] private float _minEmbedDepth = 0.05f;
    [SerializeField] private float _maxEmbedDepth = 0.15f;
    [SerializeField] private LayerMask _ignoreLayers;
    [SerializeField] private Transform _tip;

    [Header("Visual Effects")]
    [SerializeField] private GameObject _impactGameObject;
    [SerializeField] private MeshRenderer _arrowMeshRenderer;

    private ArrowLauncher _arrowLauncher;
    private Rigidbody _rigidBody;
    private bool _hasHit = false;

    private void Awake()
    {
        _arrowLauncher = GetComponent<ArrowLauncher>();
        _rigidBody = GetComponent<Rigidbody>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_hasHit || ((_ignoreLayers.value & (1 << collision.gameObject.layer)) != 0))
            return;

        _hasHit = true;

        if (_arrowLauncher != null)
            _arrowLauncher.StopFlight();

        if (_explodeOnImpact)
        {
            HandleExplosion();
        }
        else
        {
            HandleStick(collision);
        }
    }

    private void HandleExplosion()
    {
        Debug.Log("Explosion Called");

        if (_arrowMeshRenderer != null)
            _arrowMeshRenderer.enabled = false;

        if (_impactGameObject != null)
            Instantiate(_impactGameObject, transform.position, Quaternion.identity);

        //Destroy(gameObject);  
    }

    private void HandleStick(Collision collision)
    {
        Vector3 arrowDirection = transform.forward;
        Vector3 arrowUp = transform.up;
        ContactPoint contact = collision.GetContact(0);

        float randomDepth = Random.Range(_minEmbedDepth, _maxEmbedDepth);
        Quaternion finalRotation = Quaternion.LookRotation(arrowDirection, arrowUp);
        Vector3 centerOffset = _tip != null ? _tip.localPosition : Vector3.zero;
        Vector3 finalPosition = contact.point - (finalRotation * centerOffset)
                                + contact.normal * -randomDepth;

        transform.SetPositionAndRotation(finalPosition, finalRotation);

        CreateStabJoint(collision, randomDepth);

        transform.SetParent(collision.transform, true);
        StartCoroutine(DespawnAfterDelay());
    }

    public ConfigurableJoint CreateStabJoint(Collision collision, float randomDepth)
    {
        ConfigurableJoint joint = gameObject.AddComponent<ConfigurableJoint>();
        joint.connectedBody = collision.rigidbody;
        joint.xMotion = ConfigurableJointMotion.Limited;
        joint.yMotion = ConfigurableJointMotion.Locked;
        joint.zMotion = ConfigurableJointMotion.Locked;

        SoftJointLimit limit = joint.linearLimit;
        limit.limit = randomDepth;
        joint.linearLimit = limit;

        return joint;
    }

    private IEnumerator DespawnAfterDelay()
    {
        yield return new WaitForSeconds(_stickDuration);
        Destroy(gameObject);
    }
}
