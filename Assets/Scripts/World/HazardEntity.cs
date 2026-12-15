using System;
using UnityEngine;

// Componente ligero y extensible para obstáculos y enemigos en pista
public class HazardEntity : MonoBehaviour, IDestructibleTarget, IPoolableEntity
{
    [Header("Hazard Configuration")]
    // Cantidad de vida descontada al impactar al jugador
    [SerializeField] private int _damageAmount = 1;

    // Si es true, el impacto elimina inmediatamente al jugador
    [SerializeField] private bool _isInstantKill;

    // Si es true, el jugador puede evadirlo mediante el salto de evasión
    [SerializeField] private bool _ignoresWhenJumping;

    // Cantidad de dinero (CLP) robado al jugador tras impactar (ej. Motochorro)
    [SerializeField] private int _moneyStealOnHit;

    // Si es true y el jugador tiene $0 CLP al chocar, descuenta 1 vida en lugar de robar dinero
    [SerializeField] private bool _damageIfBroke = false;

    [Header("Hit Knockback Simulation")]
    // Si es true, el obstáculo sale despedido y girando al impactar con el jugador
    [SerializeField] private bool _knockbackOnHit = true;

    // Duración del lanzamiento simulado antes de desactivar el obstáculo (segundos)
    [SerializeField] private float _knockbackDuration = 0.6f;

    // Velocidad lateral hacia afuera al impactar (m/s)
    [SerializeField] private float _knockbackHorizontalSpeed = 14f;

    // Velocidad vertical inicial hacia arriba al impactar (m/s)
    [SerializeField] private float _knockbackUpwardSpeed = 10f;

    // Impulso frontal (+Z) para mantener el vuelo visible frente a la cámara (m/s)
    [SerializeField] private float _knockbackForwardSpeed = 12f;

    // Gravedad simulada aplicada durante el vuelo (m/s^2)
    [SerializeField] private float _knockbackGravity = 26f;

    // Velocidad angular de giro rápido en grados/s durante el lanzamiento
    [SerializeField] private Vector3 _knockbackAngularVelocity = new Vector3(420f, 540f, 360f);

    private bool _hasCachedInitialState;
    private Vector3 _initialLocalPosition;
    private Quaternion _initialLocalRotation;
    private Vector3 _initialLocalScale;
    private BoxCollider _boxCollider;
    private Collider[] _colliders;

    private bool _isKnockedBack;
    private float _knockbackElapsed;
    private Vector3 _knockbackVelocity;
    private Vector3 _knockbackSpin;

    // Evento emitido al neutralizar esta entidad (por ejemplo, con un proyectil)
    public event Action<HazardEntity> OnNeutralized;

    // Evento emitido cuando esta entidad impacta efectivamente al jugador
    public event Action<HazardEntity> OnHitPlayerTriggered;

    public int DamageAmount => _damageAmount;
    public bool IsInstantKill => _isInstantKill;
    public bool IgnoresWhenJumping => _ignoresWhenJumping;
    public int MoneyStealOnHit => _moneyStealOnHit;
    public bool DamageIfBroke => _damageIfBroke;
    public bool KnockbackOnHit => _knockbackOnHit;
    public bool IsKnockedBack => _isKnockedBack;

    private void Awake()
    {
        CacheInitialStateIfNeeded();
    }

    private void Update()
    {
        if (!_isKnockedBack)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        _knockbackElapsed += deltaTime;
        _knockbackVelocity.y -= _knockbackGravity * deltaTime;

        transform.localPosition += _knockbackVelocity * deltaTime;
        transform.Rotate(_knockbackSpin * deltaTime, Space.Self);

        if (_knockbackElapsed >= Mathf.Max(0.01f, _knockbackDuration))
        {
            _isKnockedBack = false;
            gameObject.SetActive(false);
        }
    }

    // Reacciona al impacto con el jugador; si tiene knockback, desactiva colisiones y lo lanza girando
    public virtual void OnHitPlayer()
    {
        OnHitPlayerTriggered?.Invoke(this);

        if (!_knockbackOnHit || _isKnockedBack)
        {
            return;
        }

        CacheInitialStateIfNeeded();
        SetCollidersEnabled(false);

        float outwardDirection = Mathf.Abs(transform.position.x) > 0.05f
            ? Mathf.Sign(transform.position.x)
            : 1f;

        _knockbackVelocity = new Vector3(
            outwardDirection * _knockbackHorizontalSpeed,
            _knockbackUpwardSpeed,
            _knockbackForwardSpeed);

        _knockbackSpin = new Vector3(
            _knockbackAngularVelocity.x,
            _knockbackAngularVelocity.y * outwardDirection,
            _knockbackAngularVelocity.z * -outwardDirection);

        _knockbackElapsed = 0f;
        _isKnockedBack = true;
    }

    // Neutraliza la entidad cuando es impactada por un proyectil de despeje
    public virtual void Neutralize()
    {
        _isKnockedBack = false;
        _knockbackElapsed = 0f;
        _knockbackVelocity = Vector3.zero;

        OnNeutralized?.Invoke(this);
        gameObject.SetActive(false);
    }

    // Cancela el golpe, restablece la posición/rotación local inicial y reactiva el GameObject y sus colliders
    public virtual void ResetEntity()
    {
        CacheInitialStateIfNeeded();

        _isKnockedBack = false;
        _knockbackElapsed = 0f;
        _knockbackVelocity = Vector3.zero;

        transform.localPosition = _initialLocalPosition;
        transform.localRotation = _initialLocalRotation;
        transform.localScale = _initialLocalScale;
        gameObject.SetActive(true);

        SetCollidersEnabled(true);
    }

    private void SetCollidersEnabled(bool enabled)
    {
        if (_boxCollider != null)
        {
            _boxCollider.enabled = enabled;
        }

        if (_colliders != null)
        {
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = enabled;
                }
            }
        }
    }

    private void CacheInitialStateIfNeeded()
    {
        if (_hasCachedInitialState)
        {
            return;
        }

        _initialLocalPosition = transform.localPosition;
        _initialLocalRotation = transform.localRotation;
        _initialLocalScale = transform.localScale;
        _boxCollider = GetComponent<BoxCollider>();
        _colliders = GetComponentsInChildren<Collider>(true);
        _hasCachedInitialState = true;
    }
}
