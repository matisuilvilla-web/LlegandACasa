using System;
using UnityEngine;

// Componente ligero y extensible para obstáculos y enemigos en pista
public class HazardEntity : MonoBehaviour, IDestructibleTarget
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

    // Evento emitido al neutralizar esta entidad (por ejemplo, con un proyectil)
    public event Action<HazardEntity> OnNeutralized;

    public int DamageAmount => _damageAmount;
    public bool IsInstantKill => _isInstantKill;
    public bool IgnoresWhenJumping => _ignoresWhenJumping;
    public int MoneyStealOnHit => _moneyStealOnHit;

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
}
