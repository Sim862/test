using UnityEngine;
using Enviro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 날씨 프리셋 제어 (Clear Sky / Cloudy 2 / Rain / Snow)
/// 날씨 변경 시 Fog 원본 복원 및 새 날씨에 현재 Fog 적용
/// </summary>
public class WeatherController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("날씨 선택 버튼 매니저 (4개)")]
    public SelectableButtonManager weatherButtonManager;

    [Tooltip("EnvironmentController 참조 (Fog 설정값 가져오기)")]
    public EnvironmentController environmentController;

    [Header("Weather Settings")]
    [Tooltip("각 버튼 인덱스에 대응하는 날씨 프리셋 이름")]
    public string[] weatherPresetNames = new string[4]
    {
        "Cloudy 1",
        "Cloudy 2",
        "Rain",
        "Snow"
    };

    private Dictionary<EnviroWeatherType, FogBackup> fogBackups = new Dictionary<EnviroWeatherType, FogBackup>();

    private struct FogBackup
    {
        public float fogDensity;
        public float fogDensity2;
        public float scattering;
        public float extinction;
        public float anistropy;
    }

    private bool isInitialized = false;

    void Start()
    {
        if (weatherButtonManager == null)
        {
            Debug.LogError("[WeatherController] Button manager not assigned");
            return;
        }

        if (environmentController == null)
        {
            environmentController = FindObjectOfType<EnvironmentController>();
        }

        SaveAllWeatherFogBackups();

        StartCoroutine(LateStart());
    }

    void OnEnable()
    {
        // 버튼 매니저가 나중에 활성화될 경우를 대비
        if (weatherButtonManager != null && !isInitialized)
        {
            StartCoroutine(LateStart());
        }
    }

    private IEnumerator LateStart()
    {
        // 이미 초기화되었으면 스킵
        if (isInitialized)
            yield break;

        // 모든 Awake/Start 완료 대기
        yield return new WaitForEndOfFrame();

        int initialIndex = SimulationSettings.Instance != null
            ? SimulationSettings.Instance.weatherIndex
            : 0;

        // 리스너 등록
        weatherButtonManager.AddSelectionChangedListener(OnWeatherChanged);

        // 현재 선택이 SimulationSettings와 다르면 강제 변경
        if (weatherButtonManager.SelectedIndex != initialIndex)
        {
            weatherButtonManager.SetSelection(initialIndex, true);
        }

        // 환경 적용
        ApplyWeather(initialIndex);

        isInitialized = true;
    }

    void OnDestroy()
    {
        if (weatherButtonManager != null)
        {
            weatherButtonManager.RemoveSelectionChangedListener(OnWeatherChanged);
        }

        RestoreAllWeatherFogBackups();
    }

    private void SaveAllWeatherFogBackups()
    {
        if (EnviroManager.instance == null || EnviroManager.instance.Weather == null)
            return;

        var weatherModule = EnviroManager.instance.Weather;
        foreach (var weatherType in weatherModule.Settings.weatherTypes)
        {
            if (weatherType != null && !fogBackups.ContainsKey(weatherType))
            {
                fogBackups[weatherType] = new FogBackup
                {
                    fogDensity = weatherType.fogOverride.fogDensity,
                    fogDensity2 = weatherType.fogOverride.fogDensity2,
                    scattering = weatherType.fogOverride.scattering,
                    extinction = weatherType.fogOverride.extinction,
                    anistropy = weatherType.fogOverride.anistropy
                };
            }
        }
    }

    private void RestoreAllWeatherFogBackups()
    {
        foreach (var kvp in fogBackups)
        {
            if (kvp.Key != null)
            {
                kvp.Key.fogOverride.fogDensity = kvp.Value.fogDensity;
                kvp.Key.fogOverride.fogDensity2 = kvp.Value.fogDensity2;
                kvp.Key.fogOverride.scattering = kvp.Value.scattering;
                kvp.Key.fogOverride.extinction = kvp.Value.extinction;
                kvp.Key.fogOverride.anistropy = kvp.Value.anistropy;
            }
        }
    }

    private void OnWeatherChanged(int newIndex, int prevIndex)
    {
        if (SimulationSettings.Instance != null)
        {
            SimulationSettings.Instance.weatherIndex = newIndex;
        }

        RestorePreviousWeatherFog(prevIndex);
        ApplyWeather(newIndex);
        ApplyCurrentFogToNewWeather();
    }

    private void RestorePreviousWeatherFog(int weatherIndex)
    {
        if (weatherIndex < 0 || weatherIndex >= weatherPresetNames.Length)
            return;

        var weatherModule = EnviroManager.instance?.Weather;
        if (weatherModule == null)
            return;

        string presetName = weatherPresetNames[weatherIndex];
        foreach (var weatherType in weatherModule.Settings.weatherTypes)
        {
            if (weatherType != null && weatherType.name == presetName && fogBackups.ContainsKey(weatherType))
            {
                var backup = fogBackups[weatherType];
                weatherType.fogOverride.fogDensity = backup.fogDensity;
                weatherType.fogOverride.fogDensity2 = backup.fogDensity2;
                weatherType.fogOverride.scattering = backup.scattering;
                weatherType.fogOverride.extinction = backup.extinction;
                weatherType.fogOverride.anistropy = backup.anistropy;
                break;
            }
        }
    }

    private void ApplyWeather(int index)
    {
        if (index < 0 || index >= weatherPresetNames.Length)
            return;

        if (EnviroManager.instance == null || EnviroManager.instance.Weather == null)
        {
            Debug.LogError("[WeatherController] EnviroManager or Weather module not found");
            return;
        }

        string presetName = weatherPresetNames[index];
        EnviroManager.instance.Weather.ChangeWeather(presetName);
    }

    private void ApplyCurrentFogToNewWeather()
    {
        if (SimulationSettings.Instance == null)
            return;

        var targetWeather = EnviroManager.instance?.Weather?.targetWeatherType;
        if (targetWeather == null)
            return;

        float fogDensity = SimulationSettings.Instance.fogDensity;

        float fogLayer2Ratio = 0.7f;
        Vector2 scatteringRange = new Vector2(0f, 0.5f);

        if (environmentController != null)
        {
            fogLayer2Ratio = environmentController.fogLayer2Ratio;
            scatteringRange = environmentController.scatteringRange;
        }

        targetWeather.fogOverride.fogDensity = fogDensity;
        targetWeather.fogOverride.fogDensity2 = fogDensity * fogLayer2Ratio;
        targetWeather.fogOverride.scattering = Mathf.Lerp(scatteringRange.x, scatteringRange.y, fogDensity);
    }

    public void SetWeather(int index)
    {
        if (weatherButtonManager != null)
        {
            weatherButtonManager.SetSelection(index);
        }
    }
}
