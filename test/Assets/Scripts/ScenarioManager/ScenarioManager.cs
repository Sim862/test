using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 시나리오의 전체 흐름을 관리하는 메인 매니저
/// Forward/Backward 버튼을 통해 각 스텝을 순차적으로 진행
/// </summary>
public class ScenarioManager : MonoBehaviour
{
    [Header("시나리오 스텝 목록")]
    [Tooltip("시나리오의 모든 스텝들. 인덱스 0부터 순차 진행")]
    public List<ScenarioStep> steps = new List<ScenarioStep>();

    [Header("버튼 컨트롤러")]
    [Tooltip("Forward(앞으로) 버튼 컨트롤러")]
    public ScenarioNavigationButton forwardButton;

    [Tooltip("Backward(뒤로) 버튼 컨트롤러")]
    public ScenarioNavigationButton backwardButton;

    [Header("디버그 정보")]
    [Tooltip("현재 스텝 인덱스 (읽기 전용)")]
    [SerializeField] private int currentStepIndex = 0;

    [Tooltip("현재 이벤트 실행 중 여부 (읽기 전용)")]
    [SerializeField] private bool isExecuting = false;


    void Start()
    {
        Debug.Log($"[ScenarioManager] Start - 스텝 개수: {steps.Count}");

        // 초기 버튼 상태 설정
        UpdateButtonStates();
    }

    /// <summary>
    /// Forward 버튼 클릭 시 호출 (다음 스텝으로 진행)
    /// 버튼의 OnClick() 이벤트에 연결
    /// </summary>
    public void Forward()
    {
        Debug.Log($"[ScenarioManager] Forward 호출됨 - 현재 스텝: {currentStepIndex}, 실행 중: {isExecuting}");

        // 실행 중이거나 마지막 스텝이면 무시
        if (isExecuting)
        {
            Debug.LogWarning("[ScenarioManager] 이미 실행 중입니다.");
            return;
        }

        if (currentStepIndex >= steps.Count - 1)
        {
            Debug.LogWarning($"[ScenarioManager] 마지막 스텝입니다. (현재: {currentStepIndex}, 전체: {steps.Count})");
            return;
        }

        // 다음 스텝으로 이동
        currentStepIndex++;
        Debug.Log($"[ScenarioManager] 스텝 {currentStepIndex}로 이동: {steps[currentStepIndex].stepName}");

        // 해당 스텝의 forwardEvents 실행
        StartCoroutine(ExecuteForwardEvents());
    }

    /// <summary>
    /// Backward 버튼 클릭 시 호출 (이전 스텝으로 복귀)
    /// 버튼의 OnClick() 이벤트에 연결
    /// </summary>
    public void Backward()
    {
        Debug.Log($"[ScenarioManager] Backward 호출됨 - 현재 스텝: {currentStepIndex}, 실행 중: {isExecuting}");

        // 실행 중이거나 첫 스텝이면 무시
        if (isExecuting)
        {
            Debug.LogWarning("[ScenarioManager] 이미 실행 중입니다.");
            return;
        }

        if (currentStepIndex <= 0)
        {
            Debug.LogWarning($"[ScenarioManager] 첫 스텝입니다. (현재: {currentStepIndex})");
            return;
        }

        Debug.Log($"[ScenarioManager] 스텝 {currentStepIndex}의 Backward 이벤트 실행: {steps[currentStepIndex].stepName}");

        // 현재 스텝의 backwardEvents 실행 (이전 스텝으로 돌아가는 로직)
        StartCoroutine(ExecuteBackwardEvents());
    }

    /// <summary>
    /// 현재 스텝의 Forward 이벤트들을 순차적으로 실행
    /// </summary>
    private IEnumerator ExecuteForwardEvents()
    {
        isExecuting = true;
        UpdateButtonStates(); // 실행 중에는 모든 버튼 비활성화

        ScenarioStep currentStep = steps[currentStepIndex];
        Debug.Log($"[ScenarioManager] Forward 이벤트 실행 시작 - 이벤트 개수: {currentStep.forwardEvents.Count}");

        // Forward 이벤트 목록을 순회하며 실행
        int eventIndex = 0;
        foreach (ScenarioStepEvent stepEvent in currentStep.forwardEvents)
        {
            Debug.Log($"[ScenarioManager] 이벤트 {eventIndex} 실행: {stepEvent.eventDescription}");

            // 이벤트 실행
            if (stepEvent.eventToInvoke != null && stepEvent.eventToInvoke.GetPersistentEventCount() > 0)
            {
                stepEvent.eventToInvoke.Invoke();
                Debug.Log($"[ScenarioManager] 이벤트 {eventIndex} 실행 완료");
            }
            else
            {
                Debug.LogWarning($"[ScenarioManager] 이벤트 {eventIndex}에 연결된 메서드가 없습니다!");
            }

            // 대기 처리
            if (stepEvent.waitType == ScenarioStepEvent.WaitType.FixedDelay)
            {
                Debug.Log($"[ScenarioManager] {stepEvent.delayAfterEvent}초 대기");
                yield return new WaitForSeconds(stepEvent.delayAfterEvent);
            }
            else if (stepEvent.waitType == ScenarioStepEvent.WaitType.WaitForMethod)
            {
                Debug.Log($"[ScenarioManager] WaitForMethod - {stepEvent.delayAfterEvent}초 대기");
                yield return new WaitForSeconds(stepEvent.delayAfterEvent);
            }

            eventIndex++;
        }

        Debug.Log($"[ScenarioManager] Forward 이벤트 실행 완료");
        isExecuting = false;
        UpdateButtonStates(); // 실행 완료 후 버튼 상태 업데이트
    }

    /// <summary>
    /// 현재 스텝의 Backward 이벤트들을 순차적으로 실행한 후 이전 스텝으로 이동
    /// </summary>
    private IEnumerator ExecuteBackwardEvents()
    {
        isExecuting = true;
        UpdateButtonStates(); // 실행 중에는 모든 버튼 비활성화

        ScenarioStep currentStep = steps[currentStepIndex];
        Debug.Log($"[ScenarioManager] Backward 이벤트 실행 시작 - 이벤트 개수: {currentStep.backwardEvents.Count}");

        // 현재 스텝의 Backward 이벤트 목록을 순회하며 실행
        int eventIndex = 0;
        foreach (ScenarioStepEvent stepEvent in currentStep.backwardEvents)
        {
            Debug.Log($"[ScenarioManager] 이벤트 {eventIndex} 실행: {stepEvent.eventDescription}");

            // 이벤트 실행
            if (stepEvent.eventToInvoke != null && stepEvent.eventToInvoke.GetPersistentEventCount() > 0)
            {
                stepEvent.eventToInvoke.Invoke();
                Debug.Log($"[ScenarioManager] 이벤트 {eventIndex} 실행 완료");
            }
            else
            {
                Debug.LogWarning($"[ScenarioManager] 이벤트 {eventIndex}에 연결된 메서드가 없습니다!");
            }

            // 대기 처리
            if (stepEvent.waitType == ScenarioStepEvent.WaitType.FixedDelay)
            {
                Debug.Log($"[ScenarioManager] {stepEvent.delayAfterEvent}초 대기");
                yield return new WaitForSeconds(stepEvent.delayAfterEvent);
            }
            else if (stepEvent.waitType == ScenarioStepEvent.WaitType.WaitForMethod)
            {
                Debug.Log($"[ScenarioManager] WaitForMethod - {stepEvent.delayAfterEvent}초 대기");
                yield return new WaitForSeconds(stepEvent.delayAfterEvent);
            }

            eventIndex++;
        }

        // 이전 스텝으로 이동
        currentStepIndex--;
        Debug.Log($"[ScenarioManager] 스텝 {currentStepIndex}로 복귀: {steps[currentStepIndex].stepName}");

        Debug.Log($"[ScenarioManager] Backward 이벤트 실행 완료");
        isExecuting = false;
        UpdateButtonStates(); // 실행 완료 후 버튼 상태 업데이트
    }

    /// <summary>
    /// 현재 스텝 인덱스에 따라 Forward/Backward 버튼의 활성화 상태를 업데이트
    /// </summary>
    private void UpdateButtonStates()
    {
        if (forwardButton != null)
        {
            // 실행 중이거나 마지막 스텝이면 Forward 버튼 비활성화
            bool canGoForward = !isExecuting && currentStepIndex < steps.Count - 1;
            forwardButton.SetEnabled(canGoForward);
            Debug.Log($"[ScenarioManager] Forward 버튼 상태: {(canGoForward ? "활성화" : "비활성화")}");
        }
        else
        {
            Debug.LogWarning("[ScenarioManager] Forward 버튼이 할당되지 않았습니다!");
        }

        if (backwardButton != null)
        {
            // 실행 중이거나 첫 스텝이면 Backward 버튼 비활성화
            bool canGoBackward = !isExecuting && currentStepIndex > 0;
            backwardButton.SetEnabled(canGoBackward);
            Debug.Log($"[ScenarioManager] Backward 버튼 상태: {(canGoBackward ? "활성화" : "비활성화")}");
        }
        else
        {
            Debug.LogWarning("[ScenarioManager] Backward 버튼이 할당되지 않았습니다!");
        }
    }

    /// <summary>
    /// 디버그용: 현재 스텝 정보 출력
    /// </summary>
    public void PrintCurrentStepInfo()
    {
        if (currentStepIndex >= 0 && currentStepIndex < steps.Count)
        {
            Debug.Log($"현재 스텝: {currentStepIndex} - {steps[currentStepIndex].stepName}");
        }
        else
        {
            Debug.LogWarning("유효하지 않은 스텝 인덱스입니다.");
        }
    }
}
