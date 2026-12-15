// Contrato para entidades reciclables dentro de bloques de pista en Object Pool
public interface IPoolableEntity
{
    // Restablece el estado interno, transformación local, colliders y activación de la entidad
    void ResetEntity();
}
