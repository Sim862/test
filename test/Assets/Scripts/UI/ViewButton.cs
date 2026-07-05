using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 개별 카메라 뷰 버튼 컴포넌트
/// IPointerHandler 인터페이스를 구현하여 마우스 이벤트를 직접 처리
/// </summary>
[RequireComponent(typeof(Button))]
public class ViewButton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("References")]
    [Tooltip("이 버튼의 인덱스 (0, 1, 2...)")]
    public int buttonIndex;

    [Tooltip("ViewButtonUI 매니저 참조")]
    public ViewButtonUI manager;

    [Header("UI Components (Auto-Find if null)")]
    [Tooltip("버튼 이미지 컴포넌트")]
    public Image buttonImage;

    [Tooltip("버튼 텍스트 컴포넌트")]
    public TextMeshProUGUI buttonText;

    [Header("State")]
    [Tooltip("현재 선택된 상태인지")]
    public bool isSelected = false;

    private Button button;

    private void Awake()
    {
        // Button 컴포넌트 가져오기
        button = GetComponent<Button>();

        // Image 자동 찾기
        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
            if (buttonImage == null)
            {
                Debug.LogWarning($"[ViewButton] Image component not found on {gameObject.name}");
            }
        }

        // TextMeshProUGUI 자동 찾기 (자식 포함)
        if (buttonText == null)
        {
            buttonText = GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText == null)
            {
                Debug.LogWarning($"[ViewButton] TextMeshProUGUI component not found on {gameObject.name} or its children");
            }
        }

        // 버튼 클릭 이벤트 설정
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnButtonClick);
        }
    }

    private void OnDestroy()
    {
        // 이벤트 정리
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
        }
    }

    /// <summary>
    /// 버튼 클릭 시 호출
    /// </summary>
    private void OnButtonClick()
    {
        if (manager != null)
        {
            manager.OnButtonClicked(buttonIndex);
        }
        else
        {
            Debug.LogError($"[ViewButton] Manager reference is null on {gameObject.name}");
        }
    }

    /// <summary>
    /// 마우스가 버튼 위에 올라왔을 때 (IPointerEnterHandler)
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (manager != null && !isSelected)
        {
            manager.OnButtonHoverEnter(buttonIndex);
        }
    }

    /// <summary>
    /// 마우스가 버튼에서 나갔을 때 (IPointerExitHandler)
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (manager != null && !isSelected)
        {
            manager.OnButtonHoverExit(buttonIndex);
        }
    }

    /// <summary>
    /// 버튼 스프라이트 변경
    /// </summary>
    public void SetSprite(Sprite sprite)
    {
        if (buttonImage != null && sprite != null)
        {
            buttonImage.sprite = sprite;
        }
    }

    /// <summary>
    /// 버튼 텍스트 색상 변경
    /// </summary>
    public void SetTextColor(Color color)
    {
        if (buttonText != null)
        {
            buttonText.color = color;
        }
    }

    /// <summary>
    /// 버튼 활성화/비활성화
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
        }
    }

    /// <summary>
    /// 선택 상태 설정
    /// </summary>
    public void SetSelected(bool selected)
    {
        isSelected = selected;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Inspector에서 값 변경 시 자동으로 컴포넌트 찾기
        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
        }

        if (buttonText == null)
        {
            buttonText = GetComponentInChildren<TextMeshProUGUI>();
        }

        if (button == null)
        {
            button = GetComponent<Button>();
        }
    }
#endif
}
