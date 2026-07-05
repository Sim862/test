using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 카메라 뷰 전환 버튼 UI 매니저 (리팩토링 버전)
/// ViewButton 컴포넌트들을 관리하고 상태를 제어
/// </summary>
public class ViewButtonUI : MonoBehaviour
{
    [Header("Button References")]
    [SerializeField] private List<ViewButton> viewButtons = new List<ViewButton>();

    [Header("Sprite States (Shared)")]
    [SerializeField] private Sprite disabledSprite;    // 비활성화 상태
    [SerializeField] private Sprite selectedSprite;    // 선택됨 상태
    [SerializeField] private Sprite hoverSprite;       // 호버 상태

    [Header("TMP Color States (Shared)")]
    [SerializeField] private Color disabledTextColor = Color.white;
    [SerializeField] private Color selectedTextColor = Color.yellow;
    [SerializeField] private Color hoverTextColor = Color.gray;

    [Header("Camera Controller")]
    [SerializeField] private CameraViewController cameraController;

    private int currentSelectedIndex = -1;

    private void Awake()
    {
        InitializeButtons();
    }

    private void Start()
    {
        // CameraController 찾기
        if (cameraController == null)
        {
            cameraController = CameraViewController.Instance;
        }

        if (cameraController == null)
        {
            Debug.LogError("[ViewButtonUI] CameraViewController not found!");
            return;
        }

        // 카메라 뷰 변경 이벤트 구독
        cameraController.OnViewChanged.AddListener(OnCameraViewChanged);

        // 초기 선택 상태 설정
        if (cameraController.CurrentViewIndex >= 0)
        {
            UpdateButtonStates(cameraController.CurrentViewIndex);
        }
    }

    private void OnDestroy()
    {
        // 이벤트 구독 해제
        if (cameraController != null)
        {
            cameraController.OnViewChanged.RemoveListener(OnCameraViewChanged);
        }
    }

    /// <summary>
    /// 버튼 초기화
    /// </summary>
    private void InitializeButtons()
    {
        for (int i = 0; i < viewButtons.Count; i++)
        {
            var viewButton = viewButtons[i];

            if (viewButton == null)
            {
                Debug.LogWarning($"[ViewButtonUI] ViewButton at index {i} is null!");
                continue;
            }

            // 버튼 인덱스 및 매니저 참조 설정
            viewButton.buttonIndex = i;
            viewButton.manager = this;

            // 초기 스프라이트 및 텍스트 색상 설정
            viewButton.SetSprite(disabledSprite);
            viewButton.SetTextColor(disabledTextColor);
            viewButton.SetSelected(false);
        }
    }

    /// <summary>
    /// 버튼 클릭 시 ViewButton에서 호출
    /// </summary>
    public void OnButtonClicked(int buttonIndex)
    {
        if (buttonIndex < 0 || buttonIndex >= viewButtons.Count)
        {
            Debug.LogWarning($"[ViewButtonUI] Invalid button index: {buttonIndex}");
            return;
        }

        var viewButton = viewButtons[buttonIndex];

        // 이미 선택된 버튼이면 무시
        if (viewButton.isSelected)
        {
            Debug.Log($"[ViewButtonUI] Button {buttonIndex} is already selected");
            return;
        }

        // 카메라 뷰 전환 요청
        if (cameraController != null)
        {
            cameraController.SwitchToView(buttonIndex);
        }
        else
        {
            Debug.LogError("[ViewButtonUI] CameraController is null!");
        }
    }

    /// <summary>
    /// 버튼 호버 진입 시 ViewButton에서 호출
    /// </summary>
    public void OnButtonHoverEnter(int buttonIndex)
    {
        if (buttonIndex < 0 || buttonIndex >= viewButtons.Count)
            return;

        var viewButton = viewButtons[buttonIndex];

        // 선택된 상태가 아닐 때만 호버 효과 적용
        if (!viewButton.isSelected)
        {
            viewButton.SetSprite(hoverSprite);
            viewButton.SetTextColor(hoverTextColor);
        }
    }

    /// <summary>
    /// 버튼 호버 퇴출 시 ViewButton에서 호출
    /// </summary>
    public void OnButtonHoverExit(int buttonIndex)
    {
        if (buttonIndex < 0 || buttonIndex >= viewButtons.Count)
            return;

        var viewButton = viewButtons[buttonIndex];

        // 선택된 상태가 아닐 때만 일반 상태로 복구
        if (!viewButton.isSelected)
        {
            viewButton.SetSprite(disabledSprite);
            viewButton.SetTextColor(disabledTextColor);
        }
    }

    /// <summary>
    /// 카메라 뷰 변경 시 호출되는 콜백
    /// </summary>
    private void OnCameraViewChanged(int viewIndex)
    {
        UpdateButtonStates(viewIndex);
    }

    /// <summary>
    /// 버튼 상태 업데이트
    /// </summary>
    private void UpdateButtonStates(int selectedViewIndex)
    {
        currentSelectedIndex = selectedViewIndex;

        for (int i = 0; i < viewButtons.Count; i++)
        {
            var viewButton = viewButtons[i];

            if (viewButton == null)
                continue;

            if (i == selectedViewIndex)
            {
                // 선택된 상태
                viewButton.SetSelected(true);
                viewButton.SetSprite(selectedSprite);
                viewButton.SetTextColor(selectedTextColor);
                viewButton.SetInteractable(true); // 선택된 버튼도 클릭 가능 (재클릭은 무시)
            }
            else
            {
                // 비선택 상태
                viewButton.SetSelected(false);
                viewButton.SetSprite(disabledSprite);
                viewButton.SetTextColor(disabledTextColor);
                viewButton.SetInteractable(true);
            }
        }
    }

    /// <summary>
    /// 특정 버튼 활성화/비활성화
    /// </summary>
    public void SetButtonInteractable(int buttonIndex, bool interactable)
    {
        if (buttonIndex >= 0 && buttonIndex < viewButtons.Count)
        {
            viewButtons[buttonIndex].SetInteractable(interactable);
        }
    }

    /// <summary>
    /// 모든 버튼 활성화/비활성화
    /// </summary>
    public void SetAllButtonsInteractable(bool interactable)
    {
        foreach (var viewButton in viewButtons)
        {
            if (viewButton != null)
            {
                viewButton.SetInteractable(interactable);
            }
        }
    }

    /// <summary>
    /// 스프라이트 상태 설정 (런타임에서 변경 가능)
    /// </summary>
    public void SetSpriteStates(Sprite disabled, Sprite selected, Sprite hover)
    {
        disabledSprite = disabled;
        selectedSprite = selected;
        hoverSprite = hover;

        // 현재 상태 다시 적용
        UpdateButtonStates(currentSelectedIndex);
    }

    /// <summary>
    /// 텍스트 색상 상태 설정 (런타임에서 변경 가능)
    /// </summary>
    public void SetTextColorStates(Color disabled, Color selected, Color hover)
    {
        disabledTextColor = disabled;
        selectedTextColor = selected;
        hoverTextColor = hover;

        // 현재 상태 다시 적용
        UpdateButtonStates(currentSelectedIndex);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Inspector에서 값 변경 시 버튼 인덱스 자동 할당
        for (int i = 0; i < viewButtons.Count; i++)
        {
            if (viewButtons[i] != null)
            {
                viewButtons[i].buttonIndex = i;
                viewButtons[i].manager = this;
            }
        }
    }
#endif
}
