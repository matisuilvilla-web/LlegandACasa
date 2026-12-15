using System;
using UnityEngine;

// Proyectil trazador enemigo gestionado por Object Pool que avanza hacia -Z con trayectoria predictiva diagonal
[RequireComponent(typeof(HazardEntity))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Despawn Bounds")]
    [SerializeField] private float _despawnZ = -14f;
    [SerializeField] private float _maxAbsX = 22f;
    [SerializeField] private float _maxLifetime = 6f;

    private HazardEntity _hazardEntity;
    private WorldSpeedController _worldSpeedController;
    private Action<EnemyProjectile> _returnToPoolCallback;

    private float _lateralVelocityX;
    private float _extraForwardSpeed = 12f;
    private float _elapsedLifetime;
    private bool _isActive;

    public bool IsActive => _isActive;
    public float LateralVelocityX => _lateralVelocityX;
    public float ExtraForwardSpeed => _extraForwardSpeed;
    public HazardEntity Hazard => _hazardEntity;

    private void Awake()
    {
        _hazardEntity = GetComponent<HazardEntity>();
    }

    private void OnEnable()
    {
        if (_hazardEntity == null)
        {
            _hazardEntity = GetComponent<HazardEntity>();
        }

        if (_hazardEntity != null)
        {
            _hazardEntity.OnHitPlayerTriggered += HandleHitPlayer;
        }
    }

    private void OnDisable()
    {
        if (_hazardEntity != null)
        {
            _hazardEntity.OnHitPlayerTriggered -= HandleHitPlayer;
        }
    }

    // Lanza el proyectil desde el pool hacia -Z con velocidad lateral fija y velocidad extra sobre WorldSpeed
    public void Launch(
        Vector3 spawnPosition,
        float lateralVelocityX,
        float extraForwardSpeed,
        WorldSpeedController worldSpeedController,
        Action<EnemyProjectile> returnToPoolCallback)
    {
        _worldSpeedController = worldSpeedController != null
            ? worldSpeedController
            : FindFirstObjectByType<WorldSpeedController>();
        _lateralVelocityX = lateralVelocityX;
        _extraForwardSpeed = extraForwardSpeed;
        _returnToPoolCallback = returnToPoolCallback;
        _elapsedLifetime = 0f;
        _isActive = true;

        transform.position = spawnPosition;
        OrientAlongVelocity(GetCurrentForwardSpeed());
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!_isActive)
        {
            return;
        }

        if (_worldSpeedController != null && _worldSpeedController.IsStopped)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
        {
            return;
        }

        float forwardSpeed = GetCurrentForwardSpeed();
        Vector3 displacement = new Vector3(_lateralVelocityX, 0f, -forwardSpeed) * deltaTime;
        transform.position += displacement;
        OrientAlongVelocity(forwardSpeed);

        _elapsedLifetime += deltaTime;

        if (transform.position.z <= _despawnZ
            || Mathf.Abs(transform.position.x) >= _maxAbsX
            || _elapsedLifetime >= _maxLifetime)
        {
            ForceReturnToPool();
        }
    }

    // Devuelve inmediatamente el proyectil al pool sin usar Destroy
    public void ForceReturnToPool()
    {
        if (!_isActive)
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
            return;
        }

        _isActive = false;
        _elapsedLifetime = 0f;
        gameObject.SetActive(false);

        Action<EnemyProjectile> callback = _returnToPoolCallback;
        _returnToPoolCallback = null;
        callback?.Invoke(this);
    }

    private float GetCurrentForwardSpeed()
    {
        float worldSpeed = _worldSpeedController != null ? _worldSpeedController.CurrentWorldSpeed : 20f;
        return worldSpeed + _extraForwardSpeed;
    }

    private void OrientAlongVelocity(float forwardSpeed)
    {
        Vector3 velocity = new Vector3(_lateralVelocityX, 0f, -forwardSpeed);
        if (velocity.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
        }
    }

    private void HandleHitPlayer(HazardEntity hazard)
    {
        ForceReturnToPool();
    }
}
