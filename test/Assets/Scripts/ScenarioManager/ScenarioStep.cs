using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 시나리오의 각 단계(스텝)를 나타내는 클래스
/// Forward(앞으로) 및 Backward(뒤로) 이벤트를 각각 관리
/// </summary>
[System.Serializable]
public class ScenarioStep
{
    [Tooltip("스텝 이름 (디버그 및 인스펙터 가독성용)")]
    public string stepName = "New Step";

    [Header("Forward 이벤트")]
    [Tooltip("이 스텝으로 진입할 때(Forward) 순차적으로 실행될 이벤트 목록")]
    public List<ScenarioStepEvent> forwardEvents = new List<ScenarioStepEvent>();

    [Header("Backward 이벤트")]
    [Tooltip("이 스텝으로 돌아갈 때(Backward) 순차적으로 실행될 이벤트 목록")]
    public List<ScenarioStepEvent> backwardEvents = new List<ScenarioStepEvent>();
}
