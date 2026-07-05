using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 시뮬레이션 기록의 페이지네이션 버튼을 동적으로 관리
/// 현재 페이지를 중심으로 5개 버튼 표시
/// </summary>
public class SimulationRecordPaginationManager : MonoBehaviour
{
    [Header("Pagination Settings")]
    [Tooltip("페이지네이션 버튼 프리팹")]
    public GameObject paginationButtonPrefab;

    [Tooltip("버튼들이 생성될 컨테이너")]
    public Transform paginationContainer;

    [Tooltip("표시할 버튼 개수")]
    public int visibleButtonCount = 5;

    [Tooltip("SimulationRecordManager 참조")]
    [SerializeField] private SimulationRecordManager recordManager;

    private List<GameObject> paginationButtons = new List<GameObject>();
    private int currentSelectedPage = 0;
    private int totalPages = 0;

    /// <summary>
    /// 총 페이지 수에 맞춰 버튼 업데이트
    /// </summary>
    public void UpdatePaginationButtons(int newTotalPages, int currentPage)
    {
        totalPages = newTotalPages;
        currentSelectedPage = currentPage;

        // 표시할 페이지 범위 계산
        int startPage = CalculateStartPage();
        int endPage = Mathf.Min(startPage + visibleButtonCount - 1, totalPages - 1);

        // 필요한 버튼 개수 계산
        int requiredButtonCount = endPage - startPage + 1;

        // 버튼 개수 조정 (부족하면 생성, 많으면 삭제)
        AdjustButtonCount(requiredButtonCount);

        // 버튼 텍스트 및 선택 상태 업데이트
        for (int i = 0; i < requiredButtonCount; i++)
        {
            int pageIndex = startPage + i;
            UpdateButton(paginationButtons[i], pageIndex);
        }
    }

    /// <summary>
    /// 현재 페이지를 중심으로 시작 페이지 계산
    /// </summary>
    private int CalculateStartPage()
    {
        int halfVisible = visibleButtonCount / 2;

        // 현재 페이지가 중간에 오도록 계산
        int startPage = currentSelectedPage - halfVisible;

        // 시작 페이지가 0보다 작으면 0으로
        if (startPage < 0)
        {
            startPage = 0;
        }

        // 끝 페이지가 총 페이지를 넘어가면 조정
        int endPage = startPage + visibleButtonCount - 1;
        if (endPage >= totalPages)
        {
            startPage = Mathf.Max(0, totalPages - visibleButtonCount);
        }

        return startPage;
    }

    /// <summary>
    /// 버튼 개수 조정
    /// </summary>
    private void AdjustButtonCount(int requiredCount)
    {
        // 버튼이 부족하면 생성
        while (paginationButtons.Count < requiredCount)
        {
            CreateButton();
        }

        // 버튼이 많으면 비활성화
        for (int i = 0; i < paginationButtons.Count; i++)
        {
            paginationButtons[i].SetActive(i < requiredCount);
        }
    }

    /// <summary>
    /// 새 버튼 생성
    /// </summary>
    private void CreateButton()
    {
        if (paginationButtonPrefab == null || paginationContainer == null)
        {
            Debug.LogError("[SimulationRecordPaginationManager] paginationButtonPrefab 또는 paginationContainer가 null입니다.");
            return;
        }

        GameObject buttonObj = Instantiate(paginationButtonPrefab, paginationContainer);
        Button button = buttonObj.GetComponent<Button>();

        if (button != null)
        {
            int buttonIndex = paginationButtons.Count;
            button.onClick.AddListener(() => OnButtonClicked(buttonIndex));
        }

        paginationButtons.Add(buttonObj);
    }

    /// <summary>
    /// 버튼 텍스트 및 선택 상태 업데이트
    /// </summary>
    private void UpdateButton(GameObject buttonObj, int pageIndex)
    {
        // TMP 텍스트 업데이트
        TextMeshProUGUI tmpText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
        if (tmpText != null)
        {
            tmpText.text = (pageIndex + 1).ToString(); // 1부터 시작
        }

        // SelectableButton이 있으면 선택 상태 업데이트
        SelectableButton selectableButton = buttonObj.GetComponent<SelectableButton>();
        if (selectableButton != null)
        {
            selectableButton.SetSelected(pageIndex == currentSelectedPage, true);
        }
        else
        {
            // SelectableButton이 없으면 일반 Button의 interactable로 표시
            Button button = buttonObj.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = (pageIndex != currentSelectedPage);
            }
        }

        // 버튼에 페이지 인덱스 저장 (클릭 시 사용)
        ButtonPageData pageData = buttonObj.GetComponent<ButtonPageData>();
        if (pageData == null)
        {
            pageData = buttonObj.AddComponent<ButtonPageData>();
        }
        pageData.pageIndex = pageIndex;
    }

    /// <summary>
    /// 버튼 클릭 시 호출
    /// </summary>
    private void OnButtonClicked(int buttonIndex)
    {
        if (buttonIndex >= 0 && buttonIndex < paginationButtons.Count)
        {
            ButtonPageData pageData = paginationButtons[buttonIndex].GetComponent<ButtonPageData>();
            if (pageData != null && recordManager != null)
            {
                recordManager.GoToPage(pageData.pageIndex);
            }
        }
    }

    /// <summary>
    /// RecordManager 설정
    /// </summary>
    public void SetRecordManager(SimulationRecordManager manager)
    {
        recordManager = manager;
    }

    /// <summary>
    /// 모든 버튼 정리
    /// </summary>
    public void ClearButtons()
    {
        foreach (GameObject button in paginationButtons)
        {
            Destroy(button);
        }
        paginationButtons.Clear();
    }

    private void OnDestroy()
    {
        ClearButtons();
    }
}

/// <summary>
/// 버튼에 페이지 인덱스를 저장하는 컴포넌트
/// </summary>
public class ButtonPageData : MonoBehaviour
{
    public int pageIndex;
}
