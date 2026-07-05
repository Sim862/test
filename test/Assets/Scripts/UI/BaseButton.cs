using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 모든 버튼의 베이스 추상 클래스
/// 공통 기능: Sprite/Color 상태 관리, 이벤트 처리, UI 컴포넌트 참조
/// </summary>
[RequireComponent(typeof(Button))]
public abstract class BaseButton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    #region Serialized Fields

    [Header("UI Components (Auto-Find if null)")]
    [Tooltip("버튼 배경 이미지 컴포넌트")]
    [SerializeField] protected Image buttonImage;

    [Tooltip("버튼 텍스트 컴포넌트 (옵션)")]
    [SerializeField] protected TextMeshProUGUI buttonText;

    [Tooltip("버튼 아이콘 이미지 컴포넌트 (옵션)")]
    [SerializeField] protected Image iconImage;

    [Header("Sprite States")]
    [Tooltip("일반 상태 스프라이트")]
    [SerializeField] protected Sprite normalSprite;

    [Tooltip("호버 상태 스프라이트")]
    [SerializeField] protected Sprite hoverSprite;

    [Tooltip("선택됨 상태 스프라이트 (사용하는 버튼만)")]
    [SerializeField] protected Sprite selectedSprite;

    [Tooltip("비활성화 상태 스프라이트")]
    [SerializeField] protected Sprite disabledSprite;

    [Header("Icon Sprite States (Optional)")]
    [Tooltip("일반 상태 아이콘 스프라이트")]
    [SerializeField] protected Sprite normalIconSprite;

    [Tooltip("호버 상태 아이콘 스프라이트")]
    [SerializeField] protected Sprite hoverIconSprite;

    [Tooltip("선택됨 상태 아이콘 스프라이트")]
    [SerializeField] protected Sprite selectedIconSprite;

    [Tooltip("비활성화 상태 아이콘 스프라이트")]
    [SerializeField] protected Sprite disabledIconSprite;

    [Header("Text Color States (Optional)")]
    [Tooltip("일반 상태 텍스트 색상")]
    [SerializeField] protected Color normalTextColor = Color.white;

    [Tooltip("호버 상태 텍스트 색상")]
    [SerializeField] protected Color hoverTextColor = Color.gray;

    [Tooltip("선택됨 상태 텍스트 색상 (사용하는 버튼만)")]
    [SerializeField] protected Color selectedTextColor = Color.black;

    [Tooltip("비활성화 상태 텍스트 색상")]
    [SerializeField] protected Color disabledTextColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);

    [Header("Icon Color States (Optional)")]
    [Tooltip("일반 상태 아이콘 색상")]
    [SerializeField] protected Color normalIconColor = Color.white;

    [Tooltip("호버 상태 아이콘 색상")]
    [SerializeField] protected Color hoverIconColor = Color.white;

    [Tooltip("선택됨 상태 아이콘 색상")]
    [SerializeField] protected Color selectedIconColor = Color.white;

    [Tooltip("비활성화 상태 아이콘 색상")]
    [SerializeField] protected Color disabledIconColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);

    #endregion

    #region Protected Fields

    protected Button button;

    [Header("Current State (Read Only)")]
    [SerializeField, Tooltip("현재 버튼 상태 (읽기 전용)")]
    protected ButtonState currentState = ButtonState.Normal;

    #endregion

    #region Button States Enum

    /// <summary>
    /// 버튼 상태 열거형
    /// </summary>
    public enum ButtonState
    {
        Normal,
        Hover,
        Selected,
        Disabled
    }

    #endregion

    #region Unity Lifecycle

    protected virtual void Awake()
    {
        // Button 컴포넌트 가져오기
        button = GetComponent<Button>();

        // Image 자동 찾기 (배경)
        if (buttonImage == null)
        {
            buttonImage = GetComponent<Image>();
            if (buttonImage == null)
            {
                Debug.LogWarning($"[BaseButton] Image component not found on {gameObject.name}");
            }
        }

        // TextMeshProUGUI 자동 찾기 (자식 포함)
        if (buttonText == null)
        {
            buttonText = GetComponentInChildren<TextMeshProUGUI>();
        }

        // Icon Image 자동 찾기 (자식 중 "Icon"이라는 이름을 가진 GameObject에서 찾기)
        if (iconImage == null)
        {
            Transform iconTransform = transform.Find("Icon");
            if (iconTransform != null)
            {
                iconImage = iconTransform.GetComponent<Image>();
            }

            // "Icon"이라는 이름이 없으면 자식 중 첫 번째 Image 컴포넌트를 찾되, buttonImage와 다른 것
            if (iconImage == null)
            {
                Image[] childImages = GetComponentsInChildren<Image>();
                foreach (var img in childImages)
                {
                    if (img != buttonImage)
                    {
                        iconImage = img;
                        break;
                    }
                }
            }
        }

        // 버튼 클릭 이벤트 설정
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnButtonClick);
        }

        // 초기 상태 설정
        SetState(ButtonState.Normal);
    }

    protected virtual void OnDestroy()
    {
        // 이벤트 정리
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
        }
    }

    #endregion

    #region Pointer Events (IPointerHandler)

    /// <summary>
    /// 마우스가 버튼 위에 올라왔을 때
    /// </summary>
    public virtual void OnPointerEnter(PointerEventData eventData)
    {
        if (currentState != ButtonState.Selected && currentState != ButtonState.Disabled)
        {
            SetState(ButtonState.Hover);
        }
    }

    /// <summary>
    /// 마우스가 버튼에서 나갔을 때
    /// </summary>
    public virtual void OnPointerExit(PointerEventData eventData)
    {
        if (currentState != ButtonState.Selected && currentState != ButtonState.Disabled)
        {
            SetState(ButtonState.Normal);
        }
    }

    #endregion

    #region Abstract Methods

    /// <summary>
    /// 버튼 클릭 시 호출 (서브클래스에서 구현)
    /// </summary>
    protected abstract void OnButtonClick();

    #endregion

    #region Public Methods

    /// <summary>
    /// 버튼 상태 설정
    /// </summary>
    public virtual void SetState(ButtonState state)
    {
        currentState = state;
        UpdateVisuals();
    }

    /// <summary>
    /// 현재 버튼 상태 반환
    /// </summary>
    public ButtonState GetState()
    {
        return currentState;
    }

    /// <summary>
    /// 버튼이 Normal 상태인지 확인
    /// </summary>
    public bool IsNormal => currentState == ButtonState.Normal;

    /// <summary>
    /// 버튼이 Hover 상태인지 확인
    /// </summary>
    public bool IsHovered => currentState == ButtonState.Hover;

    /// <summary>
    /// 버튼이 Selected 상태인지 확인
    /// </summary>
    public bool IsSelected => currentState == ButtonState.Selected;

    /// <summary>
    /// 버튼이 Disabled 상태인지 확인
    /// </summary>
    public bool IsDisabled => currentState == ButtonState.Disabled;

    /// <summary>
    /// 버튼 활성화/비활성화
    /// </summary>
    public virtual void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
        }

        if (interactable)
        {
            if (currentState == ButtonState.Disabled)
            {
                SetState(ButtonState.Normal);
            }
        }
        else
        {
            SetState(ButtonState.Disabled);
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
    /// 버튼 텍스트 내용 변경
    /// </summary>
    public void SetText(string text)
    {
        if (buttonText != null)
        {
            buttonText.text = text;
        }
    }

    /// <summary>
    /// 아이콘 스프라이트 변경
    /// </summary>
    public void SetIconSprite(Sprite sprite)
    {
        if (iconImage != null && sprite != null)
        {
            iconImage.sprite = sprite;
        }
    }

    /// <summary>
    /// 아이콘 색상 변경
    /// </summary>
    public void SetIconColor(Color color)
    {
        if (iconImage != null)
        {
            iconImage.color = color;
        }
    }

    /// <summary>
    /// 아이콘 활성화/비활성화
    /// </summary>
    public void SetIconActive(bool active)
    {
        if (iconImage != null)
        {
            iconImage.gameObject.SetActive(active);
        }
    }

    /// <summary>
    /// 텍스트 활성화/비활성화
    /// </summary>
    public void SetTextActive(bool active)
    {
        if (buttonText != null)
        {
            buttonText.gameObject.SetActive(active);
        }
    }

    #endregion

    #region Protected Methods

    /// <summary>
    /// 현재 상태에 맞게 비주얼 업데이트
    /// </summary>
    protected virtual void UpdateVisuals()
    {
        switch (currentState)
        {
            case ButtonState.Normal:
                if (normalSprite != null) SetSprite(normalSprite);
                SetTextColor(normalTextColor);
                if (normalIconSprite != null) SetIconSprite(normalIconSprite);
                SetIconColor(normalIconColor);
                break;

            case ButtonState.Hover:
                if (hoverSprite != null) SetSprite(hoverSprite);
                SetTextColor(hoverTextColor);
                if (hoverIconSprite != null) SetIconSprite(hoverIconSprite);
                SetIconColor(hoverIconColor);
                break;

            case ButtonState.Selected:
                if (selectedSprite != null) SetSprite(selectedSprite);
                SetTextColor(selectedTextColor);
                if (selectedIconSprite != null) SetIconSprite(selectedIconSprite);
                SetIconColor(selectedIconColor);
                break;

            case ButtonState.Disabled:
                if (disabledSprite != null) SetSprite(disabledSprite);
                SetTextColor(disabledTextColor);
                if (disabledIconSprite != null) SetIconSprite(disabledIconSprite);
                SetIconColor(disabledIconColor);
                break;
        }
    }

    #endregion

    #region Editor Only

#if UNITY_EDITOR
    protected virtual void OnValidate()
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

        if (iconImage == null)
        {
            Transform iconTransform = transform.Find("Icon");
            if (iconTransform != null)
            {
                iconImage = iconTransform.GetComponent<Image>();
            }

            if (iconImage == null)
            {
                Image[] childImages = GetComponentsInChildren<Image>();
                foreach (var img in childImages)
                {
                    if (img != buttonImage)
                    {
                        iconImage = img;
                        break;
                    }
                }
            }
        }

        if (button == null)
        {
            button = GetComponent<Button>();
        }
    }
#endif

    #endregion
}
