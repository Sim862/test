using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 시나리오 스텝 내에서 실행될 개별 이벤트
/// UnityEvent를 사용하여 인스펙터에서 오브젝트 > 메서드 형태로 설정 가능
/// </summary>
[System.Serializable]
public class ScenarioStepEvent
{
    [Tooltip("이벤트 설명 (디버그 및 인스펙터 가독성용)")]
    public string eventDescription = "New Event";

    [Tooltip("실행할 이벤트 (버튼 OnClick처럼 오브젝트 > 메서드 선택)")]
    public UnityEvent eventToInvoke = new UnityEvent();

    [Header("대기 설정")]
    [Tooltip("대기 방식: 고정 시간 대기 또는 메서드 완료 대기")]
    public WaitType waitType = WaitType.FixedDelay;

    [Tooltip("고정 대기 시간 (WaitType이 FixedDelay일 때 사용, 초 단위)")]
    public float delayAfterEvent = 0f;

    /// <summary>
    /// 이벤트 실행 후 대기 방식
    /// </summary>
    public enum WaitType
    {
        FixedDelay,      // 고정 시간만큼 대기
        WaitForMethod    // 메서드가 코루틴이면 완료될 때까지 대기
    }
}
