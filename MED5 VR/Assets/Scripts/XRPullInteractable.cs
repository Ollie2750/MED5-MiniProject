using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace UnityEngine.XR.Interaction.Toolkit.Interactables
{
    public class XRPullInteractable : XRBaseInteractable
    {
        public event Action<float> PullActionReleased;
        public event Action<float> PullUpdated;
        public event Action PullStarted;
        public event Action PullEnded;

        [Header("Pull Settings")]
        [SerializeField] private Transform _startPoint;
        [SerializeField] private Transform _endPoint;
        [SerializeField] private GameObject _notchPoint;

        public float pullAmount { get; private set; } = 0.0f;

        private LineRenderer _lineRenderer;
        private IXRSelectInteractor _pullingInteractor;

        [Header("Sound stuff")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip BowShootClip;
        [SerializeField] private float shootVolume;

        protected override void Awake()
        {
            base.Awake();
            _lineRenderer = GetComponent<LineRenderer>();

            if (_lineRenderer == null)
                Debug.LogWarning($"{nameof(XRPullInteractable)} requires a LineRenderer.", this);

            if (_startPoint == null || _endPoint == null || _notchPoint == null)
                Debug.LogWarning($"{nameof(XRPullInteractable)} needs Start Point, End Point, and Notch Point assigned.", this);
        }

        public void SetPullInteractor(SelectEnterEventArgs args)
        {
            _pullingInteractor = args.interactorObject;
            PullStarted?.Invoke();
        }

        public void Release()
        {
            _audioSource.PlayOneShot(BowShootClip, shootVolume);

            PullActionReleased?.Invoke(pullAmount);
            PullEnded?.Invoke();

            _pullingInteractor = null;
            pullAmount = 0f;

            if (_notchPoint != null)
            {
                Vector3 localPosition = _notchPoint.transform.localPosition;
                _notchPoint.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            }

            UpdateStringAndNotch();
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);

            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic)
                return;

            if (!isSelected || _pullingInteractor == null)
                return;

            if (_startPoint == null || _endPoint == null)
                return;

            Transform attachTransform = _pullingInteractor.GetAttachTransform(this);
            if (attachTransform == null)
                return;

            Vector3 pullPosition = attachTransform.position;
            float previousPull = pullAmount;
            pullAmount = CalculatePull(pullPosition);

            if (previousPull != pullAmount)
            {
                _audioSource.Play(0);
                PullUpdated?.Invoke(pullAmount);
            } 
            else
            {
                _audioSource.Pause();
            }

            UpdateStringAndNotch();
            HandleHaptics();
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            SetPullInteractor(args);
            _audioSource.Play();
            _audioSource.Pause();
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            Release();
            _audioSource.Stop();
        }

        private float CalculatePull(Vector3 pullPosition)
        {
            Vector3 pullDirection = pullPosition - _startPoint.position;
            Vector3 targetDirection = _endPoint.position - _startPoint.position;
            float maxLength = targetDirection.magnitude;

            if (maxLength <= Mathf.Epsilon)
                return 0f;

            targetDirection.Normalize();
            float pullValue = Vector3.Dot(pullDirection, targetDirection) / maxLength;

            _audioSource.time = _audioSource.clip.length * Mathf.Clamp(pullValue, 0f, 1f);
            return Mathf.Clamp(pullValue, 0f, 1f);
        }

        private void UpdateStringAndNotch()
        {
            if (_startPoint == null || _endPoint == null || _notchPoint == null)
                return;

            Vector3 linePosition = Vector3.Lerp(
                _startPoint.localPosition,
                _endPoint.localPosition,
                pullAmount);

            _notchPoint.transform.localPosition = linePosition;

            if (_lineRenderer != null)
            {
                //_lineRenderer.SetPosition(0, _startPoint.localPosition);
                _lineRenderer.SetPosition(1, linePosition);
            }
        }

        private void HandleHaptics()
        {
            if (_pullingInteractor != null &&
                _pullingInteractor is XRBaseInputInteractor controllerInteractor)
            {
                controllerInteractor.SendHapticImpulse(pullAmount, 0.1f);
            }
        }
    }
}
