using System;
using UnityEngine;

// Contrato opcional para objetivos destructibles que reaccionan al impacto de un proyectil
public interface IDestructibleTarget
{
    void Neutralize();
}

// Proyectil de despeje gestionado por pool que avanza hacia +Z
public class PlayerProjectile : MonoBehaviour
{
    private float _speed;
    private float _maxRange;
    private float _traveledDistance;
    private bool _isActive;
    private Action<PlayerProjectile> _returnToPoolCallback;

    // Lanza el proyectil desde la posición indicada hacia +Z
    public void Launch(Vector3 spawnPosition, float speed, float maxRange, Action<PlayerProjectile> returnToPoolCallback)
    {
        transform.position = spawnPosition;
        transform.rotation = Quaternion.identity;

        _speed = speed;
        _maxRange = maxRange;
        _traveledDistance = 0f;
        _returnToPoolCallback = returnToPoolCallback;
        _isActive = true;

        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!_isActive)
        {
            return;
        }

        float step = _speed * Time.deltaTime;
        transform.Translate(0f, 0f, step, Space.World);
        _traveledDistance += step;

        if (_traveledDistance >= _maxRange)
        {
            ReturnToPool();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_isActive || !other.CompareTag("Enemy_Destructible"))
        {
            return;
        }

        IDestructibleTarget target = other.GetComponent<IDestructibleTarget>();
        if (target == null)
        {
            target = other.GetComponentInParent<IDestructibleTarget>();
        }

        if (target != null)
        {
            target.Neutralize();
            Debug.Log($"[PlayerProjectile] Impacto en '{other.name}' (Enemy_Destructible) -> Objetivo neutralizado vía IDestructibleTarget.");
        }
        else
        {
            other.gameObject.SetActive(false);
            Debug.Log($"[PlayerProjectile] Impacto en '{other.name}' (Enemy_Destructible) -> GameObject desactivado.");
        }

        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        gameObject.SetActive(false);
        _returnToPoolCallback?.Invoke(this);
    }
}
