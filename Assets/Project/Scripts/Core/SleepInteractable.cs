using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Project.LinuxOS;

namespace Project.LarpCore
{
    public class SleepInteractable : MonoBehaviour
    {
        [SerializeField] private float _interactDistance = 3.2f;
        [SerializeField] private float _approachPadding = 0.85f;
        [SerializeField] private float _mattressHeightRatio = 0.58f;
        [SerializeField] private Vector3 _sleepPositionOffset = Vector3.zero;
        [SerializeField] private float _sleepYawOffset = 0f;
        [SerializeField] private float _sleepPreviewDuration = 2.2f;

        public static SleepInteractable ActiveInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveInstance = null;

        public bool IsHovered { get; private set; }
        public bool IsPlayerNear { get; private set; }
        public bool IsSleepingSequenceActive => _isSleepSequenceRunning;

        private Collider[] _colliders;
        private Renderer[] _renderers;
        private Move _playerMove;
        private Vector3 _centerPoint;
        private Bounds _worldBounds;
        private bool _hasBounds;
        private bool _isSleepSequenceRunning;
        private Coroutine _sleepCoroutine;

        private void Awake()
        {
            ActiveInstance = this;
            CacheGeometry();
        }

        private void OnEnable()
        {
            SubscribeToGameManager();
        }

        private void Start()
        {
            _playerMove = FindAnyObjectByType<Move>();
            CacheGeometry();
            SubscribeToGameManager();
        }

        private void OnDisable()
        {
            UnsubscribeFromGameManager();
        }

        private void OnDestroy()
        {
            UnsubscribeFromGameManager();
            if (ActiveInstance == this)
                ActiveInstance = null;
        }

        private void SubscribeToGameManager()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnNextDayStarted -= HandleWakeUp;
                GameManager.Instance.OnNextDayStarted += HandleWakeUp;
            }
        }

        private void UnsubscribeFromGameManager()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnNextDayStarted -= HandleWakeUp;
            }
        }

        private void CacheGeometry()
        {
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();

            if (_renderers != null && _renderers.Length > 0)
            {
                Bounds combined = _renderers[0].bounds;
                for (int i = 1; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                        combined.Encapsulate(_renderers[i].bounds);
                }
                _worldBounds = combined;
                _centerPoint = combined.center;
                _hasBounds = true;
            }
            else if (_colliders != null && _colliders.Length > 0)
            {
                Bounds combined = _colliders[0].bounds;
                for (int i = 1; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null)
                        combined.Encapsulate(_colliders[i].bounds);
                }
                _worldBounds = combined;
                _centerPoint = combined.center;
                _hasBounds = true;
            }
            else
            {
                _worldBounds = new Bounds(transform.position + Vector3.up * 0.45f, new Vector3(2.2f, 0.9f, 1.4f));
                _centerPoint = _worldBounds.center;
                _hasBounds = false;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsModalOpen || GameManager.Instance.IsGameOver ||
                _isSleepSequenceRunning ||
                (RouterPlacementController.Instance != null && RouterPlacementController.Instance.IsPlacing))
            {
                IsHovered = false;
                IsPlayerNear = false;
                return;
            }

            if (PlayerStateController.Instance != null &&
                (PlayerStateController.Instance.IsAtComputer || PlayerStateController.Instance.IsFlying))
            {
                IsHovered = false;
                IsPlayerNear = false;
                return;
            }

            if (_playerMove == null)
                _playerMove = FindAnyObjectByType<Move>();

            if (_playerMove != null && _playerMove.IsSleeping)
            {
                IsHovered = false;
                IsPlayerNear = false;
                return;
            }

            if (!_hasBounds)
                CacheGeometry();

            if (_playerMove != null)
            {
                Vector3 playerPos = _playerMove.transform.position;
                Vector2 flatDelta = new Vector2(playerPos.x - _centerPoint.x, playerPos.z - _centerPoint.z);
                IsPlayerNear = flatDelta.magnitude <= _interactDistance;
            }

            if (IsPlayerNear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                TriggerSleep();
                return;
            }

            if (Mouse.current == null || Camera.main == null)
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                IsHovered = false;
                return;
            }

            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            bool hitSelf = false;

            if (_colliders != null && _colliders.Length > 0)
            {
                if (Physics.Raycast(ray, out RaycastHit hit, 100f))
                {
                    for (int i = 0; i < _colliders.Length; i++)
                    {
                        if (_colliders[i] == hit.collider)
                        {
                            hitSelf = true;
                            break;
                        }
                    }
                }
            }
            else if (_hasBounds)
            {
                if (_worldBounds.IntersectRay(ray, out float dist) && dist >= 0f && dist <= 100f)
                {
                    hitSelf = true;
                }
            }

            IsHovered = hitSelf;

            if (hitSelf && Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (_playerMove != null && !IsPlayerNear)
                {
                    Vector3 targetPos = GetApproachWorldPoint();
                    _playerMove.MoveToPoint(targetPos, TriggerSleep, 1.8f);
                    GameManager.Instance.PostToast("Идём к кровати, чтобы лечь спать...");
                }
                else
                {
                    TriggerSleep();
                }
            }
        }

        private Vector3 GetApproachWorldPoint()
        {
            // Pick a point on the open room-interior side of the bed (toward Room 3 center).
            Vector3 roomCenter = new Vector3(15.0f, 0f, 5.0f);
            Vector3 toRoom = roomCenter - new Vector3(_centerPoint.x, 0f, _centerPoint.z);
            if (toRoom.sqrMagnitude < 0.01f)
                toRoom = Vector3.back;
            toRoom.Normalize();

            float halfExtent = Mathf.Max(_worldBounds.extents.x, _worldBounds.extents.z);
            return new Vector3(_centerPoint.x, 0f, _centerPoint.z) + toRoom * (halfExtent * 0.7f + _approachPadding);
        }

        private void ComputeSleepPose(out Vector3 sleepPos, out Quaternion sleepRot)
        {
            CacheGeometry();

            float mattressY = Mathf.Lerp(_worldBounds.min.y, _worldBounds.max.y, _mattressHeightRatio);
            sleepPos = new Vector3(_worldBounds.center.x, mattressY, _worldBounds.center.z) + _sleepPositionOffset;

            // Align character horizontally along the longest side of the bed.
            float baseYaw = _worldBounds.size.x >= _worldBounds.size.z ? 0f : 90f;
            sleepRot = Quaternion.Euler(0f, baseYaw + _sleepYawOffset, 0f);
        }

        public void TriggerSleep()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsModalOpen || GameManager.Instance.IsGameOver)
                return;

            if (_isSleepSequenceRunning)
                return;

            SubscribeToGameManager();

            if (_sleepCoroutine != null)
                StopCoroutine(_sleepCoroutine);

            _sleepCoroutine = StartCoroutine(SleepSequenceRoutine());
        }

        private IEnumerator SleepSequenceRoutine()
        {
            _isSleepSequenceRunning = true;

            if (PlayerStateController.Instance != null && PlayerStateController.Instance.IsAtComputer)
            {
                PlayerStateController.Instance.ExitComputer();
                while (PlayerStateController.Instance != null &&
                       (PlayerStateController.Instance.IsFlying || PlayerStateController.Instance.IsAtComputer))
                {
                    yield return null;
                }
            }

            if (_playerMove == null)
                _playerMove = FindAnyObjectByType<Move>();

            if (_playerMove != null)
            {
                ComputeSleepPose(out Vector3 sleepPos, out Quaternion sleepRot);
                _playerMove.StartSleeping(sleepPos, sleepRot);
                GameManager.Instance?.PostToast("Алекс ложится спать...");

                float elapsed = 0f;
                while (elapsed < _sleepPreviewDuration)
                {
                    if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
                    {
                        _isSleepSequenceRunning = false;
                        yield break;
                    }
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }

            _sleepCoroutine = null;
            GameManager.Instance?.SleepAndEndDay();
        }

        private void HandleWakeUp()
        {
            if (_sleepCoroutine != null)
            {
                StopCoroutine(_sleepCoroutine);
                _sleepCoroutine = null;
            }

            _isSleepSequenceRunning = false;

            if (_playerMove == null)
                _playerMove = FindAnyObjectByType<Move>();

            _playerMove?.WakeUpFromSleep();
        }
    }
}
