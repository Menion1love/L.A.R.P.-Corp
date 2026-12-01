using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Project.LarpCore;
using Project.LinuxOS;

[RequireComponent(typeof(NavMeshAgent))]
public class Move : MonoBehaviour
{
    [SerializeField] private LayerMask groundLayer;

    private NavMeshAgent agent;
    private Animator animator;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsSleepingHash = Animator.StringToHash("IsSleeping");
    private Camera mainCamera;
    private readonly List<Renderer> _characterRenderers = new List<Renderer>();
    private bool _renderersCached;

    private bool _isSleeping;
    private Vector3 _preSleepPosition;
    private Quaternion _preSleepRotation;

    public bool IsSleeping => _isSleeping;

    private Action _pendingArrivalCallback;
    private Vector3 _pendingTargetPoint;
    private float _pendingArrivalDistance = 1.6f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>(true);
        mainCamera = Camera.main;
        CacheCharacterRenderers();
    }

    private void UpdateAnimation()
    {
        if (animator == null) return;
        if (_isSleeping)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetBool(IsSleepingHash, true);
            return;
        }
        float CurrentSpeed = (agent != null && agent.enabled) ? agent.velocity.magnitude : 0f;
        animator.SetFloat(SpeedHash, CurrentSpeed, 0.1f, Time.deltaTime);
    }

    private void CacheCharacterRenderers()
    {
        if (_renderersCached) return;
        _renderersCached = true;
        _characterRenderers.Clear();

        Renderer[] all = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Renderer r = all[i];
            if (r == null) continue;

            if (string.Equals(r.gameObject.name, "Capsule", StringComparison.OrdinalIgnoreCase))
            {
                r.enabled = false;
                continue;
            }

            if (r.enabled && r.gameObject.activeInHierarchy)
            {
                _characterRenderers.Add(r);
            }
        }
    }

    private void Update()
    {
        UpdateAnimation();

        if (_isSleeping)
            return;

        if (GameManager.Instance != null && (GameManager.Instance.IsModalOpen || GameManager.Instance.IsGameOver))
            return;

        if (PlayerStateController.Instance != null &&
            (PlayerStateController.Instance.IsAtComputer || PlayerStateController.Instance.IsFlying))
            return;

        if (_pendingArrivalCallback != null)
        {
            Vector2 flatDelta = new Vector2(
                transform.position.x - _pendingTargetPoint.x,
                transform.position.z - _pendingTargetPoint.z);

            bool arrived = flatDelta.magnitude <= _pendingArrivalDistance ||
                           (agent != null && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= _pendingArrivalDistance);

            if (arrived)
            {
                Action callback = _pendingArrivalCallback;
                _pendingArrivalCallback = null;
                StopMovement();
                callback?.Invoke();
                return;
            }
        }

        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            _pendingArrivalCallback = null;
            MoveToCursor();
        }
    }

    public void MoveToPoint(Vector3 worldPoint, Action onArrived = null, float arrivalDistance = 1.6f)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            onArrived?.Invoke();
            return;
        }

        Vector3 target = worldPoint;
        if (NavMesh.SamplePosition(worldPoint, out NavMeshHit navHit, 3.5f, NavMesh.AllAreas))
        {
            target = navHit.position;
        }

        _pendingTargetPoint = target;
        _pendingArrivalDistance = Mathf.Max(0.8f, arrivalDistance);
        _pendingArrivalCallback = onArrived;
        agent.isStopped = false;
        agent.SetDestination(target);
    }

    public void StopMovement()
    {
        _pendingArrivalCallback = null;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }
    }

    public void StartSleeping(Vector3 sleepWorldPosition, Quaternion sleepWorldRotation)
    {
        StopMovement();

        if (!_isSleeping)
        {
            _preSleepPosition = transform.position;
            _preSleepRotation = transform.rotation;
        }

        _isSleeping = true;

        if (agent != null && agent.enabled)
        {
            agent.enabled = false;
        }

        transform.SetPositionAndRotation(sleepWorldPosition, sleepWorldRotation);
        SetVisualsVisible(true);

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetBool(IsSleepingHash, true);
        }
    }

    public void WakeUpFromSleep()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);

        if (animator != null)
        {
            animator.SetBool(IsSleepingHash, false);
            animator.SetFloat(SpeedHash, 0f);
        }

        if (!_isSleeping)
            return;

        _isSleeping = false;

        Vector3 wakePos = _preSleepPosition;
        if (NavMesh.SamplePosition(wakePos, out NavMeshHit navHit, 4.0f, NavMesh.AllAreas))
        {
            wakePos = navHit.position;
        }

        transform.SetPositionAndRotation(wakePos, _preSleepRotation);

        if (agent != null)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh)
            {
                agent.Warp(wakePos);
                agent.ResetPath();
            }
        }
    }

    public void SetVisualsVisible(bool visible)
    {
        CacheCharacterRenderers();

        for (int i = 0; i < _characterRenderers.Count; i++)
        {
            Renderer r = _characterRenderers[i];
            if (r == null) continue;
            r.enabled = true;
            r.forceRenderingOff = !visible;
        }
    }

    private void MoveToCursor()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null || agent == null || !agent.isOnNavMesh)
            return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundLayer))
        {
            agent.isStopped = false;
            agent.SetDestination(hit.point);
        }
    }
}
