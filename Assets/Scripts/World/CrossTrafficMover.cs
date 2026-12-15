using UnityEngine;

// Dirección de cruce lateral sobre el eje X local
public enum CrossTrafficDirection
{
    LeftToRight = 1,
    RightToLeft = -1
}

// Desplaza lateralmente una entidad cruzando la calzada cuando se acerca al jugador
public class CrossTrafficMover : MonoBehaviour, IPoolableEntity
{
    [Header("Cross Traffic Configuration")]
    // Sentido de desplazamiento en el eje X local
    [SerializeField] private CrossTrafficDirection _direction = CrossTrafficDirection.LeftToRight;

    // Velocidad lateral constante en metros por segundo (independiente del freno táctico)
    [SerializeField] private float _crossSpeed = 6f;

    // Distancia mundial en Z por debajo de la cual se activa el cruce
    [SerializeField] private float _triggerDistanceZ = 60f;

    [Header("Scene References")]
    [SerializeField] private WorldSpeedController _worldSpeedController;

    private bool _isTriggered;
    private bool _hasCachedInitialState;
    private Vector3 _initialLocalPosition;
    private Quaternion _initialLocalRotation;
    private Vector3 _initialLocalScale;
    private Collider[] _colliders;

    public CrossTrafficDirection Direction => _direction;
    public float CrossSpeed => _crossSpeed;
    public float TriggerDistanceZ => _triggerDistanceZ;
    public bool IsTriggered => _isTriggered;

    private void Awake()
    {
        CacheInitialStateIfNeeded();

        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }
    }

    private void OnEnable()
    {
        if (_worldSpeedController == null)
        {
            _worldSpeedController = FindFirstObjectByType<WorldSpeedController>();
        }
    }

    private void Update()
    {
        // Si el mundo está detenido (ej. Game Over), el tráfico cruzado también se detiene
        if (_worldSpeedController == null || _worldSpeedController.CurrentWorldSpeed <= 0f)
        {
            return;
        }

        if (!_isTriggered)
        {
            if (transform.position.z <= _triggerDistanceZ)
            {
                _isTriggered = true;
            }
            else
            {
                return;
            }
        }

        // Al frenar con S, CurrentWorldSpeed > 0 y el cruce mantiene su velocidad normal para timear el paso
        float directionSign = _direction == CrossTrafficDirection.LeftToRight ? 1f : -1f;
        float deltaX = directionSign * _crossSpeed * Time.deltaTime;
        Vector3 localPosition = transform.localPosition;
        localPosition.x += deltaX;
        transform.localPosition = localPosition;
    }

    // Permite ajustar dirección, velocidad y distancia de disparo desde el generador de patrones
    public void Configure(CrossTrafficDirection direction, float crossSpeed, float triggerDistanceZ = 60f)
    {
        _direction = direction;
        _crossSpeed = crossSpeed;
        _triggerDistanceZ = triggerDistanceZ;
    }

    // Vuelve a su posición/rotación local inicial, reinicia el estado de disparo y reactiva colliders
    public void ResetEntity()
    {
        CacheInitialStateIfNeeded();

        _isTriggered = false;
        transform.localPosition = _initialLocalPosition;
        transform.localRotation = _initialLocalRotation;
        transform.localScale = _initialLocalScale;
        gameObject.SetActive(true);

        if (_colliders != null)
        {
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = true;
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
        _colliders = GetComponentsInChildren<Collider>(true);
        _hasCachedInitialState = true;
    }
}
