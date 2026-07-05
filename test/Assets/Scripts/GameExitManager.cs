using UnityEngine;

/// <summary>
/// 게임 종료 관리
/// 빌드 버전: 게임 종료
/// 에디터 버전: 플레이 모드 종료
/// </summary>
public class GameExitManager : MonoBehaviour
{
    /// <summary>
    /// 게임 종료 (버튼 onClick에 연결)
    /// </summary>
    public void ExitGame()
    {
#if UNITY_EDITOR
        // 에디터에서는 플레이 모드 종료
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // 빌드 버전에서는 게임 종료
        Application.Quit();
#endif
    }

    /// <summary>
    /// 확인 없이 즉시 종료
    /// </summary>
    public void ExitGameImmediate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// 지연 시간 후 종료
    /// </summary>
    public void ExitGameWithDelay(float delaySeconds)
    {
        Invoke(nameof(ExitGameImmediate), delaySeconds);
    }
}
