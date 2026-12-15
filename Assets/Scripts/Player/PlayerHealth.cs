using System;
using UnityEngine;

// Gestiona la salud del jugador, la invulnerabilidad temporal y el evento de muerte
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private CombatConfigSO _combatConfig;

    private float _invulnerabilityTimer;

    // Salud máxima configurada
    public int MaxHealth => _combatConfig != null ? _combatConfig.MaxHealth : 3;

    // Salud actual del jugador
    public int CurrentHealth { get; private set; }

    // Indica si el jugador tiene invulnerabilidad temporal activa
    public bool IsInvulnerable => _invulnerabilityTimer > 0f;

    // Indica si la salud llegó a cero
    public bool IsDead => CurrentHealth <= 0;

    // Eventos desacoplados de salud (actual, máximo) y muerte
    public event Action<int, int> OnHealthChanged;
    public event Action OnPlayerDied;

    private void Awake()
    {
        CurrentHealth = MaxHealth;
    }

    private void Update()
    {
        if (_invulnerabilityTimer > 0f)
        {
            _invulnerabilityTimer = Mathf.Max(0f, _invulnerabilityTimer - Time.deltaTime);
        }
    }

    // Aplica daño respetando la ventana de invulnerabilidad temporal
    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead || IsInvulnerable)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (CurrentHealth <= 0)
        {
            _invulnerabilityTimer = 0f;
            Debug.Log($"[PlayerHealth] Daño letal recibido (-{amount}). Salud: 0/{MaxHealth}.");
            OnPlayerDied?.Invoke();
            return;
        }

        float invulnerabilityDuration = _combatConfig != null ? _combatConfig.InvulnerabilityDuration : 1.0f;
        _invulnerabilityTimer = invulnerabilityDuration;
        Debug.Log($"[PlayerHealth] Daño recibido (-{amount}). Salud: {CurrentHealth}/{MaxHealth}. Invulnerable durante {invulnerabilityDuration:F1} s.");
    }

    // Elimina inmediatamente al jugador sin importar invulnerabilidad ni vida restante
    public void InstantKill()
    {
        if (IsDead)
        {
            return;
        }

        CurrentHealth = 0;
        _invulnerabilityTimer = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Debug.Log($"[PlayerHealth] InstantKill activado. Salud: 0/{MaxHealth}.");
        OnPlayerDied?.Invoke();
    }

    // Restablece la salud al máximo y limpia la invulnerabilidad
    public void ResetHealth()
    {
        CurrentHealth = MaxHealth;
        _invulnerabilityTimer = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Debug.Log($"[PlayerHealth] Salud restablecida a {CurrentHealth}/{MaxHealth}.");
    }
}
