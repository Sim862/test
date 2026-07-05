using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 그룹 내에서 선택 가능한 버튼 컴포넌트
/// SelectableButtonManager가 라디오 버튼처럼 관리 (한 번에 하나만 선택)
/// ViewButton의 개선 버전 - 더 범용적으로 사용 가능
/// </summary>
public class SelectableButton : BaseButton
{
    #region Serialized Fields

    [Header("Selectable Button Settings")]
    [Tooltip("버튼 인덱스 (매니저가 자동 할당)")]
    public int buttonIndex = 0;

    [Tooltip("매니저 참조 (자동 할당)")]
    public SelectableButtonManager manager;

    [Tooltip("현재 선택된 상태인지")]
    [SerializeField] private bool isSelected = false;

    [Header("Selection Events")]
    [Tooltip("선택 상태 변경 시 호출 (bool: isSelected)")]
    [SerializeField] private UnityEvent<bool> onSelectionChanged = new UnityEvent<bool>();

    #endregion

    #region Properties

    /// <summary>
    /// 현재 선택된 상태
    /// </summary>
    public bool IsSelected => isSelected;

    #endregion

    #region BaseButton Implementation

    /// <summary>
    /// 버튼 클릭 시 호출
    /// </summary>
    protected override void OnButtonClick()
    {
        // 이미 선택된 버튼이면 무시 (재클릭 방지)
        if (isSelected)
        {
            return;
        }

        // 매니저가 있으면 매니저에게 알림
        if (manager != null)
        {
            manager.OnSelectableButtonClicked(buttonIndex);
        }
        else
        {
            // 매니저가 없으면 독립적으로 선택
            SetSelected(true);
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 선택 상태 설정
    /// </summary>
    public void SetSelected(bool selected, bool silent = false)
    {
        if (isSelected == selected)
            return;

        isSelected = selected;

        // 상태에 따라 비주얼 업데이트
        if (isSelected)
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
            onSelectionChanged?.Invoke(isSelected);
        }
    }

    /// <summary>
    /// 선택
    /// </summary>
    public void Select(bool silent = false)
    {
        SetSelected(true, silent);
    }

    /// <summary>
    /// 선택 해제
    /// </summary>
    public void Deselect(bool silent = false)
    {
        SetSelected(false, silent);
    }

    /// <summary>
    /// 선택 이벤트 리스너 추가
    /// </summary>
    public void AddSelectionListener(UnityAction<bool> action)
    {
        onSelectionChanged.AddListener(action);
    }

    /// <summary>
    /// 선택 이벤트 리스너 제거
    /// </summary>
    public void RemoveSelectionListener(UnityAction<bool> action)
    {
        onSelectionChanged.RemoveListener(action);
    }

    #endregion

    #region Overrides

    protected override void OnDestroy()
    {
        base.OnDestroy();

        // UnityEvent 정리
        onSelectionChanged.RemoveAllListeners();
    }

    /// <summary>
    /// PointerEnter 시 Selected 상태면 유지
    /// </summary>
    public override void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (!isSelected && currentState != ButtonState.Disabled)
        {
            SetState(ButtonState.Hover);
        }
    }

    /// <summary>
    /// PointerExit 시 선택 상태에 따라 복원
    /// </summary>
    public override void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (!isSelected && currentState != ButtonState.Disabled)
        {
            SetState(ButtonState.Normal);
        }
        else if (isSelected)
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

        // Inspector에서 isSelected 상태 변경 시 비주얼 업데이트
        if (Application.isPlaying)
        {
            SetSelected(isSelected, true);
        }
    }
#endif

    #endregion
}
