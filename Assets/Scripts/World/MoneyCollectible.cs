using UnityEngine;

// Componente ligero y extensible para billetes recolectables (reales o cebo)
public class MoneyCollectible : MonoBehaviour, IPoolableEntity
{
    [Header("Money Configuration")]
    // Valor en CLP que otorga al ser recolectado
    [SerializeField] private int _value = 1000;

    // Si es true, el billete es una trampa mortal (InstantKill)
    [SerializeField] private bool _isDeadlyTrap;

    // Daño aplicado si es una emboscada no letal (0 para billetes reales)
    [SerializeField] private int _trapDamage;

    private bool _hasCachedInitialState;
    private Vector3 _initialLocalPosition;
    private Quaternion _initialLocalRotation;
    private Vector3 _initialLocalScale;
    private Collider[] _colliders;

    public int Value => _value;
    public bool IsDeadlyTrap => _isDeadlyTrap;
    public int TrapDamage => _trapDamage;

    private void Awake()
    {
        CacheInitialStateIfNeeded();
    }

    // Permite configurar el billete dinámicamente al reutilizarlo desde un Object Pool
    public void Configure(int value, bool isDeadlyTrap = false, int trapDamage = 0)
    {
        _value = value;
        _isDeadlyTrap = isDeadlyTrap;
        _trapDamage = trapDamage;
    }

    // Ejecutado cuando el jugador recoge o activa el billete
    public virtual void OnCollected()
    {
        gameObject.SetActive(false);
    }

    // Restablece la posición/rotación local inicial, reactiva el GameObject y sus colliders
    public virtual void ResetEntity()
    {
        CacheInitialStateIfNeeded();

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
