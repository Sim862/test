using UnityEngine;
using System.Collections;

/// <summary>
/// 선박 크기 제어 (소형 / 중형)
/// 실제 선박 교체는 인게임 로직에서 처리
/// </summary>
public class ShipController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("선박 선택 버튼 매니저 (2개: 소형/중형)")]
    public SelectableButtonManager shipButtonManager;

    [Header("Ship Settings")]
    [Tooltip("선박 타입 이름")]
    public string[] shipTypeNames = new string[2]
    {
        "Small",
        "Medium"
    };

    [Tooltip("인게임에서 비선택 버튼 비활성화 여부")]
    public bool disableNonSelectedInGame = false;

    private bool isInitialized = false;

    void Start()
    {
        if (shipButtonManager == null)
        {
            Debug.LogError("[ShipController] Button manager not assigned");
            return;
        }

        StartCoroutine(LateStart());
    }

    void OnEnable()
    {
        // 버튼 매니저가 나중에 활성화될 경우를 대비
        if (shipButtonManager != null && !isInitialized)
        {
            StartCoroutine(LateStart());
        }
    }

    private IEnumerator LateStart()
    {
        // 이미 초기화되었으면 스킵
        if (isInitialized)
            yield break;

        // 모든 Awake/Start 완료 대기
        yield return new WaitForEndOfFrame();

        int initialIndex = SimulationSettings.Instance != null
            ? SimulationSettings.Instance.shipType
            : 0;

        // 리스너 등록
        shipButtonManager.AddSelectionChangedListener(OnShipChanged);

        // 현재 선택이 SimulationSettings와 다르면 강제 변경
        if (shipButtonManager.SelectedIndex != initialIndex)
        {
            shipButtonManager.SetSelection(initialIndex, true);
        }

        // 인게임에서 비선택 버튼 비활성화
        if (disableNonSelectedInGame)
        {
            DisableNonSelectedButtons(initialIndex);
        }

        isInitialized = true;
    }

    void OnDestroy()
    {
        if (shipButtonManager != null)
        {
            shipButtonManager.RemoveSelectionChangedListener(OnShipChanged);
        }
    }

    private void OnShipChanged(int newIndex, int prevIndex)
    {
        if (SimulationSettings.Instance != null)
        {
            SimulationSettings.Instance.shipType = newIndex;
        }
    }

    public int GetShipType()
    {
        if (SimulationSettings.Instance != null)
        {
            return SimulationSettings.Instance.shipType;
        }
        return 0;
    }

    public string GetShipTypeName()
    {
        int index = GetShipType();
        if (index >= 0 && index < shipTypeNames.Length)
        {
            return shipTypeNames[index];
        }
        return shipTypeNames[0];
    }

    public void SetShip(int index)
    {
        if (shipButtonManager != null)
        {
            shipButtonManager.SetSelection(index);
        }
    }

    /// <summary>
    /// 선택되지 않은 버튼들을 비활성화 (인게임용)
    /// </summary>
    private void DisableNonSelectedButtons(int selectedIndex)
    {
        if (shipButtonManager == null)
        {
            return;
        }

        var buttons = shipButtonManager.GetButtons();
        if (buttons == null)
        {
            return;
        }

        for (int i = 0; i < buttons.Count; i++)
        {
            if (i != selectedIndex)
            {
                var button = buttons[i];
                if (button != null)
                {
                    button.SetInteractable(false);
                }
            }
        }

        Debug.Log($"[ShipController] 비선택 버튼들 비활성화 완료 (선택: {selectedIndex})");
    }
}
