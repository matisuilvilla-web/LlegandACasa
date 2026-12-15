using UnityEngine;

// Configuración de balanceo para salud, proyectiles y recompensas/robos de combate
[CreateAssetMenu(fileName = "CombatConfig", menuName = "LlegandoACasa/CombatConfig")]
public class CombatConfigSO : ScriptableObject
{
    [Header("Health Configuration")]
    // Salud máxima inicial del jugador
    [SerializeField] private int _maxHealth = 3;
    // Duración de invulnerabilidad temporal tras recibir daño (segundos)
    [SerializeField] private float _invulnerabilityDuration = 1.0f;

    [Header("Projectile Configuration")]
    // Velocidad de avance del proyectil hacia +Z (m/s)
    [SerializeField] private float _projectileSpeed = 45f;
    // Alcance máximo del proyectil hacia +Z (metros)
    [SerializeField] private float _projectileRange = 30f;
    // Cantidad de proyectiles pre-instanciados en el Object Pool
    [SerializeField] private int _projectilePoolSize = 6;

    [Header("Ammo Configuration")]
    // Capacidad máxima del cargador del jugador
    [SerializeField] private int _maxAmmo = 4;
    // Intervalo en segundos para recargar pasivamente 1 bala
    [SerializeField] private float _ammoRechargeInterval = 3.5f;

    [Header("Motochorro Balance")]
    // Dinero (CLP) robado por defecto al recibir impacto de un motochorro
    [SerializeField] private int _defaultMotochorroSteal = 5000;
    // Recompensa (CLP) por defecto al neutralizar a un motochorro
    [SerializeField] private int _defaultMotochorroKillReward = 2000;

    public int MaxHealth => _maxHealth;
    public float InvulnerabilityDuration => _invulnerabilityDuration;
    public float ProjectileSpeed => _projectileSpeed;
    public float ProjectileRange => _projectileRange;
    public int ProjectilePoolSize => _projectilePoolSize;
    public int MaxAmmo => _maxAmmo;
    public float AmmoRechargeInterval => _ammoRechargeInterval;
    public int DefaultMotochorroSteal => _defaultMotochorroSteal;
    public int DefaultMotochorroKillReward => _defaultMotochorroKillReward;
}
