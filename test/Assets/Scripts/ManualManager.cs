using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴얼 UI 관리 - 좌/우 버튼으로 이미지 슬라이드 형식으로 표시
/// </summary>
public class ManualManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("이미지를 표시할 Image 컴포넌트")]
    public Image contentImage;

    [Tooltip("이전 버튼")]
    public Button prevButton;

    [Tooltip("다음 버튼")]
    public Button nextButton;

    [Header("Manual Content")]
    [Tooltip("메뉴얼 이미지들 (순서대로)")]
    public Sprite[] manualSprites;

    private int currentIndex = 0;

    private void Start()
    {
        SetupButtons();
        DisplayCurrentPage();
    }

    /// <summary>
    /// 버튼 리스너 설정
    /// </summary>
    private void SetupButtons()
    {
        if (prevButton != null)
        {
            prevButton.onClick.AddListener(PreviousPage);
        }

        if (nextButton != null)
        {
            nextButton.onClick.AddListener(NextPage);
        }
    }

    /// <summary>
    /// 현재 페이지 이미지 표시
    /// </summary>
    private void DisplayCurrentPage()
    {
        if (contentImage == null)
        {
            Debug.LogError("[ManualManager] contentImage가 null입니다.");
            return;
        }

        if (manualSprites == null || manualSprites.Length == 0)
        {
            Debug.LogWarning("[ManualManager] manualSprites가 비어있습니다.");
            contentImage.sprite = null;
            UpdateButtons();
            return;
        }

        // 인덱스 범위 체크
        if (currentIndex < 0 || currentIndex >= manualSprites.Length)
        {
            currentIndex = 0;
        }

        // 이미지 업데이트
        contentImage.sprite = manualSprites[currentIndex];

        // 버튼 상태 업데이트
        UpdateButtons();
    }

    /// <summary>
    /// 버튼 활성화 상태 업데이트
    /// 순환 방식이므로 항상 활성화
    /// </summary>
    private void UpdateButtons()
    {
        // 순환 방식이므로 이미지가 있으면 항상 버튼 활성화
        bool hasSprites = (manualSprites != null && manualSprites.Length > 0);

        if (prevButton != null)
        {
            prevButton.interactable = hasSprites;
        }

        if (nextButton != null)
        {
            nextButton.interactable = hasSprites;
        }
    }

    /// <summary>
    /// 이전 페이지로 이동 (순환)
    /// </summary>
    public void PreviousPage()
    {
        if (manualSprites == null || manualSprites.Length == 0)
            return;

        currentIndex--;

        // 0보다 작아지면 마지막 페이지로 순환
        if (currentIndex < 0)
        {
            currentIndex = manualSprites.Length - 1;
        }

        DisplayCurrentPage();
    }

    /// <summary>
    /// 다음 페이지로 이동 (순환)
    /// </summary>
    public void NextPage()
    {
        if (manualSprites == null || manualSprites.Length == 0)
            return;

        currentIndex++;

        // 마지막을 넘어가면 첫 페이지로 순환
        if (currentIndex >= manualSprites.Length)
        {
            currentIndex = 0;
        }

        DisplayCurrentPage();
    }

    /// <summary>
    /// 특정 페이지로 이동
    /// </summary>
    public void GoToPage(int pageIndex)
    {
        if (pageIndex >= 0 && pageIndex < manualSprites.Length)
        {
            currentIndex = pageIndex;
            DisplayCurrentPage();
        }
    }

    /// <summary>
    /// 첫 페이지로 이동
    /// </summary>
    public void GoToFirstPage()
    {
        currentIndex = 0;
        DisplayCurrentPage();
    }

    /// <summary>
    /// 마지막 페이지로 이동
    /// </summary>
    public void GoToLastPage()
    {
        if (manualSprites != null && manualSprites.Length > 0)
        {
            currentIndex = manualSprites.Length - 1;
            DisplayCurrentPage();
        }
    }
}
