using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimulationRecordItem : MonoBehaviour
{
    [Header("Text References")]
    public TextMeshProUGUI indexText;
    public TextMeshProUGUI shipText;
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI weatherText;
    public TextMeshProUGUI windDirectionText;
    public TextMeshProUGUI windSpeedText;
    public TextMeshProUGUI waveHeightText;
    public TextMeshProUGUI fogWeightText;
    public TextMeshProUGUI elapsedTimeText;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI recordedTimeText;

    [Header("Sprite References")]
    public Image shipSprite;
    public Image timeSprite;
    public Image weatherSprite;
    public Image windDirectionSprite;

    [Header("Buttons")]
    public Button replayButton;
    public Button deleteButton;

    public SimulationRecord record;
    private SimulationRecordManager manager;
    private int displayIndex;

    public void Initialize(SimulationRecord recordData, SimulationRecordManager recordManager, int index)
    {
        record = recordData;
        manager = recordManager;
        displayIndex = index;

        UpdateUI();
        SetupButtons();
    }

    private void UpdateUI()
    {
        // 텍스트 업데이트
        if (indexText != null)
        {
            // 99 이상은 01부터 다시 표기 (두 자리 제한)
            int wrappedIndex = displayIndex % 100;
            indexText.text = wrappedIndex.ToString("D2");
        }

        if (shipText != null)
            shipText.text = manager.GetKoreanShip(record.ship);

        if (timeText != null)
            timeText.text = manager.GetKoreanTime(record.time);

        if (weatherText != null)
            weatherText.text = manager.GetKoreanWeather(record.weather);

        if (windDirectionText != null)
            windDirectionText.text = manager.GetKoreanWindDirection(record.windDirection);

        if (windSpeedText != null)
            windSpeedText.text = $"{Mathf.RoundToInt(record.windSpeed)}m/s";

        if (waveHeightText != null)
            waveHeightText.text = $"{record.waveHeight:F1}m";

        if (fogWeightText != null)
            fogWeightText.text = $"{record.fogWeight:F0}%";

        if (elapsedTimeText != null)
            elapsedTimeText.text = FormatElapsedTime(record.elapsedTime);

        if (resultText != null)
            resultText.text = manager.GetKoreanResult(record.result);

        if (recordedTimeText != null)
            recordedTimeText.text = FormatRecordedTime(record.recordedTime);

        // 스프라이트 업데이트
        UpdateSprites();
    }

    private string FormatElapsedTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60);
        int secs = Mathf.FloorToInt(seconds % 60);
        return $"{minutes:D2}:{secs:D2}";
    }

    private string FormatRecordedTime(string recordedTime)
    {
        // 입력 형식: "2025/10/10/FRI/12:05"
        // 출력 형식: "2025 / 10 / 10\nFRI / 12:42"

        string[] parts = recordedTime.Split('/');

        if (parts.Length >= 5)
        {
            string datePart = $"{parts[0]} / {parts[1]} / {parts[2]}";
            string timePart = $"{parts[3]} / {parts[4]}";
            return $"{datePart}\n{timePart}";
        }

        // 포맷이 잘못된 경우 원본 반환
        return recordedTime;
    }

    private void UpdateSprites()
    {
        // Ship 스프라이트
        if (shipSprite != null)
        {
            Sprite sprite = manager.GetShipSprite(record.ship);
            if (sprite != null)
                shipSprite.sprite = sprite;
        }

        // Time 스프라이트
        if (timeSprite != null)
        {
            Sprite sprite = manager.GetTimeSprite(record.time);
            if (sprite != null)
                timeSprite.sprite = sprite;
        }

        // Weather 스프라이트
        if (weatherSprite != null)
        {
            Sprite sprite = manager.GetWeatherSprite(record.weather);
            if (sprite != null)
                weatherSprite.sprite = sprite;
        }

        // Wind Direction 스프라이트
        if (windDirectionSprite != null)
        {
            Sprite sprite = manager.GetWindDirectionSprite(record.windDirection);
            if (sprite != null)
                windDirectionSprite.sprite = sprite;
        }
    }

    private void SetupButtons()
    {
        if (replayButton != null)
        {
            replayButton.onClick.RemoveAllListeners();
            replayButton.onClick.AddListener(OnReplayClicked);
        }

        if (deleteButton != null)
        {
            deleteButton.onClick.RemoveAllListeners();
            deleteButton.onClick.AddListener(OnDeleteClicked);
        }
    }

    private void OnReplayClicked()
    {
        manager.ReplayRecord(record);
    }

    private void OnDeleteClicked()
    {
        manager.DeleteRecord(record);
    }
}
