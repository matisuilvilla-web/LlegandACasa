using UnityEngine;

// Gestiona un patrón de obstáculos y dinero reciclable con soporte de espejo en el eje X
public class EncounterPattern : MonoBehaviour
{
    private IPoolableEntity[] _poolableEntities;
    private Transform[] _directChildren;
    private Vector3[] _originalLocalPositions;
    private bool _isCached;

    // Índice de patrón asignado por el pool de EncounterDirector
    public int PoolPatternIndex { get; set; } = -1;

    // Indica si el patrón se encuentra espejado en el eje X en su activación actual
    public bool IsMirrored { get; private set; }

    private void Awake()
    {
        CacheHierarchyIfNeeded();
    }

    // Restablece todas las entidades hijas y aplica espejo en X solo por posición local (nunca escala negativa)
    public void PreparePattern(bool mirrorX)
    {
        CacheHierarchyIfNeeded();
        IsMirrored = mirrorX;

        if (_poolableEntities != null)
        {
            for (int i = 0; i < _poolableEntities.Length; i++)
            {
                _poolableEntities[i]?.ResetEntity();
            }
        }

        if (_directChildren != null)
        {
            for (int i = 0; i < _directChildren.Length; i++)
            {
                Transform child = _directChildren[i];
                if (child == null)
                {
                    continue;
                }

                Vector3 origPos = _originalLocalPositions[i];
                child.localPosition = new Vector3(mirrorX ? -origPos.x : origPos.x, origPos.y, origPos.z);
            }
        }

        gameObject.SetActive(true);
    }

    // Desactiva el patrón para devolverlo limpiamente al Object Pool
    public void DeactivatePattern()
    {
        IsMirrored = false;
        gameObject.SetActive(false);
    }

    private void CacheHierarchyIfNeeded()
    {
        if (_isCached)
        {
            return;
        }

        _poolableEntities = GetComponentsInChildren<IPoolableEntity>(true);

        int childCount = transform.childCount;
        _directChildren = new Transform[childCount];
        _originalLocalPositions = new Vector3[childCount];

        for (int i = 0; i < childCount; i++)
        {
            Transform child = transform.GetChild(i);
            _directChildren[i] = child;
            _originalLocalPositions[i] = child.localPosition;
        }

        _isCached = true;
    }
}
