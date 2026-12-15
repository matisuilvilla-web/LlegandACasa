using UnityEngine;

// Aplica sacudida breve con decaimiento suave en Main Camera al perder salud y restaura su posición base exacta
public class CameraShake : MonoBehaviour
{
    [Header("Gameplay References")]
    [SerializeField] private PlayerHealth _playerHealth;

    [Header("Shake Settings")]
    // Posición base calibrada de Main Camera (SPEC_TECNICA.md)
    [SerializeField] private Vector3 _basePosition = new Vector3(0f, 12.5f, -11f);
    // Duración total de la sacudida (segundos)
    [SerializeField] private float _duration = 0.22f;
    // Amplitud máxima inicial del desplazamiento aleatorio (metros)
    [SerializeField] private float _intensity = 0.35f;

    private int _lastKnownHealth;
    private bool _isSubscribed;
    private bool _isShaking;
    private float _shakeElapsed;
    private float _activeDuration;
    private float _activeIntensity;

    // Indica si la sacudida de cámara se encuentra activa
    public bool IsShaking => _isShaking;

    // Posición base exacta que se restaura al finalizar la sacudida
    public Vector3 BasePosition => _basePosition;

    private void Awake()
    {
        ResolveReferences();
        SyncLastKnownHealth();
    }

    private void OnEnable()
    {
        ResolveReferences();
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

        if (_isShaking)
        {
            StopShakeAndRestorePosition();
        }
    }

    private void LateUpdate()
    {
        if (!_isShaking)
        {
            return;
        }

        _shakeElapsed += Time.deltaTime;
        if (_shakeElapsed >= _activeDuration)
        {
            StopShakeAndRestorePosition();
            return;
        }

        // Decaimiento suave hasta 0 al aproximarse al final de la duración
        float normalized = Mathf.Clamp01(_shakeElapsed / Mathf.Max(0.01f, _activeDuration));
        float decay = 1f - normalized;
        float currentAmplitude = _activeIntensity * decay;

        Vector2 randomOffset = Random.insideUnitCircle * currentAmplitude;
        transform.position = _basePosition + new Vector3(randomOffset.x, randomOffset.y, 0f);
    }

    // Dispara la sacudida con los parámetros configurados
    public void TriggerShake()
    {
        TriggerShake(_duration, _intensity);
    }

    // Dispara la sacudida con duración e intensidad específicas
    public void TriggerShake(float duration, float intensity)
    {
        _activeDuration = Mathf.Max(0.01f, duration);
        _activeIntensity = Mathf.Max(0f, intensity);
        _shakeElapsed = 0f;
        _isShaking = true;
    }

    private void ResolveReferences()
    {
        if (_playerHealth == null)
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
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
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed || _playerHealth == null)
        {
            return;
        }

        _playerHealth.OnHealthChanged -= HandleHealthChanged;
        _isSubscribed = false;
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        bool healthDecreased = currentHealth < _lastKnownHealth;
        _lastKnownHealth = currentHealth;

        if (healthDecreased)
        {
            TriggerShake();
        }
    }

    private void StopShakeAndRestorePosition()
    {
        _isShaking = false;
        _shakeElapsed = 0f;
        transform.position = _basePosition;
    }
}
