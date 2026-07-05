using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SimulationRecordDummyGenerator : MonoBehaviour
{
    [Header("Settings")]
    public int numberOfRecords = 15;

    private string[] ships = { "small_fishing", "medium_fishing" };
    private string[] times = { "day", "night" };
    private string[] weathers = { "clear", "cloudy", "rain", "snow" };
    private string[] windDirections = { "W", "NW", "N", "NE", "E", "SE", "S", "SW" };
    private string[] results = { "success", "fail" };
    private string[] weekdays = { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" };

    [ContextMenu("Generate Dummy Data")]
    public void GenerateDummyData()
    {
        SimulationRecordData data = new SimulationRecordData();

        for (int i = 0; i < numberOfRecords; i++)
        {
            SimulationRecord record = new SimulationRecord
            {
                ship = ships[UnityEngine.Random.Range(0, ships.Length)],
                time = times[UnityEngine.Random.Range(0, times.Length)],
                weather = weathers[UnityEngine.Random.Range(0, weathers.Length)],
                windDirection = windDirections[UnityEngine.Random.Range(0, windDirections.Length)],
                windSpeed = UnityEngine.Random.Range(0.1f, 14f),
                waveHeight = UnityEngine.Random.Range(0.1f, 3f),
                fogWeight = UnityEngine.Random.Range(0f, 100f),
                elapsedTime = UnityEngine.Random.Range(60f, 600f),
                result = results[UnityEngine.Random.Range(0, results.Length)],
                recordedTime = GenerateRandomDateTime()
            };

            data.records.Add(record);
        }

        string json = JsonUtility.ToJson(data, true);
        string filePath = Path.Combine(Application.persistentDataPath, "SimulationRecords.json");
        File.WriteAllText(filePath, json);

        Debug.Log($"더미 데이터 생성 완료! {numberOfRecords}개 레코드가 생성되었습니다.");
        Debug.Log($"저장 경로: {filePath}");
    }

    private string GenerateRandomDateTime()
    {
        int year = UnityEngine.Random.Range(2024, 2026);
        int month = UnityEngine.Random.Range(1, 13);
        int day = UnityEngine.Random.Range(1, 29);
        int hour = UnityEngine.Random.Range(0, 24);
        int minute = UnityEngine.Random.Range(0, 60);

        string weekday = weekdays[UnityEngine.Random.Range(0, weekdays.Length)];

        return $"{year}/{month:D2}/{day:D2}/{weekday}/{hour:D2}:{minute:D2}";
    }

    [ContextMenu("Clear All Data")]
    public void ClearAllData()
    {
        string filePath = Path.Combine(Application.persistentDataPath, "SimulationRecords.json");

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            Debug.Log("모든 데이터가 삭제되었습니다.");
        }
        else
        {
            Debug.Log("삭제할 데이터가 없습니다.");
        }
    }

    [ContextMenu("Show File Path")]
    public void ShowFilePath()
    {
        string filePath = Path.Combine(Application.persistentDataPath, "SimulationRecords.json");
        Debug.Log($"JSON 파일 경로: {filePath}");
    }
}
