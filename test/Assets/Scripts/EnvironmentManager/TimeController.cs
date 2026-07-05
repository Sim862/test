using UnityEngine;
using Enviro;
using System.Collections;

/// <summary>
/// 주간/야간 시간 제어 (보간 적용)
/// </summary>
public class TimeController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("시간 선택 버튼 매니저 (2개: 주간/야간)")]
    public SelectableButtonManager timeButtonManager;

    [Header("Time Settings")]
    [Tooltip("각 버튼 인덱스에 대응하는 시간")]
    public float[] hours = new float[2]
    {
        13f,  // 인덱스 0: 주간 (13시)
        0f    // 인덱스 1: 야간 (0시)
    };

    [Tooltip("시간 보간 속도 (초)")]
    public float transitionDuration = 1f;

    private Coroutine transitionCoroutine;
    private bool isInitialized = false;

    void Start()
    {
        if (timeButtonManager == null)
        {
            Debug.LogError("[TimeController] Button manager not assigned");
            return;
        }

        StartCoroutine(LateStart());
    }

    void OnEnable()
    {
        // 버튼 매니저가 나중에 활성화될 경우를 대비
        if (timeButtonManager != null && !isInitialized)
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
            ? SimulationSettings.Instance.timeIndex
            : 0;

        // 리스너 등록
        timeButtonManager.AddSelectionChangedListener(OnTimeChanged);

        // 현재 선택이 SimulationSettings와 다르면 강제 변경
        if (timeButtonManager.SelectedIndex != initialIndex)
        {
            timeButtonManager.SetSelection(initialIndex, true);
        }

        // 시간 적용
        ApplyTimeImmediate(initialIndex);

        isInitialized = true;
    }

    void OnDestroy()
    {
        if (timeButtonManager != null)
        {
            timeButtonManager.RemoveSelectionChangedListener(OnTimeChanged);
        }
    }

    private void OnTimeChanged(int newIndex, int prevIndex)
    {
        if (SimulationSettings.Instance != null)
        {
            SimulationSettings.Instance.timeIndex = newIndex;
        }

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        transitionCoroutine = StartCoroutine(ApplyTimeWithTransition(prevIndex, newIndex));
    }

    private void ApplyTimeImmediate(int index)
    {
        if (index < 0 || index >= hours.Length)
            return;

        if (EnviroManager.instance != null && EnviroManager.instance.Time != null)
        {
            EnviroManager.instance.Time.SetTimeOfDay(hours[index]);
        }
    }

    private IEnumerator ApplyTimeWithTransition(int fromIndex, int toIndex)
    {
        if (toIndex < 0 || toIndex >= hours.Length)
            yield break;

        if (EnviroManager.instance == null || EnviroManager.instance.Time == null)
            yield break;

        float startHour = fromIndex >= 0 && fromIndex < hours.Length ? hours[fromIndex] : hours[toIndex];
        float targetHour = hours[toIndex];
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / transitionDuration;
            float currentHour = Mathf.Lerp(startHour, targetHour, t);
            EnviroManager.instance.Time.SetTimeOfDay(currentHour);
            yield return null;
        }

        EnviroManager.instance.Time.SetTimeOfDay(targetHour);
    }

    public void SetTime(int index)
    {
        if (timeButtonManager != null)
        {
            timeButtonManager.SetSelection(index);
        }
    }
}
