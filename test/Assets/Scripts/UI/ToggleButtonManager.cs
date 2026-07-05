using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

/// <summary>
/// ToggleButton 그룹을 관리하는 매니저
/// 단일 선택, 다중 선택, 최소 하나 선택 등 다양한 모드 지원
/// </summary>
public class ToggleButtonManager : ButtonManager<ToggleButton>
{
    #region Selection Mode Enum

    /// <summary>
    /// 토글 선택 모드
    /// </summary>
    public enum SelectionMode
    {
        /// <summary>
        /// 여러 개 선택 가능 (체크박스)
        /// </summary>
        Multiple,

        /// <summary>
        /// 하나만 선택 가능 (라디오 버튼)
        /// </summary>
        Single,

        /// <summary>
        /// 최소 하나는 선택되어야 함 (라디오 버튼 + 필수)
        /// </summary>
        AtLeastOne
    }

    #endregion

    #region Serialized Fields

    [Header("Toggle Group Settings")]
    [Tooltip("선택 모드")]
    [SerializeField] private SelectionMode selectionMode = SelectionMode.Multiple;

    [Tooltip("시작 시 선택할 버튼 인덱스들 (비어있으면 아무것도 선택 안함)")]
    [SerializeField] private List<int> initialSelectedIndices = new List<int>();

    [Header("Toggle Events")]
    [Tooltip("토글 상태 변경 시 호출 (int: toggleIndex, bool: isOn)")]
    [SerializeField] private UnityEvent<int, bool> onToggleChanged = new UnityEvent<int, bool>();

    [Tooltip("그룹 상태 변경 시 호출 (List<int>: 선택된 인덱스들)")]
    [SerializeField] private UnityEvent<List<int>> onGroupStateChanged = new UnityEvent<List<int>>();

    #endregion

    #region Private Fields

    private List<int> currentSelectedIndices = new List<int>();

    #endregion

    #region Properties

    /// <summary>
    /// 현재 선택된 버튼 인덱스들
    /// </summary>
    public List<int> SelectedIndices => new List<int>(currentSelectedIndices);

    /// <summary>
    /// 선택 모드
    /// </summary>
    public SelectionMode Mode => selectionMode;

    #endregion

    #region ButtonManager Implementation

    protected override void InitializeButtons()
    {
        Debug.Log($"[ToggleButtonManager] Initializing with {buttons.Count} buttons on {gameObject.name}");

        // 각 버튼에 매니저 참조 및 인덱스 설정
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] == null)
                continue;

            buttons[i].toggleIndex = i;
            buttons[i].manager = this;
        }

        // 초기 선택 상태 설정
        ApplyInitialSelection();
    }

    #endregion

    #region Public Methods - Toggle Control

    /// <summary>
    /// ToggleButton에서 클릭 시 호출
    /// </summary>
    public void OnToggleButtonClicked(int toggleIndex)
    {
        if (!IsValidIndex(toggleIndex))
        {
            Debug.LogWarning($"[ToggleButtonManager] Invalid toggle index: {toggleIndex}");
            return;
        }

        var toggleButton = buttons[toggleIndex];
        bool isCurrentlyOn = toggleButton.IsOn;

        switch (selectionMode)
        {
            case SelectionMode.Multiple:
                // 다중 선택: 자유롭게 토글
                ToggleButton(toggleIndex);
                break;

            case SelectionMode.Single:
                // 단일 선택: 다른 것 끄고 이것만 켜기
                if (!isCurrentlyOn)
                {
                    SetSingleSelection(toggleIndex);
                }
                else
                {
                    // 이미 켜진 것을 다시 클릭하면 끄기
                    DeselectAll();
                }
                break;

            case SelectionMode.AtLeastOne:
                // 최소 하나 선택: 다른 것 끄고 이것만 켜기 (끌 수 없음)
                if (!isCurrentlyOn)
                {
                    SetSingleSelection(toggleIndex);
                }
                // 이미 켜진 것을 다시 클릭해도 무시 (최소 하나는 켜져 있어야 함)
                break;
        }
    }

    /// <summary>
    /// 특정 버튼 토글
    /// </summary>
    public void ToggleButton(int toggleIndex, bool silent = false)
    {
        if (!IsValidIndex(toggleIndex))
            return;

        var toggleButton = buttons[toggleIndex];
        bool newState = !toggleButton.IsOn;

        SetButtonToggleState(toggleIndex, newState, silent);
    }

    /// <summary>
    /// 특정 버튼 On
    /// </summary>
    public void SetButtonOn(int toggleIndex, bool silent = false)
    {
        SetButtonToggleState(toggleIndex, true, silent);
    }

    /// <summary>
    /// 특정 버튼 Off
    /// </summary>
    public void SetButtonOff(int toggleIndex, bool silent = false)
    {
        SetButtonToggleState(toggleIndex, false, silent);
    }

    /// <summary>
    /// 하나만 선택 (나머지는 끄기)
    /// </summary>
    public void SetSingleSelection(int toggleIndex, bool silent = false)
    {
        // 모든 버튼 끄기
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] != null)
            {
                SetButtonToggleState(i, i == toggleIndex, silent);
            }
        }
    }

    /// <summary>
    /// 모든 버튼 선택 해제
    /// </summary>
    public void DeselectAll(bool silent = false)
    {
        // AtLeastOne 모드에서는 허용 안함
        if (selectionMode == SelectionMode.AtLeastOne && currentSelectedIndices.Count > 0)
        {
            Debug.LogWarning("[ToggleButtonManager] Cannot deselect all in AtLeastOne mode");
            return;
        }

        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] != null)
            {
                SetButtonToggleState(i, false, silent);
            }
        }
    }

    /// <summary>
    /// 모든 버튼 선택
    /// </summary>
    public void SelectAll(bool silent = false)
    {
        // Single이나 AtLeastOne 모드에서는 허용 안함
        if (selectionMode != SelectionMode.Multiple)
        {
            Debug.LogWarning("[ToggleButtonManager] Cannot select all in Single/AtLeastOne mode");
            return;
        }

        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] != null)
            {
                SetButtonToggleState(i, true, silent);
            }
        }
    }

    /// <summary>
    /// 특정 인덱스들만 선택
    /// </summary>
    public void SetSelection(List<int> indices, bool silent = false)
    {
        // 모드에 따라 검증
        if (selectionMode == SelectionMode.Single && indices.Count > 1)
        {
            Debug.LogWarning("[ToggleButtonManager] Cannot select multiple in Single mode");
            return;
        }

        if (selectionMode == SelectionMode.AtLeastOne && indices.Count == 0)
        {
            Debug.LogWarning("[ToggleButtonManager] Must select at least one in AtLeastOne mode");
            return;
        }

        // 모든 버튼 끄기
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] != null)
            {
                bool shouldBeOn = indices.Contains(i);
                SetButtonToggleState(i, shouldBeOn, silent);
            }
        }
    }

    #endregion

    #region Public Methods - Query

    /// <summary>
    /// 특정 버튼이 선택되어 있는지
    /// </summary>
    public bool IsButtonOn(int toggleIndex)
    {
        if (IsValidIndex(toggleIndex))
        {
            return buttons[toggleIndex].IsOn;
        }
        return false;
    }

    /// <summary>
    /// 선택된 버튼이 있는지
    /// </summary>
    public bool HasSelection()
    {
        return currentSelectedIndices.Count > 0;
    }

    /// <summary>
    /// 선택된 버튼 개수
    /// </summary>
    public int GetSelectedCount()
    {
        return currentSelectedIndices.Count;
    }

    #endregion

    #region Public Methods - Events

    /// <summary>
    /// 토글 변경 이벤트 리스너 추가
    /// </summary>
    public void AddToggleChangedListener(UnityAction<int, bool> action)
    {
        onToggleChanged.AddListener(action);
    }

    /// <summary>
    /// 그룹 상태 변경 이벤트 리스너 추가
    /// </summary>
    public void AddGroupStateChangedListener(UnityAction<List<int>> action)
    {
        onGroupStateChanged.AddListener(action);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// 버튼 토글 상태 설정 (내부 사용)
    /// </summary>
    private void SetButtonToggleState(int toggleIndex, bool isOn, bool silent)
    {
        if (!IsValidIndex(toggleIndex))
            return;

        var toggleButton = buttons[toggleIndex];
        bool previousState = toggleButton.IsOn;

        // 상태 변경
        toggleButton.SetToggle(isOn, silent);

        // 선택된 인덱스 리스트 업데이트
        if (isOn && !currentSelectedIndices.Contains(toggleIndex))
        {
            currentSelectedIndices.Add(toggleIndex);
        }
        else if (!isOn && currentSelectedIndices.Contains(toggleIndex))
        {
            currentSelectedIndices.Remove(toggleIndex);
        }

        // 이벤트 호출 (silent가 false이고 상태가 실제로 변경된 경우만)
        if (!silent && previousState != isOn)
        {
            onToggleChanged?.Invoke(toggleIndex, isOn);
            onGroupStateChanged?.Invoke(new List<int>(currentSelectedIndices));
        }
    }

    /// <summary>
    /// 초기 선택 상태 적용
    /// </summary>
    private void ApplyInitialSelection()
    {
        if (initialSelectedIndices.Count == 0)
        {
            // AtLeastOne 모드인데 초기 선택이 없으면 첫 번째 버튼 선택
            if (selectionMode == SelectionMode.AtLeastOne && buttons.Count > 0)
            {
                SetSingleSelection(0, true);
            }
            return;
        }

        // 모드에 따라 초기 선택 검증
        if (selectionMode == SelectionMode.Single && initialSelectedIndices.Count > 1)
        {
            Debug.LogWarning("[ToggleButtonManager] Single mode but multiple initial selections. Using first one.");
            SetSingleSelection(initialSelectedIndices[0], true);
            return;
        }

        // 초기 선택 적용
        SetSelection(initialSelectedIndices, true);
    }

    #endregion

    #region Overrides

    protected override void Cleanup()
    {
        base.Cleanup();

        onToggleChanged.RemoveAllListeners();
        onGroupStateChanged.RemoveAllListeners();
    }

    #endregion

    #region Editor Only

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        // Inspector에서 버튼 인덱스 자동 할당
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] != null)
            {
                buttons[i].toggleIndex = i;
                buttons[i].manager = this;
            }
        }
    }
#endif

    #endregion
}
