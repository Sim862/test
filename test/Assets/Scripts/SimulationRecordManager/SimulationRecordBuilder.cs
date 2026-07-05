using System;
using UnityEngine;

/// <summary>
/// SimulationRecord를 빌더 패턴으로 생성
/// GameManager 등에서 호출하여 데이터를 단계적으로 설정 가능
/// </summary>
public class SimulationRecordBuilder
{
    private SimulationRecord record;
    private SimulationRecordManager manager;

    public SimulationRecordBuilder(SimulationRecordManager recordManager)
    {
        manager = recordManager;
        record = new SimulationRecord();

        // 기본값 설정
        record.recordedTime = GetCurrentDateTime();
    }

    /// <summary>
    /// 현재 날짜/시간 자동 생성
    /// </summary>
    private string GetCurrentDateTime()
    {
        DateTime now = DateTime.Now;
        string[] weekdays = { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" };
        string weekday = weekdays[(int)now.DayOfWeek];

        return $"{now.Year}/{now.Month:D2}/{now.Day:D2}/{weekday}/{now.Hour:D2}:{now.Minute:D2}";
    }

    // Builder 메서드들
    public SimulationRecordBuilder SetShip(string ship)
    {
        record.ship = ship;
        return this;
    }

    public SimulationRecordBuilder SetTime(string time)
    {
        record.time = time;
        return this;
    }

    public SimulationRecordBuilder SetWeather(string weather)
    {
        record.weather = weather;
        return this;
    }

    public SimulationRecordBuilder SetWindDirection(string windDirection)
    {
        record.windDirection = windDirection;
        return this;
    }

    public SimulationRecordBuilder SetWindSpeed(float windSpeed)
    {
        record.windSpeed = windSpeed;
        return this;
    }

    public SimulationRecordBuilder SetWaveHeight(float waveHeight)
    {
        record.waveHeight = waveHeight;
        return this;
    }

    public SimulationRecordBuilder SetFogWeight(float fogWeight)
    {
        record.fogWeight = fogWeight;
        return this;
    }

    public SimulationRecordBuilder SetElapsedTime(float elapsedTime)
    {
        record.elapsedTime = elapsedTime;
        return this;
    }

    public SimulationRecordBuilder SetResult(string result)
    {
        record.result = result;
        return this;
    }

    /// <summary>
    /// 기록 시간 직접 설정 (선택적)
    /// </summary>
    public SimulationRecordBuilder SetRecordedTime(string recordedTime)
    {
        record.recordedTime = recordedTime;
        return this;
    }

    /// <summary>
    /// 빌드 완료 및 레코드 저장
    /// </summary>
    public SimulationRecord Build()
    {
        if (manager != null)
        {
            manager.AddNewRecord(record);
        }
        else
        {
            Debug.LogError("[SimulationRecordBuilder] SimulationRecordManager가 null입니다.");
        }

        return record;
    }

    /// <summary>
    /// 빌드만 하고 저장하지 않음 (데이터만 반환)
    /// </summary>
    public SimulationRecord BuildWithoutSave()
    {
        return record;
    }
}
