using UnityEngine;

// Gestiona el feedback visual al recibir daño: parpadeo de invulnerabilidad e inclinación/rebote en VisualModel
public class PlayerHitFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private CombatConfigSO _combatConfig;
    [SerializeField] private Transform _visualModel;

    [Header("Invulnerability Blink")]
    // Intervalo de alternancia de visibilidad de los renderers (segundos)
    [SerializeField] private float _blinkInterval = 0.08f;

    [Header("Hit Tilt / Bounce")]
    // Duración del golpe visual de inclinación/rebote en Z (segundos)
    [SerializeField] private float _tiltDuration = 0.18f;
    // Ángulo máximo de inclinación en el eje Z (grados)
    [SerializeField] private float _tiltAngleZ = 14f;

    private Renderer[] _renderers;
    private Quaternion _baseVisualLocalRotation = Quaternion.identity;
    private int _lastKnownHealth;
    private bool _isSubscribed;

    private bool _isBlinking;
    private float _blinkRemaining;
    private float _blinkToggleTimer;
    private bool _renderersVisible = true;

    private bool _isTilting;
    private float _tiltElapsed;
    private float _tiltDirection = 1f;

    // Indica si el parpadeo de invulnerabilidad está activo actualmente
    public bool IsBlinking => _isBlinking;

    // Indica si la inclinación visual de impacto está activa actualmente
    public bool IsTilting => _isTilting;

    private void Awake()
    {
        ResolveReferences();
        CacheVisualState();
        SyncLastKnownHealth();
    }

    private void OnEnable()
    {
        ResolveReferences();
        CacheVisualState();
        SyncLastKnownHealth();
        SubscribeEvents();
    }

    private void Start()
    {
        // Resincroniza tras el Awake de PlayerHealth para capturar la salud inicial exacta
        SyncLastKnownHealth();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        StopBlinkAndRestoreRenderers();
        StopTiltAndRestoreRotation();
    }

    private void Update()
    {
        UpdateBlink(Time.deltaTime);
        UpdateTilt(Time.deltaTime);
    }

    private void ResolveReferences()
    {
        if (_playerHealth == null)
        {
            _playerHealth = GetComponent<PlayerHealth>();
            if (_playerHealth == null)
            {
                _playerHealth = FindFirstObjectByType<PlayerHealth>();
            }
        }

        if (_visualModel == null)
        {
            Transform foundVisual = transform.Find("VisualModel");
            _visualModel = foundVisual != null ? foundVisual : transform;
        }
    }

    private void CacheVisualState()
    {
        if (_visualModel != null)
        {
            if (!_isTilting)
            {
                _baseVisualLocalRotation = _visualModel.localRotation;
            }

            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = _visualModel.GetComponentsInChildren<Renderer>(true);
            }
        }
    }

    private void SyncLastKnownHealth()
    {
        if (_playerHealth == null)
        {
            _lastKnownHealth = 3;
            return;
        }

        _lastKnownHealth = _playerHealth.CurrentHealth > 0
            ? _playerHealth.CurrentHealth
            : (_playerHealth.IsDead ? 0 : _playerHealth.MaxHealth);
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed || _playerHealth == null)
        {
            return;
        }

        _playerHealth.OnHealthChanged += HandleHealthChanged;
        _playerHealth.OnPlayerDied += HandlePlayerDied;
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed || _playerHealth == null)
        {
            return;
        }

        _playerHealth.OnHealthChanged -= HandleHealthChanged;
        _playerHealth.OnPlayerDied -= HandlePlayerDied;
        _isSubscribed = false;
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        bool healthDecreased = currentHealth < _lastKnownHealth;
        _lastKnownHealth = currentHealth;

        if (!healthDecreased)
        {
            return;
        }

        StartHitTilt();

        if (currentHealth <= 0)
        {
            // Al morir se garantiza que todos los renderers queden 100 % visibles
            StopBlinkAndRestoreRenderers();
            return;
        }

        StartBlink();
    }

    private void HandlePlayerDied()
    {
        StopBlinkAndRestoreRenderers();
    }

    private void StartBlink()
    {
        if (_renderers == null || _renderers.Length == 0)
        {
            CacheVisualState();
        }

        float duration = _combatConfig != null && _combatConfig.InvulnerabilityDuration > 0f
            ? _combatConfig.InvulnerabilityDuration
            : 1.0f;

        _isBlinking = true;
        _blinkRemaining = duration;
        _blinkToggleTimer = Mathf.Max(0.01f, _blinkInterval);
        _renderersVisible = false;
        SetRenderersVisible(false);
    }

    private void UpdateBlink(float deltaTime)
    {
        if (!_isBlinking)
        {
            return;
        }

        _blinkRemaining -= deltaTime;
        if (_blinkRemaining <= 0f)
        {
            StopBlinkAndRestoreRenderers();
            return;
        }

        _blinkToggleTimer -= deltaTime;
        if (_blinkToggleTimer <= 0f)
        {
            float safeInterval = Mathf.Max(0.01f, _blinkInterval);
            _blinkToggleTimer += safeInterval;
            _renderersVisible = !_renderersVisible;
            SetRenderersVisible(_renderersVisible);
        }
    }

    private void StopBlinkAndRestoreRenderers()
    {
        _isBlinking = false;
        _blinkRemaining = 0f;
        _blinkToggleTimer = 0f;
        _renderersVisible = true;
        SetRenderersVisible(true);
    }

    private void SetRenderersVisible(bool visible)
    {
        if (_renderers == null)
        {
            return;
        }

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
            {
                _renderers[i].enabled = visible;
            }
        }
    }

    private void StartHitTilt()
    {
        if (_visualModel == null)
        {
            return;
        }

        _tiltDirection = -_tiltDirection;
        _tiltElapsed = 0f;
        _isTilting = true;
    }

    private void UpdateTilt(float deltaTime)
    {
        if (!_isTilting || _visualModel == null)
        {
            return;
        }

        float safeDuration = Mathf.Max(0.01f, _tiltDuration);
        _tiltElapsed += deltaTime;
        float progress = Mathf.Clamp01(_tiltElapsed / safeDuration);

        if (progress >= 1f)
        {
            StopTiltAndRestoreRotation();
            return;
        }

        // Pulso amortiguado en Z que solo modifica localRotation (sin tocar salto ni carril del padre)
        float dampedWave = Mathf.Sin(progress * Mathf.PI * 2f) * (1f - progress);
        float angleZ = dampedWave * _tiltAngleZ * _tiltDirection;
        _visualModel.localRotation = _baseVisualLocalRotation * Quaternion.Euler(0f, 0f, angleZ);
    }

    private void StopTiltAndRestoreRotation()
    {
        _isTilting = false;
        _tiltElapsed = 0f;

        if (_visualModel != null)
        {
            _visualModel.localRotation = _baseVisualLocalRotation;
        }
    }
}
