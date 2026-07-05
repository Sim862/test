using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class SimulationRecordManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject recordItemPrefab;
    public Transform contentContainer;
    public GameObject prevPageButton;
    public GameObject nextPageButton;
    public SimulationRecordPaginationManager paginationManager;

    [Header("Settings")]
    public int itemsPerPage = 5;

    [Header("Sprite Mapping")]
    [Tooltip("Ship 스프라이트 (small_fishing, medium_fishing)")]
    public Sprite[] shipSprites = new Sprite[2];

    [Tooltip("Time 스프라이트 (day, night)")]
    public Sprite[] timeSprites = new Sprite[2];

    [Tooltip("Weather 스프라이트 (clear, cloudy, rain, snow)")]
    public Sprite[] weatherSprites = new Sprite[4];

    [Tooltip("Wind Direction 스프라이트 (W, SW, S, SE, E, NE, N, NW)")]
    public Sprite[] windDirectionSprites = new Sprite[8];

    private SimulationRecordData recordData;
    private List<GameObject> currentPageItems = new List<GameObject>();
    private int currentPage = 0;
    private int totalPages = 0;

    private string jsonFilePath;

    // 한글 매핑
    private Dictionary<string, string> shipNames = new Dictionary<string, string>
    {
        {"small_fishing", "소형 어선"},
        {"medium_fishing", "중형 어선"}
    };

    private Dictionary<string, string> timeNames = new Dictionary<string, string>
    {
        {"day", "주간"},
        {"night", "야간"}
    };

    private Dictionary<string, string> weatherNames = new Dictionary<string, string>
    {
        {"clear", "맑음"},
        {"cloudy", "흐림"},
        {"rain", "비"},
        {"snow", "눈"}
    };

    private Dictionary<string, string> windDirectionNames = new Dictionary<string, string>
    {
        {"W", "서풍"},
        {"NW", "북서풍"},
        {"N", "북풍"},
        {"NE", "북동풍"},
        {"E", "동풍"},
        {"SE", "동남풍"},
        {"S", "남풍"},
        {"SW", "서남풍"}
    };

    private Dictionary<string, string> resultNames = new Dictionary<string, string>
    {
        {"success", "성공"},
        {"fail", "실패"}
    };

    private void Awake()
    {
        // GameObject가 비활성화 상태면 Awake가 실행되지 않으므로 OnEnable에서도 초기화
        jsonFilePath = Path.Combine(Application.persistentDataPath, "SimulationRecords.json");
    }

    private bool isInitialized = false;

    private void OnEnable()
    {
        // jsonFilePath 초기화 (Awake가 실행되지 않은 경우 대비)
        if (string.IsNullOrEmpty(jsonFilePath))
        {
            jsonFilePath = Path.Combine(Application.persistentDataPath, "SimulationRecords.json");
        }

        // recordData 초기화 (Awake가 실행되지 않은 경우 대비)
        if (recordData == null)
        {
            LoadRecords();
        }

        // 페이지 버튼 설정 (매번 호출하여 리스너 재등록)
        SetupPageButtons();

        // PaginationManager 설정 (처음 활성화될 때만)
        if (!isInitialized)
        {
            SetupPaginationManager();
            isInitialized = true;
        }

        // UI 갱신
        DisplayCurrentPage();
    }

    private void SetupPaginationManager()
    {
        if (paginationManager != null)
        {
            paginationManager.SetRecordManager(this);
        }
    }

    private void SetupPageButtons()
    {
        // Prev 버튼 설정
        if (prevPageButton != null)
        {
            // SimpleButton 확인
            SimpleButton simpleBtn = prevPageButton.GetComponent<SimpleButton>();
            if (simpleBtn != null)
            {
                simpleBtn.RemoveAllClickListeners();
                simpleBtn.AddClickListener(PreviousPage);
                Debug.Log("[SimulationRecordManager] PreviousPage 리스너 등록 완료 (SimpleButton)");
            }
            else
            {
                // 일반 Button
                Button btn = prevPageButton.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(PreviousPage);
                    Debug.Log("[SimulationRecordManager] PreviousPage 리스너 등록 완료 (Button)");
                }
                else
                {
                    Debug.LogWarning("[SimulationRecordManager] prevPageButton에 Button 또는 SimpleButton 컴포넌트가 없습니다!");
                }
            }
        }
        else
        {
            Debug.LogWarning("[SimulationRecordManager] prevPageButton이 null입니다!");
        }

        // Next 버튼 설정
        if (nextPageButton != null)
        {
            // SimpleButton 확인
            SimpleButton simpleBtn = nextPageButton.GetComponent<SimpleButton>();
            if (simpleBtn != null)
            {
                simpleBtn.RemoveAllClickListeners();
                simpleBtn.AddClickListener(NextPage);
                Debug.Log("[SimulationRecordManager] NextPage 리스너 등록 완료 (SimpleButton)");
            }
            else
            {
                // 일반 Button
                Button btn = nextPageButton.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(NextPage);
                    Debug.Log("[SimulationRecordManager] NextPage 리스너 등록 완료 (Button)");
                }
                else
                {
                    Debug.LogWarning("[SimulationRecordManager] nextPageButton에 Button 또는 SimpleButton 컴포넌트가 없습니다!");
                }
            }
        }
        else
        {
            Debug.LogWarning("[SimulationRecordManager] nextPageButton이 null입니다!");
        }
    }

    public void LoadRecords()
    {
        if (File.Exists(jsonFilePath))
        {
            string json = File.ReadAllText(jsonFilePath);
            recordData = JsonUtility.FromJson<SimulationRecordData>(json);

            // 기존 레코드 마이그레이션 (small → small_fishing, medium → medium_fishing)
            bool needsSave = false;
            foreach (var record in recordData.records)
            {
                if (record.ship == "small")
                {
                    record.ship = "small_fishing";
                    needsSave = true;
                }
                else if (record.ship == "medium")
                {
                    record.ship = "medium_fishing";
                    needsSave = true;
                }
            }

            // 마이그레이션이 발생했으면 저장
            if (needsSave)
            {
                SaveRecords();
                Debug.Log("[SimulationRecordManager] 기존 레코드를 새 형식으로 마이그레이션했습니다.");
            }
        }
        else
        {
            recordData = new SimulationRecordData();
        }

        CalculateTotalPages();
    }

    public void SaveRecords()
    {
        string json = JsonUtility.ToJson(recordData, true);
        File.WriteAllText(jsonFilePath, json);
    }

    private void CalculateTotalPages()
    {
        if (recordData.records.Count == 0)
        {
            totalPages = 1;
        }
        else
        {
            totalPages = Mathf.CeilToInt((float)recordData.records.Count / itemsPerPage);
        }
    }

    public void DisplayCurrentPage()
    {
        ClearCurrentPageItems();

        int startIndex = currentPage * itemsPerPage;
        int endIndex = Mathf.Min(startIndex + itemsPerPage, recordData.records.Count);

        for (int i = startIndex; i < endIndex; i++)
        {
            GameObject itemObj = Instantiate(recordItemPrefab, contentContainer);
            SimulationRecordItem item = itemObj.GetComponent<SimulationRecordItem>();

            if (item != null)
            {
                // i는 배열 인덱스(0부터), 표시는 1부터 시작
                item.Initialize(recordData.records[i], this, i + 1);
            }

            currentPageItems.Add(itemObj);
        }

        UpdatePageButtons();
        UpdatePaginationButtons();
    }

    private void ClearCurrentPageItems()
    {
        foreach (GameObject item in currentPageItems)
        {
            Destroy(item);
        }
        currentPageItems.Clear();
    }

    private void UpdatePageButtons()
    {
        if (prevPageButton != null)
        {
            BaseButton baseBtn = prevPageButton.GetComponent<BaseButton>();
            if (baseBtn != null)
            {
                baseBtn.SetInteractable(currentPage > 0);
                Debug.Log($"[SimulationRecordManager] PrevButton interactable: {currentPage > 0} (currentPage: {currentPage})");
            }
            else
            {
                Button btn = prevPageButton.GetComponent<Button>();
                if (btn != null)
                {
                    btn.interactable = (currentPage > 0);
                    Debug.Log($"[SimulationRecordManager] PrevButton interactable: {btn.interactable} (currentPage: {currentPage})");
                }
            }
        }

        if (nextPageButton != null)
        {
            BaseButton baseBtn = nextPageButton.GetComponent<BaseButton>();
            if (baseBtn != null)
            {
                baseBtn.SetInteractable(currentPage < totalPages - 1);
                Debug.Log($"[SimulationRecordManager] NextButton interactable: {currentPage < totalPages - 1} (currentPage: {currentPage}, totalPages: {totalPages})");
            }
            else
            {
                Button btn = nextPageButton.GetComponent<Button>();
                if (btn != null)
                {
                    btn.interactable = (currentPage < totalPages - 1);
                    Debug.Log($"[SimulationRecordManager] NextButton interactable: {btn.interactable} (currentPage: {currentPage}, totalPages: {totalPages})");
                }
            }
        }
    }

    private void UpdatePaginationButtons()
    {
        if (paginationManager != null)
        {
            paginationManager.UpdatePaginationButtons(totalPages, currentPage);
        }
    }

    public void PreviousPage()
    {
        Debug.Log($"[SimulationRecordManager] PreviousPage 호출됨 - currentPage: {currentPage}, totalPages: {totalPages}");
        if (currentPage > 0)
        {
            currentPage--;
            Debug.Log($"[SimulationRecordManager] 이전 페이지로 이동: {currentPage}");
            DisplayCurrentPage();
        }
        else
        {
            Debug.LogWarning("[SimulationRecordManager] 이미 첫 페이지입니다.");
        }
    }

    public void NextPage()
    {
        Debug.Log($"[SimulationRecordManager] NextPage 호출됨 - currentPage: {currentPage}, totalPages: {totalPages}");
        if (currentPage < totalPages - 1)
        {
            currentPage++;
            Debug.Log($"[SimulationRecordManager] 다음 페이지로 이동: {currentPage}");
            DisplayCurrentPage();
        }
        else
        {
            Debug.LogWarning("[SimulationRecordManager] 이미 마지막 페이지입니다.");
        }
    }

    public void GoToPage(int pageIndex)
    {
        if (pageIndex >= 0 && pageIndex < totalPages)
        {
            currentPage = pageIndex;
            DisplayCurrentPage();
        }
    }

    public void DeleteRecord(SimulationRecord record)
    {
        recordData.records.Remove(record);
        SaveRecords();
        CalculateTotalPages();

        // 현재 페이지가 범위를 벗어나면 조정
        if (currentPage >= totalPages && currentPage > 0)
        {
            currentPage = totalPages - 1;
        }

        DisplayCurrentPage();
    }

    public void ReplayRecord(SimulationRecord record)
    {
        Debug.Log($"[SimulationRecordManager] 재현 시작 - Ship: {GetKoreanShip(record.ship)}, Time: {GetKoreanTime(record.time)}, Weather: {GetKoreanWeather(record.weather)}, WindDirection: {GetKoreanWindDirection(record.windDirection)}");

        // SimulationSettings에 기록 데이터 복원
        if (SimulationSettings.Instance == null)
        {
            Debug.LogError("[SimulationRecordManager] SimulationSettings.Instance가 null입니다. 재현 불가.");
            return;
        }

        var settings = SimulationSettings.Instance;

        // Ship 복원 (small_fishing: 0, medium_fishing: 1)
        settings.shipType = record.ship == "small_fishing" ? 0 : 1;

        // Time 복원 (day: 0, night: 1)
        settings.timeIndex = record.time == "day" ? 0 : 1;

        // Weather 복원 (cloudy: 0 or 1, rain: 2, snow: 3)
        // 일단 cloudy는 0번으로 매핑
        if (record.weather == "clear")
            settings.weatherIndex = 0;
        else if (record.weather == "cloudy")
            settings.weatherIndex = 1;
        else if (record.weather == "rain")
            settings.weatherIndex = 2;
        else if (record.weather == "snow")
            settings.weatherIndex = 3;
        else
            settings.weatherIndex = 0;

        // Wind Direction 복원 (W:0, SW:1, S:2, SE:3, E:4, NE:5, N:6, NW:7)
        string[] windDirectionNames = { "W", "SW", "S", "SE", "E", "NE", "N", "NW" };
        settings.windDirection = System.Array.IndexOf(windDirectionNames, record.windDirection);
        if (settings.windDirection < 0)
            settings.windDirection = 0;

        // Wind Speed 복원 (표시값 m/s → 0~1 정규화)
        // 표시값: 0.1~14 m/s
        settings.windSpeed = Mathf.InverseLerp(0.1f, 14f, record.windSpeed);

        // Wave Height 복원 (표시값 m → 0~5 정규화)
        // 표시값: 0.1~3 m
        float normalizedWaveHeight = Mathf.InverseLerp(0.1f, 3f, record.waveHeight);
        settings.waveHeight = normalizedWaveHeight * 5f;

        // Fog Density 복원 (0~100% → 0~1)
        settings.fogDensity = record.fogWeight / 100f;

        Debug.Log($"[SimulationRecordManager] SimulationSettings 복원 완료 - windSpeed: {settings.windSpeed:F2}, waveHeight: {settings.waveHeight:F2}, fogDensity: {settings.fogDensity:F2}");

        // Ocean_02 씬 로드
        UnityEngine.SceneManagement.SceneManager.LoadScene("Ocean_02");
    }

    /// <summary>
    /// 새로운 레코드 추가 (Builder에서 호출)
    /// </summary>
    public void AddNewRecord(SimulationRecord newRecord)
    {
        // recordData 초기화 확인 (Canvas가 비활성화 상태일 수 있음)
        if (recordData == null)
        {
            if (string.IsNullOrEmpty(jsonFilePath))
            {
                jsonFilePath = Path.Combine(Application.persistentDataPath, "SimulationRecords.json");
            }
            LoadRecords();
        }

        // 최신 기록을 맨 앞에 추가
        recordData.records.Insert(0, newRecord);
        SaveRecords();
        CalculateTotalPages();

        // 첫 페이지로 이동 (최신 기록)
        currentPage = 0;

        // Canvas가 활성화된 상태에서만 DisplayCurrentPage 호출
        if (gameObject.activeInHierarchy)
        {
            DisplayCurrentPage();
        }
    }

    /// <summary>
    /// 새로운 레코드 빌더 생성
    /// </summary>
    public SimulationRecordBuilder CreateNewRecord()
    {
        return new SimulationRecordBuilder(this);
    }

    /// <summary>
    /// 현재 레코드 개수 반환
    /// </summary>
    public int GetRecordCount()
    {
        return recordData.records.Count;
    }

    // 한글 변환 메서드들
    public string GetKoreanShip(string ship)
    {
        return shipNames.ContainsKey(ship) ? shipNames[ship] : ship;
    }

    public string GetKoreanTime(string time)
    {
        return timeNames.ContainsKey(time) ? timeNames[time] : time;
    }

    public string GetKoreanWeather(string weather)
    {
        return weatherNames.ContainsKey(weather) ? weatherNames[weather] : weather;
    }

    public string GetKoreanWindDirection(string windDirection)
    {
        return windDirectionNames.ContainsKey(windDirection) ? windDirectionNames[windDirection] : windDirection;
    }

    public string GetKoreanResult(string result)
    {
        return resultNames.ContainsKey(result) ? resultNames[result] : result;
    }

    // 스프라이트 가져오기 메서드들
    public Sprite GetShipSprite(string ship)
    {
        switch (ship)
        {
            case "small_fishing": return shipSprites.Length > 0 ? shipSprites[0] : null;
            case "medium_fishing": return shipSprites.Length > 1 ? shipSprites[1] : null;
            default: return null;
        }
    }

    public Sprite GetTimeSprite(string time)
    {
        switch (time)
        {
            case "day": return timeSprites.Length > 0 ? timeSprites[0] : null;
            case "night": return timeSprites.Length > 1 ? timeSprites[1] : null;
            default: return null;
        }
    }

    public Sprite GetWeatherSprite(string weather)
    {
        switch (weather)
        {
            case "clear": return weatherSprites.Length > 0 ? weatherSprites[0] : null;
            case "cloudy": return weatherSprites.Length > 1 ? weatherSprites[1] : null;
            case "rain": return weatherSprites.Length > 2 ? weatherSprites[2] : null;
            case "snow": return weatherSprites.Length > 3 ? weatherSprites[3] : null;
            default: return null;
        }
    }

    public Sprite GetWindDirectionSprite(string windDirection)
    {
        switch (windDirection)
        {
            case "W": return windDirectionSprites.Length > 0 ? windDirectionSprites[0] : null;
            case "SW": return windDirectionSprites.Length > 1 ? windDirectionSprites[1] : null;
            case "S": return windDirectionSprites.Length > 2 ? windDirectionSprites[2] : null;
            case "SE": return windDirectionSprites.Length > 3 ? windDirectionSprites[3] : null;
            case "E": return windDirectionSprites.Length > 4 ? windDirectionSprites[4] : null;
            case "NE": return windDirectionSprites.Length > 5 ? windDirectionSprites[5] : null;
            case "N": return windDirectionSprites.Length > 6 ? windDirectionSprites[6] : null;
            case "NW": return windDirectionSprites.Length > 7 ? windDirectionSprites[7] : null;
            default: return null;
        }
    }
}
