using UnityEngine;

// Anima suavemente la rotación y flotación de la malla visual de un billete sin mover su collider
public class MoneyVisualSpin : MonoBehaviour, IPoolableEntity
{
    [Header("Visual Motion")]
    // Velocidad de giro continuo alrededor del eje Y local (grados por segundo)
    [SerializeField] private float _rotationSpeedY = 120f;

    // Amplitud vertical de flotación en metros
    [SerializeField] private float _bobAmplitude = 0.12f;

    // Frecuencia angular de flotación (radianes por segundo)
    [SerializeField] private float _bobFrequency = 2.5f;

    private bool _hasCachedInitialState;
    private Vector3 _initialLocalPosition;
    private Quaternion _initialLocalRotation;
    private float _elapsedTime;

    private void Awake()
    {
        CacheInitialStateIfNeeded();
    }

    private void Update()
    {
        _elapsedTime += Time.deltaTime;

        transform.Rotate(0f, _rotationSpeedY * Time.deltaTime, 0f, Space.Self);

        Vector3 localPosition = _initialLocalPosition;
        localPosition.y += Mathf.Sin(_elapsedTime * _bobFrequency) * _bobAmplitude;
        transform.localPosition = localPosition;
    }

    // Restablece la fase visual y la transformación local inicial de la malla
    public void ResetEntity()
    {
        CacheInitialStateIfNeeded();

        _elapsedTime = 0f;
        transform.localPosition = _initialLocalPosition;
        transform.localRotation = _initialLocalRotation;
    }

    private void CacheInitialStateIfNeeded()
    {
        if (_hasCachedInitialState)
        {
            return;
        }

        _initialLocalPosition = transform.localPosition;
        _initialLocalRotation = transform.localRotation;
        _hasCachedInitialState = true;
    }
}
