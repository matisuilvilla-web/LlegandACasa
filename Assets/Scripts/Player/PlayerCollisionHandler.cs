using UnityEngine;

// Resuelve las colisiones trigger del jugador contra recolectables, peligros y tags base
public class PlayerCollisionHandler : MonoBehaviour
{
    [SerializeField] private PlayerController _playerController;
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private GameManager _gameManager;

    private void Awake()
    {
        if (_playerController == null)
        {
            _playerController = GetComponent<PlayerController>();
        }

        if (_playerHealth == null)
        {
            _playerHealth = GetComponent<PlayerHealth>();
        }

        if (_gameManager == null)
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_gameManager != null && _gameManager.IsGameOver)
        {
            return;
        }

        // Ignorar proyectiles propios del jugador
        if (other.CompareTag("Projectile_Player"))
        {
            return;
        }

        if (TryHandleMoneyCollectible(other))
        {
            return;
        }

        if (TryHandleHazardEntity(other))
        {
            return;
        }

        HandleTagFallback(other);
    }

    private bool TryHandleMoneyCollectible(Collider other)
    {
        MoneyCollectible money = other.GetComponent<MoneyCollectible>();
        if (money == null)
        {
            money = other.GetComponentInParent<MoneyCollectible>();
        }

        if (money == null)
        {
            return false;
        }

        if (money.IsDeadlyTrap)
        {
            Debug.Log($"[PlayerCollisionHandler] Billete cebo TRAMPA '{other.name}' -> -{money.TrapDamage} vida.");
            _playerHealth?.TakeDamage(money.TrapDamage);
        }
        else if (money.TrapDamage > 0)
        {
            Debug.Log($"[PlayerCollisionHandler] Billete cebo EMBOSCADA '{other.name}' -> -{money.TrapDamage} vida.");
            _playerHealth?.TakeDamage(money.TrapDamage);
        }
        else
        {
            Debug.Log($"[PlayerCollisionHandler] Billete recolectado '{other.name}' -> +${money.Value} CLP.");
            _gameManager?.AddMoney(money.Value);
        }

        money.OnCollected();
        return true;
    }

    private bool TryHandleHazardEntity(Collider other)
    {
        HazardEntity hazard = other.GetComponent<HazardEntity>();
        if (hazard == null)
        {
            hazard = other.GetComponentInParent<HazardEntity>();
        }

        if (hazard == null)
        {
            return false;
        }

        if (hazard.IgnoresWhenJumping && _playerController != null && _playerController.IsJumping)
        {
            Debug.Log($"[PlayerCollisionHandler] Salto evadió HazardEntity '{other.name}'.");
            return true;
        }

        if (hazard.DamageIfBroke)
        {
            if (_gameManager != null && _gameManager.CurrentMoney > 0)
            {
                if (hazard.MoneyStealOnHit > 0)
                {
                    int stolenAmount = Mathf.Min(_gameManager.CurrentMoney, hazard.MoneyStealOnHit);
                    _gameManager.SubtractMoney(hazard.MoneyStealOnHit);
                    Debug.Log($"[PlayerCollisionHandler] Motochorro '{other.name}' robó ${stolenAmount} CLP (configurado: ${hazard.MoneyStealOnHit} CLP). Saldo restante: ${_gameManager.CurrentMoney} CLP.");
                }
            }
            else
            {
                Debug.Log($"[PlayerCollisionHandler] Motochorro '{other.name}' chocó con saldo $0 CLP -> -1 vida.");
                _playerHealth?.TakeDamage(1);
            }
        }
        else
        {
            if (hazard.MoneyStealOnHit > 0)
            {
                _gameManager?.SubtractMoney(hazard.MoneyStealOnHit);
                Debug.Log($"[PlayerCollisionHandler] HazardEntity '{other.name}' robó ${hazard.MoneyStealOnHit} CLP.");
            }

            if (hazard.IsInstantKill)
            {
                Debug.Log($"[PlayerCollisionHandler] Impacto fatal con HazardEntity '{other.name}' -> InstantKill.");
                _playerHealth?.InstantKill();
            }
            else if (hazard.DamageAmount > 0)
            {
                Debug.Log($"[PlayerCollisionHandler] Impacto con HazardEntity '{other.name}' -> -{hazard.DamageAmount} vida.");
                _playerHealth?.TakeDamage(hazard.DamageAmount);
            }
        }

        hazard.OnHitPlayer();
        return true;
    }

    private void HandleTagFallback(Collider other)
    {
        if (other.CompareTag("Obstacle_Ground"))
        {
            if (_playerController != null && _playerController.IsJumping)
            {
                Debug.Log($"[PlayerCollisionHandler] Salto evadió Obstacle_Ground '{other.name}'.");
                return;
            }

            Debug.Log($"[PlayerCollisionHandler] Colisión (fallback Tag) con Obstacle_Ground '{other.name}' -> -1 vida.");
            _playerHealth?.TakeDamage(1);
            return;
        }

        if (other.CompareTag("Obstacle_Solid"))
        {
            Debug.Log($"[PlayerCollisionHandler] Colisión (fallback Tag) con Obstacle_Solid '{other.name}' -> -1 vida.");
            _playerHealth?.TakeDamage(1);
            return;
        }

        if (other.CompareTag("Enemy_Destructible"))
        {
            Debug.Log($"[PlayerCollisionHandler] Colisión (fallback Tag) con Enemy_Destructible '{other.name}' -> -1 vida.");
            _playerHealth?.TakeDamage(1);
        }
    }
}
