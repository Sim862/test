using System;
using System.Collections.Generic;

[Serializable]
public class SimulationRecord
{
    public string ship; // "small_fishing", "medium_fishing"
    public string time; // "day", "night"
    public string weather; // "clear", "cloudy", "rain", "snow"
    public string windDirection; // "W", "NW", "N", "NE", "E", "SE", "S", "SW"
    public float windSpeed; // 0.1~14
    public float waveHeight; // 0.1~3
    public float fogWeight; // 0~100
    public float elapsedTime;
    public string result; // "success", "fail"
    public string recordedTime; // "2025/10/10/FRI/12:05"
}
