using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KWS;
using Enviro;

/// <summary>
/// 파고, 풍속, 안개 슬라이더를 통해 Ocean과 Fog 파라미터를 제어
/// </summary>
public class EnvironmentController : MonoBehaviour
{
    [Header("Sliders")]
    [Tooltip("풍속 슬라이더 (0~1)")]
    public Slider windSpeedSlider;

    [Tooltip("파고 슬라이더 (0~5)")]
    public Slider waveHeightSlider;

    [Tooltip("안개 슬라이더 (0~1)")]
    public Slider fogDensitySlider;

    [Header("Display Texts")]
    public TextMeshProUGUI windSpeedText;
    public TextMeshProUGUI waveHeightText;
    public TextMeshProUGUI fogDensityText;

    [Header("Display Ranges")]
    [Tooltip("풍속 표시 범위 (최소~최대)")]
    public Vector2 windSpeedDisplayRange = new Vector2(0.1f, 14f);

    [Tooltip("파고 표시 범위 (최소~최대)")]
    public Vector2 waveHeightDisplayRange = new Vector2(0.1f, 3f);

    [Tooltip("안개 표시 범위 (최소~최대)")]
    public Vector2 fogDensityDisplayRange = new Vector2(0f, 100f);

    [Header("Ocean Settings")]
    [Tooltip("WindSpeed 최소값")]
    public float minWindSpeed = 1.0f;

    [Tooltip("WindSpeed 최대값")]
    public float maxWindSpeed = 6.0f;

    [Tooltip("풍속의 WindSpeed 기여도 (0~1)")]
    [Range(0f, 1f)]
    public float windSpeedWeight = 0.2f;

    [Tooltip("파고의 WindSpeed 기여도 (0~1)")]
    [Range(0f, 1f)]
    public float waveHeightWeight = 0.8f;

    [Tooltip("WindTurbulence 범위 (최소~최대, 풍속 증가 시 감소)")]
    public Vector2 turbulenceRange = new Vector2(0.1f, 0.5f);

    [Tooltip("OceanFoamStrength 범위 (최소~최대)")]
    public Vector2 foamRange = new Vector2(0.3f, 0.5f);

    [Header("Fog Settings")]
    [Tooltip("fogDensity2 비율 (fogDensity 대비)")]
    [Range(0f, 1f)]
    public float fogLayer2Ratio = 0.7f;

    [Header("Fog Volumetrics")]
    [Tooltip("Scattering Intensity 범위 (0~0.5)")]
    public Vector2 scatteringRange = new Vector2(0f, 0.5f);

    private KWS_Ocean ocean;
    private EnviroFogModule fogModule;
    private readonly Dictionary<EnviroWeatherType, FogBackup> fogBackups = new Dictionary<EnviroWeatherType, FogBackup>();

    private struct FogBackup
    {
        public float fogDensity;
        public float fogDensity2;
        public float scattering;
    }

    void Start()
    {
        InitializeReferences();
        SaveOriginalFogValues();

        if (HasSliders())
            InitializeSliders();
        else
            ApplySavedValues();
    }

    private bool HasSliders()
    {
        return windSpeedSlider != null || waveHeightSlider != null || fogDensitySlider != null;
    }

    void OnDestroy()
    {
        if (windSpeedSlider != null)
            windSpeedSlider.onValueChanged.RemoveListener(OnWindSpeedChanged);
        if (waveHeightSlider != null)
            waveHeightSlider.onValueChanged.RemoveListener(OnWaveHeightChanged);
        if (fogDensitySlider != null)
            fogDensitySlider.onValueChanged.RemoveListener(OnFogDensityChanged);

        RestoreOriginalFogValues();
    }

    private void InitializeReferences()
    {
        ocean = KWS_Ocean.Instance;
        if (ocean == null)
        {
            Debug.LogError("[EnvironmentController] KWS_Ocean not found");
        }
        else if (ocean.WindZone != null)
        {
            ocean.WindZone = null;
        }

        if (EnviroManager.instance != null)
        {
            fogModule = EnviroManager.instance.Fog;
            if (fogModule == null)
                Debug.LogError("[EnvironmentController] EnviroFogModule not found");
        }
        else
        {
            Debug.LogError("[EnvironmentController] EnviroManager not found");
        }
    }

    private void SaveOriginalFogValues()
    {
        if (EnviroManager.instance == null || EnviroManager.instance.Weather == null) return;

        var weatherModule = EnviroManager.instance.Weather;
        foreach (var weatherType in weatherModule.Settings.weatherTypes)
        {
            if (weatherType != null && !fogBackups.ContainsKey(weatherType))
            {
                fogBackups[weatherType] = new FogBackup
                {
                    fogDensity = weatherType.fogOverride.fogDensity,
                    fogDensity2 = weatherType.fogOverride.fogDensity2,
                    scattering = weatherType.fogOverride.scattering
                };
            }
        }
    }

    private void RestoreOriginalFogValues()
    {
        foreach (var kvp in fogBackups)
        {
            if (kvp.Key != null)
            {
                kvp.Key.fogOverride.fogDensity = kvp.Value.fogDensity;
                kvp.Key.fogOverride.fogDensity2 = kvp.Value.fogDensity2;
                kvp.Key.fogOverride.scattering = kvp.Value.scattering;
            }
        }
    }

    private void InitializeSliders()
    {
        if (windSpeedSlider != null)
        {
            windSpeedSlider.minValue = 0f;
            windSpeedSlider.maxValue = 1f;
            float savedValue = SimulationSettings.Instance != null
                ? SimulationSettings.Instance.windSpeed
                : 0.5f;
            windSpeedSlider.value = savedValue;
            windSpeedSlider.onValueChanged.AddListener(OnWindSpeedChanged);
            OnWindSpeedChanged(savedValue);
        }

        if (waveHeightSlider != null)
        {
            waveHeightSlider.minValue = 0f;
            waveHeightSlider.maxValue = 5f;
            float savedValue = SimulationSettings.Instance != null
                ? SimulationSettings.Instance.waveHeight
                : 2.5f;
            waveHeightSlider.value = savedValue;
            waveHeightSlider.onValueChanged.AddListener(OnWaveHeightChanged);
            OnWaveHeightChanged(savedValue);
        }

        if (fogDensitySlider != null)
        {
            fogDensitySlider.minValue = 0f;
            fogDensitySlider.maxValue = 1f;
            float savedValue = SimulationSettings.Instance != null
                ? SimulationSettings.Instance.fogDensity
                : 0f;
            fogDensitySlider.value = savedValue;
            fogDensitySlider.onValueChanged.AddListener(OnFogDensityChanged);
            OnFogDensityChanged(savedValue);
        }
    }

    private void ApplySavedValues()
    {
        float windSpeed = SimulationSettings.Instance != null
            ? SimulationSettings.Instance.windSpeed
            : 0.5f;
        float waveHeight = SimulationSettings.Instance != null
            ? SimulationSettings.Instance.waveHeight
            : 2.5f;
        float fogDensity = SimulationSettings.Instance != null
            ? SimulationSettings.Instance.fogDensity
            : 0f;

        ApplyOceanDirect(windSpeed, waveHeight);
        ApplyFogDirect(fogDensity);
    }

    private void OnWindSpeedChanged(float value)
    {
        if (windSpeedText != null)
        {
            float displayValue = Mathf.Lerp(windSpeedDisplayRange.x, windSpeedDisplayRange.y, value / 1f);
            windSpeedText.text = displayValue.ToString("F0");
        }

        if (SimulationSettings.Instance != null)
        {
            SimulationSettings.Instance.windSpeed = value;
        }

        UpdateOceanParameters();
    }

    private void OnWaveHeightChanged(float value)
    {
        if (waveHeightText != null)
        {
            float displayValue = Mathf.Lerp(waveHeightDisplayRange.x, waveHeightDisplayRange.y, value / 5f);
            waveHeightText.text = displayValue.ToString("F1");
        }

        if (SimulationSettings.Instance != null)
        {
            SimulationSettings.Instance.waveHeight = value;
        }

        UpdateOceanParameters();
    }

    private void OnFogDensityChanged(float value)
    {
        if (fogDensityText != null)
        {
            float displayValue = Mathf.Lerp(fogDensityDisplayRange.x, fogDensityDisplayRange.y, value);
            fogDensityText.text = displayValue.ToString("F0");
        }

        if (SimulationSettings.Instance != null)
        {
            SimulationSettings.Instance.fogDensity = value;
        }

        UpdateFogParameters();
    }

    private void UpdateOceanParameters()
    {
        if (ocean == null) return;

        float windSpeed = windSpeedSlider != null ? windSpeedSlider.value : 0f;
        float waveHeight = waveHeightSlider != null ? waveHeightSlider.value : 0f;

        ApplyOceanDirect(windSpeed, waveHeight);
    }

    private void ApplyOceanDirect(float windSpeed, float waveHeight)
    {
        if (ocean == null)
        {
            Debug.LogWarning("[EnvironmentController] Ocean is null, cannot apply ocean settings");
            return;
        }

        float normalizedWindSpeed = windSpeed / 1f;
        float normalizedWaveHeight = waveHeight / 5f;

        float combinedWindSpeed = minWindSpeed + (normalizedWindSpeed * windSpeedWeight + normalizedWaveHeight * waveHeightWeight) * (maxWindSpeed - minWindSpeed);
        ocean.WindSpeed = Mathf.Clamp(combinedWindSpeed, minWindSpeed, maxWindSpeed);

        ocean.WindTurbulence = Mathf.Lerp(turbulenceRange.y, turbulenceRange.x, normalizedWindSpeed);
        ocean.OceanFoamStrength = Mathf.Lerp(foamRange.x, foamRange.y, normalizedWindSpeed);

        WaterSystem.ForceUpdateWaterSettings(WaterSystem.WaterSettingsCategory.Ocean);
    }

    private void UpdateFogParameters()
    {
        if (fogModule == null) return;

        float fogValue = fogDensitySlider != null ? fogDensitySlider.value : 0f;

        ApplyFogDirect(fogValue);
    }

    private void ApplyFogDirect(float fogValue)
    {
        if (fogModule == null) return;

        fogModule.Settings.fogDensity = fogValue;
        fogModule.Settings.fogDensity2 = fogValue * fogLayer2Ratio;

        float scattering = Mathf.Lerp(scatteringRange.x, scatteringRange.y, fogValue);
        fogModule.Settings.scattering = scattering;

        if (EnviroManager.instance.Weather != null && EnviroManager.instance.Weather.targetWeatherType != null)
        {
            EnviroManager.instance.Weather.targetWeatherType.fogOverride.fogDensity = fogValue;
            EnviroManager.instance.Weather.targetWeatherType.fogOverride.fogDensity2 = fogValue * fogLayer2Ratio;
            EnviroManager.instance.Weather.targetWeatherType.fogOverride.scattering = scattering;
        }
    }

    public void SetWaveHeight(float value)
    {
        if (waveHeightSlider != null)
            waveHeightSlider.value = Mathf.Clamp(value, 0f, 5f);
    }

    public void SetWindSpeed(float value)
    {
        if (windSpeedSlider != null)
            windSpeedSlider.value = Mathf.Clamp01(value);
    }

    public void SetFogDensity(float value)
    {
        if (fogDensitySlider != null)
            fogDensitySlider.value = Mathf.Clamp01(value);
    }
}
