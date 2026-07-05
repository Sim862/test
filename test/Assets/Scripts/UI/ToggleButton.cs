using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 토글 기능을 가진 버튼 컴포넌트
/// On/Off 상태를 가지며, ToggleButtonManager가 그룹 동작 제어
/// 단일 토글, 다중 토글, 최소 하나 선택 등 다양한 모드 지원
/// </summary>
public class ToggleButton : BaseButton
{
    #region Serialized Fields

    [Header("Toggle Button Settings")]
    [Tooltip("토글 인덱스 (매니저가 자동 할당)")]
    public int toggleIndex = 0;

    [Tooltip("매니저 참조 (자동 할당)")]
    public ToggleButtonManager manager;

    [Tooltip("현재 토글 상태 (On/Off)")]
    [SerializeField] private bool isOn = false;

    [Header("Toggle Events")]
    [Tooltip("토글 상태 변경 시 호출 (bool: isOn)")]
    [SerializeField] private UnityEvent<bool> onToggleChanged = new UnityEvent<bool>();

    #endregion

    #region Properties

    /// <summary>
    /// 현재 토글 상태
    /// </summary>
    public bool IsOn => isOn;

    #endregion

    #region BaseButton Implementation

    /// <summary>
    /// 버튼 클릭 시 호출
    /// </summary>
    protected override void OnButtonClick()
    {
        // 매니저가 있으면 매니저에게 알림
        if (manager != null)
        {
            manager.OnToggleButtonClicked(toggleIndex);
        }
        else
        {
            // 매니저가 없으면 독립적으로 토글
            SetToggle(!isOn);
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 토글 상태 설정
    /// </summary>
    public void SetToggle(bool value, bool silent = false)
    {
        if (isOn == value)
            return;

        isOn = value;

        // 상태에 따라 비주얼 업데이트
        if (isOn)
        {
            SetState(ButtonState.Selected);
        }
        else
        {
            SetState(ButtonState.Normal);
        }

        // 이벤트 호출 (silent가 false일 때만)
        if (!silent)
        {
            onToggleChanged?.Invoke(isOn);
        }
    }

    /// <summary>
    /// 토글 On
    /// </summary>
    public void TurnOn(bool silent = false)
    {
        SetToggle(true, silent);
    }

    /// <summary>
    /// 토글 Off
    /// </summary>
    public void TurnOff(bool silent = false)
    {
        SetToggle(false, silent);
    }

    /// <summary>
    /// 토글 반전
    /// </summary>
    public void Toggle(bool silent = false)
    {
        SetToggle(!isOn, silent);
    }

    /// <summary>
    /// 토글 이벤트 리스너 추가
    /// </summary>
    public void AddToggleListener(UnityAction<bool> action)
    {
        onToggleChanged.AddListener(action);
    }

    /// <summary>
    /// 토글 이벤트 리스너 제거
    /// </summary>
    public void RemoveToggleListener(UnityAction<bool> action)
    {
        onToggleChanged.RemoveListener(action);
    }

    #endregion

    #region Overrides

    protected override void OnDestroy()
    {
        base.OnDestroy();

        // UnityEvent 정리
        onToggleChanged.RemoveAllListeners();
    }

    /// <summary>
    /// PointerEnter 시 Selected 상태면 유지
    /// </summary>
    public override void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (!isOn && currentState != ButtonState.Disabled)
        {
            SetState(ButtonState.Hover);
        }
    }

    /// <summary>
    /// PointerExit 시 토글 상태에 따라 복원
    /// </summary>
    public override void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (!isOn && currentState != ButtonState.Disabled)
        {
            SetState(ButtonState.Normal);
        }
        else if (isOn)
        {
            SetState(ButtonState.Selected);
        }
    }

    #endregion

    #region Editor Only

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        // Inspector에서 isOn 상태 변경 시 비주얼 업데이트
        if (Application.isPlaying)
        {
            SetToggle(isOn, true);
        }
    }
#endif

    #endregion
}
