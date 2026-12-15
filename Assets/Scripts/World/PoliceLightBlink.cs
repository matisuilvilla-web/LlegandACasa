using UnityEngine;

// Alterna la emisión rojo/azul de la baliza de la patrulla de Carabineros usando MaterialPropertyBlock
public class PoliceLightBlink : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Header("Beacon Renderers")]
    [SerializeField] private Renderer _redLightRenderer;
    [SerializeField] private Renderer _blueLightRenderer;

    [Header("Blink Settings")]
    [SerializeField] private float _blinkInterval = 0.22f;
    [SerializeField] private float _activeEmissionIntensity = 3.6f;
    [SerializeField] private float _idleEmissionIntensity = 0.35f;

    private static readonly Color RedBaseOn = new Color(1.0f, 0.16f, 0.18f, 1.0f);
    private static readonly Color RedBaseOff = new Color(0.45f, 0.08f, 0.10f, 1.0f);
    private static readonly Color BlueBaseOn = new Color(0.12f, 0.54f, 1.0f, 1.0f);
    private static readonly Color BlueBaseOff = new Color(0.06f, 0.20f, 0.48f, 1.0f);

    private MaterialPropertyBlock _redBlock;
    private MaterialPropertyBlock _blueBlock;
    private float _timer;
    private bool _isRedActive = true;

    private void Awake()
    {
        EnsurePropertyBlocks();
        ApplyLightState();
    }

    private void OnEnable()
    {
        EnsurePropertyBlocks();
        _timer = 0f;
        _isRedActive = true;
        ApplyLightState();
    }

    private void Update()
    {
        float interval = Mathf.Max(0.05f, _blinkInterval);
        _timer += Time.deltaTime;
        if (_timer < interval)
        {
            return;
        }

        _timer -= interval;
        _isRedActive = !_isRedActive;
        ApplyLightState();
    }

    // Configura las referencias desde herramientas de editor o generación de prefab
    public void SetBeaconRenderers(Renderer redLightRenderer, Renderer blueLightRenderer)
    {
        _redLightRenderer = redLightRenderer;
        _blueLightRenderer = blueLightRenderer;
        EnsurePropertyBlocks();
        ApplyLightState();
    }

    private void EnsurePropertyBlocks()
    {
        if (_redBlock == null)
        {
            _redBlock = new MaterialPropertyBlock();
        }

        if (_blueBlock == null)
        {
            _blueBlock = new MaterialPropertyBlock();
        }
    }

    private void ApplyLightState()
    {
        float redIntensity = _isRedActive ? _activeEmissionIntensity : _idleEmissionIntensity;
        float blueIntensity = _isRedActive ? _idleEmissionIntensity : _activeEmissionIntensity;

        if (_redLightRenderer != null)
        {
            _redLightRenderer.GetPropertyBlock(_redBlock);
            _redBlock.SetColor(BaseColorId, _isRedActive ? RedBaseOn : RedBaseOff);
            _redBlock.SetColor(EmissionColorId, RedBaseOn * redIntensity);
            _redLightRenderer.SetPropertyBlock(_redBlock);
        }

        if (_blueLightRenderer != null)
        {
            _blueLightRenderer.GetPropertyBlock(_blueBlock);
            _blueBlock.SetColor(BaseColorId, _isRedActive ? BlueBaseOff : BlueBaseOn);
            _blueBlock.SetColor(EmissionColorId, BlueBaseOn * blueIntensity);
            _blueLightRenderer.SetPropertyBlock(_blueBlock);
        }
    }
}
