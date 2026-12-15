using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Controla el movimiento cinemático por carriles, freno táctico, salto de evasión y disparo del jugador
public class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerConfigSO _playerConfig;
    [SerializeField] private WorldSpeedController _worldSpeedController;
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private Transform _visualMesh;

    private PlayerControls _playerControls;
    private float[] _activeLanes;
    private int _currentLaneIndex = 1;
    private float _jumpTimer;
    private float _baseVisualY;
    private Vector3 _baseVisualScale;

    // Indica si el jugador está ejecutando un salto de evasión
    public bool IsJumping { get; private set; }

    // Indica si el control del jugador está bloqueado (por ejemplo, en Game Over)
    public bool IsControlLocked { get; private set; }

    // Índice del carril actual en la configuración de carriles
    public int CurrentLaneIndex => _currentLaneIndex;

    // Eventos desacoplados para notificar cambios de estado
    public event Action<int> OnLaneChanged;
    public event Action<bool> OnJumpStateChanged;
    public event Action OnShootRequested;

    private void Awake()
    {
        if (_visualMesh == null)
        {
            _visualMesh = transform;
        }

        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        _activeLanes = GetLanesForPhase(_gameManager != null ? _gameManager.CurrentPhase : GamePhase.UrbanCenter);
        _baseVisualY = _visualMesh.localPosition.y;
        _baseVisualScale = _visualMesh.localScale;
        _playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        if (_playerControls == null)
        {
            _playerControls = new PlayerControls();
        }

        if (!IsControlLocked)
        {
            _playerControls.Player.Enable();
        }
        _playerControls.Player.MoveLeft.performed += HandleMoveLeft;
        _playerControls.Player.MoveRight.performed += HandleMoveRight;
        _playerControls.Player.Brake.performed += HandleBrake;
        _playerControls.Player.Jump.performed += HandleJump;
        _playerControls.Player.Shoot.performed += HandleShoot;

        if (_gameManager != null)
        {
            _gameManager.OnPhaseChanged += HandlePhaseChanged;
            ApplyPhaseLanes(_gameManager.CurrentPhase, notifyLaneChange: false);
        }
    }

    private void OnDisable()
    {
        if (_gameManager != null)
        {
            _gameManager.OnPhaseChanged -= HandlePhaseChanged;
        }

        if (_playerControls == null)
        {
            return;
        }

        _playerControls.Player.MoveLeft.performed -= HandleMoveLeft;
        _playerControls.Player.MoveRight.performed -= HandleMoveRight;
        _playerControls.Player.Brake.performed -= HandleBrake;
        _playerControls.Player.Jump.performed -= HandleJump;
        _playerControls.Player.Shoot.performed -= HandleShoot;
        _playerControls.Player.Disable();
    }

    private void OnDestroy()
    {
        _playerControls?.Dispose();
    }

    private void Update()
    {
        if (IsControlLocked)
        {
            return;
        }

        UpdateLaneMovement();
        UpdateJump();
    }

    // Bloquea o desbloquea la lectura de controles del jugador
    public void SetControlLocked(bool locked)
    {
        IsControlLocked = locked;

        if (_playerControls == null)
        {
            return;
        }

        if (locked)
        {
            _playerControls.Player.Disable();
        }
        else if (isActiveAndEnabled)
        {
            _playerControls.Player.Enable();
        }
    }

    private void UpdateLaneMovement()
    {
        float[] lanes = GetActiveLanes();

        int clampedIndex = Mathf.Clamp(_currentLaneIndex, 0, lanes.Length - 1);
        float targetX = lanes[clampedIndex];
        float laneChangeSpeed = _playerConfig != null ? _playerConfig.LaneChangeSpeed : 15f;

        Vector3 currentPosition = transform.position;
        float nextX = Mathf.MoveTowards(currentPosition.x, targetX, laneChangeSpeed * Time.deltaTime);

        // El jugador permanece fijo en Z = 0
        transform.position = new Vector3(nextX, currentPosition.y, 0f);
    }

    private void HandleBrake(InputAction.CallbackContext context)
    {
        if (IsControlLocked)
        {
            return;
        }

        _worldSpeedController?.TryActivateBrake();
    }

    private void UpdateJump()
    {
        if (!IsJumping)
        {
            return;
        }

        _jumpTimer += Time.deltaTime;

        float duration = _playerConfig != null && _playerConfig.JumpDuration > 0f ? _playerConfig.JumpDuration : 0.6f;
        float jumpHeight = _playerConfig != null ? _playerConfig.JumpHeight : 2.0f;
        float scaleMultiplier = _playerConfig != null ? _playerConfig.JumpScaleMultiplier : 1.15f;

        float normalizedTime = Mathf.Clamp01(_jumpTimer / duration);
        float jumpArc = Mathf.Sin(normalizedTime * Mathf.PI);

        Vector3 visualPosition = _visualMesh.localPosition;
        visualPosition.y = _baseVisualY + jumpArc * jumpHeight;
        _visualMesh.localPosition = visualPosition;

        _visualMesh.localScale = Vector3.Lerp(_baseVisualScale, _baseVisualScale * scaleMultiplier, jumpArc);

        if (normalizedTime >= 1f)
        {
            visualPosition.y = _baseVisualY;
            _visualMesh.localPosition = visualPosition;
            _visualMesh.localScale = _baseVisualScale;
            IsJumping = false;
            OnJumpStateChanged?.Invoke(false);
        }
    }

    private void HandleMoveLeft(InputAction.CallbackContext context)
    {
        if (IsControlLocked)
        {
            return;
        }

        int laneCount = GetLaneCount();
        int nextIndex = Mathf.Clamp(_currentLaneIndex - 1, 0, laneCount - 1);

        if (nextIndex != _currentLaneIndex)
        {
            _currentLaneIndex = nextIndex;
            OnLaneChanged?.Invoke(_currentLaneIndex);
        }
    }

    private void HandleMoveRight(InputAction.CallbackContext context)
    {
        if (IsControlLocked)
        {
            return;
        }

        int laneCount = GetLaneCount();
        int nextIndex = Mathf.Clamp(_currentLaneIndex + 1, 0, laneCount - 1);

        if (nextIndex != _currentLaneIndex)
        {
            _currentLaneIndex = nextIndex;
            OnLaneChanged?.Invoke(_currentLaneIndex);
        }
    }

    private void HandleJump(InputAction.CallbackContext context)
    {
        if (IsControlLocked || IsJumping)
        {
            return;
        }

        IsJumping = true;
        _jumpTimer = 0f;
        OnJumpStateChanged?.Invoke(true);
    }

    private void HandleShoot(InputAction.CallbackContext context)
    {
        if (IsControlLocked)
        {
            return;
        }

        OnShootRequested?.Invoke();
    }

    private void HandlePhaseChanged(GamePhase newPhase)
    {
        ApplyPhaseLanes(newPhase, notifyLaneChange: true);
    }

    private void ApplyPhaseLanes(GamePhase phase, bool notifyLaneChange)
    {
        if (phase == GamePhase.ResidentialCondos)
        {
            float[] phase2Lanes = GetLanesForPhase(GamePhase.ResidentialCondos);
            float currentLaneX = GetCurrentTargetLaneX();
            int nextIndex = currentLaneX < 0f ? 0 : Mathf.Min(1, phase2Lanes.Length - 1);

            _activeLanes = phase2Lanes;
            if (_currentLaneIndex != nextIndex || notifyLaneChange)
            {
                _currentLaneIndex = nextIndex;
                if (notifyLaneChange)
                {
                    OnLaneChanged?.Invoke(_currentLaneIndex);
                }
            }
        }
        else
        {
            _activeLanes = GetLanesForPhase(GamePhase.UrbanCenter);
            _currentLaneIndex = Mathf.Clamp(_currentLaneIndex, 0, _activeLanes.Length - 1);
        }
    }

    private float GetCurrentTargetLaneX()
    {
        if (_activeLanes != null && _currentLaneIndex >= 0 && _currentLaneIndex < _activeLanes.Length)
        {
            return _activeLanes[_currentLaneIndex];
        }

        return transform.position.x;
    }

    private float[] GetActiveLanes()
    {
        if (_activeLanes != null && _activeLanes.Length > 0)
        {
            return _activeLanes;
        }

        return GetLanesForPhase(GamePhase.UrbanCenter);
    }

    private float[] GetLanesForPhase(GamePhase phase)
    {
        if (phase == GamePhase.ResidentialCondos)
        {
            if (_playerConfig != null && _playerConfig.Phase2Lanes != null && _playerConfig.Phase2Lanes.Length >= 2)
            {
                return _playerConfig.Phase2Lanes;
            }

            return new float[] { -2f, 2f };
        }

        if (_playerConfig != null && _playerConfig.Phase1Lanes != null && _playerConfig.Phase1Lanes.Length > 0)
        {
            return _playerConfig.Phase1Lanes;
        }

        return new float[] { -6f, -2f, 2f, 6f };
    }

    private int GetLaneCount()
    {
        return GetActiveLanes().Length;
    }
}
