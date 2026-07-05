using UnityEngine;
using System.Collections;
using KWS;

/// <summary>
/// SelectableButton 8개를 풍향으로 사용하여 KWS_Ocean WindRotation 제어
/// </summary>
public class WindDirectionController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("8개 풍향 버튼 매니저")]
    public SelectableButtonManager directionButtonManager;

    [Header("Wind Direction Settings")]
    [Tooltip("각 버튼 인덱스에 대응하는 풍향 (degree)")]
    public float[] windRotations = new float[8]
    {
        90f,
        135f,
        180f,
        225f,
        270f,
        315f,
        0f,
        45f,
    };

    private KWS_Ocean ocean;
    private bool isInitialized = false;

    void Start()
    {
        if (directionButtonManager == null)
        {
            Debug.LogError("[WindDirectionController] Button manager not assigned");
            return;
        }

        ocean = KWS_Ocean.Instance;

        if (ocean == null)
        {
            Debug.LogError("[WindDirectionController] KWS_Ocean not found");
            return;
        }

        StartCoroutine(LateStart());
    }

    void OnEnable()
    {
        // 버튼 매니저가 나중에 활성화될 경우를 대비
        if (directionButtonManager != null && !isInitialized)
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
            ? SimulationSettings.Instance.windDirection
            : 0;

        // 리스너 등록
        directionButtonManager.AddSelectionChangedListener(OnDirectionChanged);

        // 현재 선택이 SimulationSettings와 다르면 강제 변경
        if (directionButtonManager.SelectedIndex != initialIndex)
        {
            directionButtonManager.SetSelection(initialIndex, true);
        }

        // 풍향 적용
        ApplyWindRotation(initialIndex);

        isInitialized = true;
    }

    void OnDestroy()
    {
        if (directionButtonManager != null)
        {
            directionButtonManager.RemoveSelectionChangedListener(OnDirectionChanged);
        }
    }

    private void OnDirectionChanged(int newIndex, int prevIndex)
    {
        if (SimulationSettings.Instance != null)
        {
            SimulationSettings.Instance.windDirection = newIndex;
        }

        ApplyWindRotation(newIndex);
    }

    private void ApplyWindRotation(int index)
    {
        if (ocean == null || index < 0 || index >= windRotations.Length)
            return;

        ocean.WindRotation = windRotations[index];
        WaterSystem.ForceUpdateWaterSettings(WaterSystem.WaterSettingsCategory.Ocean);
    }

    public void SetWindDirection(int index)
    {
        if (directionButtonManager != null)
        {
            directionButtonManager.SetSelection(index);
        }
    }
}
