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

    private bool _hasCachedInitialState;
    private Vector3 _initialLocalPosition;
    private Quaternion _initialLocalRotation;
    private Vector3 _initialLocalScale;
    private Collider[] _colliders;

    // Evento emitido al neutralizar esta entidad (por ejemplo, con un proyectil)
    public event Action<HazardEntity> OnNeutralized;

    public int DamageAmount => _damageAmount;
    public bool IsInstantKill => _isInstantKill;
    public bool IgnoresWhenJumping => _ignoresWhenJumping;
    public int MoneyStealOnHit => _moneyStealOnHit;

    private void Awake()
    {
        CacheInitialStateIfNeeded();
    }

    // Gancho virtual para reaccionar cuando esta entidad impacta al jugador
    public virtual void OnHitPlayer()
    {
    }

    // Neutraliza la entidad cuando es impactada por un proyectil de despeje
    public virtual void Neutralize()
    {
        OnNeutralized?.Invoke(this);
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
