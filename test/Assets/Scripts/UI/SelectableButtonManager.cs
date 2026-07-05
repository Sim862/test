using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// SelectableButton 그룹을 관리하는 매니저
/// 라디오 버튼 방식: 한 번에 하나만 선택 가능
/// ViewButtonUI의 개선 버전 - 더 범용적으로 사용 가능
/// </summary>
public class SelectableButtonManager : ButtonManager<SelectableButton>
{
    #region Serialized Fields

    [Header("Selection Settings")]
    [Tooltip("시작 시 선택할 버튼 인덱스 (-1이면 선택 안함)")]
    [SerializeField] private int initialSelectedIndex = -1;

    [Tooltip("재클릭 시 선택 해제 가능 여부")]
    [SerializeField] private bool allowDeselect = false;

    [Header("Selection Events")]
    [Tooltip("선택 변경 시 호출 (int: newIndex, int: previousIndex)")]
    [SerializeField] private UnityEvent<int, int> onSelectionChanged = new UnityEvent<int, int>();

    #endregion

    #region Private Fields

    private int currentSelectedIndex = -1;

    #endregion

    #region Properties

    /// <summary>
    /// 현재 선택된 버튼 인덱스 (-1이면 선택 없음)
    /// </summary>
    public int SelectedIndex => currentSelectedIndex;

    /// <summary>
    /// 현재 선택된 버튼
    /// </summary>
    public SelectableButton SelectedButton
    {
        get
        {
            if (IsValidIndex(currentSelectedIndex))
            {
                return buttons[currentSelectedIndex];
            }
            return null;
        }
    }

    #endregion

    #region ButtonManager Implementation

    protected override void InitializeButtons()
    {
        // 각 버튼에 매니저 참조 및 인덱스 설정
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] == null)
                continue;

            buttons[i].buttonIndex = i;
            buttons[i].manager = this;

            // 초기 선택 해제
            buttons[i].SetSelected(false, true);
        }

        // 초기 선택 상태 설정
        if (initialSelectedIndex >= 0 && IsValidIndex(initialSelectedIndex))
        {
            SetSelection(initialSelectedIndex, true);
        }
    }

    #endregion

    #region Public Methods - Selection Control

    /// <summary>
    /// SelectableButton에서 클릭 시 호출
    /// </summary>
    public void OnSelectableButtonClicked(int buttonIndex)
    {
        if (!IsValidIndex(buttonIndex))
        {
            Debug.LogWarning($"[SelectableButtonManager] Invalid button index: {buttonIndex}");
            return;
        }

        // 이미 선택된 버튼 클릭 시
        if (currentSelectedIndex == buttonIndex)
        {
            if (allowDeselect)
            {
                // 선택 해제 허용
                DeselectAll();
            }
            else
            {
                // 선택 해제 불가 (무시)
                Debug.Log($"[SelectableButtonManager] Button {buttonIndex} is already selected and deselect is not allowed");
            }
            return;
        }

        // 새로운 버튼 선택
        SetSelection(buttonIndex);
    }

    /// <summary>
    /// 특정 버튼 선택 (나머지는 자동으로 해제)
    /// </summary>
    public void SetSelection(int buttonIndex, bool silent = false)
    {
        if (!IsValidIndex(buttonIndex))
        {
            Debug.LogWarning($"[SelectableButtonManager] Invalid button index: {buttonIndex}");
            return;
        }

        int previousIndex = currentSelectedIndex;

        // 이전에 선택된 버튼이 있으면 해제
        if (previousIndex >= 0 && IsValidIndex(previousIndex))
        {
            buttons[previousIndex].SetSelected(false, silent);
        }

        // 새로운 버튼 선택
        buttons[buttonIndex].SetSelected(true, silent);
        currentSelectedIndex = buttonIndex;

        // 이벤트 호출 (silent가 false이고 실제로 변경된 경우만)
        if (!silent && previousIndex != buttonIndex)
        {
            onSelectionChanged?.Invoke(buttonIndex, previousIndex);
        }
    }

    /// <summary>
    /// 모든 선택 해제
    /// </summary>
    public void DeselectAll(bool silent = false)
    {
        if (currentSelectedIndex < 0)
            return;

        int previousIndex = currentSelectedIndex;

        // 현재 선택된 버튼 해제
        if (IsValidIndex(currentSelectedIndex))
        {
            buttons[currentSelectedIndex].SetSelected(false, silent);
        }

        currentSelectedIndex = -1;

        // 이벤트 호출
        if (!silent)
        {
            onSelectionChanged?.Invoke(-1, previousIndex);
        }
    }

    /// <summary>
    /// 다음 버튼 선택
    /// </summary>
    public void SelectNext(bool wrap = true)
    {
        int nextIndex = currentSelectedIndex + 1;

        if (nextIndex >= buttons.Count)
        {
            if (wrap)
            {
                nextIndex = 0;
            }
            else
            {
                return;
            }
        }

        SetSelection(nextIndex);
    }

    /// <summary>
    /// 이전 버튼 선택
    /// </summary>
    public void SelectPrevious(bool wrap = true)
    {
        int previousIndex = currentSelectedIndex - 1;

        if (previousIndex < 0)
        {
            if (wrap)
            {
                previousIndex = buttons.Count - 1;
            }
            else
            {
                return;
            }
        }

        SetSelection(previousIndex);
    }

    /// <summary>
    /// 첫 번째 버튼 선택
    /// </summary>
    public void SelectFirst()
    {
        if (buttons.Count > 0)
        {
            SetSelection(0);
        }
    }

    /// <summary>
    /// 마지막 버튼 선택
    /// </summary>
    public void SelectLast()
    {
        if (buttons.Count > 0)
        {
            SetSelection(buttons.Count - 1);
        }
    }

    #endregion

    #region Public Methods - Query

    /// <summary>
    /// 특정 버튼이 선택되어 있는지
    /// </summary>
    public bool IsButtonSelected(int buttonIndex)
    {
        return currentSelectedIndex == buttonIndex;
    }

    /// <summary>
    /// 선택된 버튼이 있는지
    /// </summary>
    public bool HasSelection()
    {
        return currentSelectedIndex >= 0;
    }

    #endregion

    #region Public Methods - Events

    /// <summary>
    /// 선택 변경 이벤트 리스너 추가
    /// </summary>
    public void AddSelectionChangedListener(UnityAction<int, int> action)
    {
        onSelectionChanged.AddListener(action);
    }

    /// <summary>
    /// 선택 변경 이벤트 리스너 제거
    /// </summary>
    public void RemoveSelectionChangedListener(UnityAction<int, int> action)
    {
        onSelectionChanged.RemoveListener(action);
    }

    #endregion

    #region Overrides

    protected override void Cleanup()
    {
        base.Cleanup();

        onSelectionChanged.RemoveAllListeners();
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
                buttons[i].buttonIndex = i;
                buttons[i].manager = this;
            }
        }

        // 초기 선택 인덱스 검증
        if (initialSelectedIndex >= buttons.Count)
        {
            Debug.LogWarning($"[SelectableButtonManager] initialSelectedIndex ({initialSelectedIndex}) is out of range. Max index is {buttons.Count - 1}");
        }
    }
#endif

    #endregion
}
