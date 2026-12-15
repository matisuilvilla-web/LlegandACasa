using UnityEngine;

// Componente ligero y extensible para billetes recolectables (reales o cebo)
public class MoneyCollectible : MonoBehaviour
{
    [Header("Money Configuration")]
    // Valor en CLP que otorga al ser recolectado
    [SerializeField] private int _value = 1000;

    // Si es true, el billete es una trampa mortal (InstantKill)
    [SerializeField] private bool _isDeadlyTrap;

    // Daño aplicado si es una emboscada no letal (0 para billetes reales)
    [SerializeField] private int _trapDamage;

    public int Value => _value;
    public bool IsDeadlyTrap => _isDeadlyTrap;
    public int TrapDamage => _trapDamage;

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
}
