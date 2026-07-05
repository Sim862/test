using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// 시나리오의 Forward/Backward 버튼을 제어하는 유니크 컨트롤러
/// 스프라이트 기반으로 Hover, Clicked, Disabled 상태를 관리
/// ScenarioManager로부터 활성화/비활성화 신호를 받음
/// </summary>
[RequireComponent(typeof(Image))]
[RequireComponent(typeof(Button))]
public class ScenarioNavigationButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("버튼 배경 스프라이트")]
    [Tooltip("기본 상태 스프라이트")]
    public Sprite normalSprite;

    [Tooltip("마우스 호버 시 스프라이트")]
    public Sprite hoveredSprite;

    [Tooltip("클릭 중 스프라이트")]
    public Sprite clickedSprite;

    [Tooltip("비활성화 시 스프라이트")]
    public Sprite disabledSprite;

    [Header("버튼 아이콘 스프라이트")]
    [Tooltip("버튼 내부 아이콘 Image 컴포넌트 (자식 오브젝트)")]
    public Image iconImage;

    [Tooltip("기본 상태 아이콘")]
    public Sprite iconNormalSprite;

    [Tooltip("마우스 호버 시 아이콘")]
    public Sprite iconHoveredSprite;

    [Tooltip("클릭 중 아이콘")]
    public Sprite iconClickedSprite;

    [Tooltip("비활성화 시 아이콘")]
    public Sprite iconDisabledSprite;

    private Image buttonImage;
    private Button button;
    private bool isEnabled = true;
    private bool isHovered = false;
    private bool isPressed = false;


    void Awake()
    {
        buttonImage = GetComponent<Image>();
        button = GetComponent<Button>();
    }

    void Start()
    {
        UpdateSprite();
    }

    /// <summary>
    /// ScenarioManager가 호출하여 버튼 활성화/비활성화 상태를 설정
    /// </summary>
    /// <param name="enabled">true면 활성화, false면 비활성화</param>
    public void SetEnabled(bool enabled)
    {
        isEnabled = enabled;
        button.interactable = enabled;

        // 비활성화 시 호버/프레스 상태 초기화
        if (!enabled)
        {
            isHovered = false;
            isPressed = false;
        }

        UpdateSprite();
    }

    /// <summary>
    /// 현재 상태에 맞는 스프라이트로 업데이트 (배경 및 아이콘)
    /// </summary>
    private void UpdateSprite()
    {
        // 배경 스프라이트 업데이트
        if (!isEnabled && disabledSprite != null)
        {
            buttonImage.sprite = disabledSprite;
        }
        else if (isPressed && clickedSprite != null)
        {
            buttonImage.sprite = clickedSprite;
        }
        else if (isHovered && hoveredSprite != null)
        {
            buttonImage.sprite = hoveredSprite;
        }
        else if (normalSprite != null)
        {
            buttonImage.sprite = normalSprite;
        }

        // 아이콘 스프라이트 업데이트
        if (iconImage != null)
        {
            if (!isEnabled && iconDisabledSprite != null)
            {
                iconImage.sprite = iconDisabledSprite;
            }
            else if (isPressed && iconClickedSprite != null)
            {
                iconImage.sprite = iconClickedSprite;
            }
            else if (isHovered && iconHoveredSprite != null)
            {
                iconImage.sprite = iconHoveredSprite;
            }
            else if (iconNormalSprite != null)
            {
                iconImage.sprite = iconNormalSprite;
            }
        }
    }

    // === EventSystem 인터페이스 구현 ===

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isEnabled) return;

        isHovered = true;
        UpdateSprite();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isEnabled) return;

        isHovered = false;
        isPressed = false; // 마우스가 나가면 프레스 상태도 해제
        UpdateSprite();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isEnabled) return;

        isPressed = true;
        UpdateSprite();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isEnabled) return;

        isPressed = false;
        UpdateSprite();
    }
}
