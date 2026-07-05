using UnityEngine;

/// <summary>
/// 시뮬레이션 설정 중앙 관리 (런타임 싱글톤)
/// </summary>
public class SimulationSettings : MonoBehaviour
{
    public static SimulationSettings Instance { get; private set; }

    [Header("Environment Settings")]
    public float windSpeed = 0.5f;
    public float waveHeight = 2.5f;
    public float fogDensity = 0.5f;

    [Header("Direction & Time & Weather")]
    public int windDirection = 0;
    public int timeIndex = 0;
    public int weatherIndex = 0;

    [Header("Ship")]
    public int shipType = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
