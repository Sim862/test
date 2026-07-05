using UnityEngine;

/// <summary>
/// SimpleButton들을 관리하는 매니저
/// 주로 그룹 단위로 활성화/비활성화 제어 용도
/// 개별 버튼은 각자 독립적으로 작동
/// </summary>
public class SimpleButtonManager : ButtonManager<SimpleButton>
{
    #region ButtonManager Implementation

    /// <summary>
    /// SimpleButton 초기화
    /// SimpleButton은 독립적이므로 특별한 초기화 불필요
    /// </summary>
    protected override void InitializeButtons()
    {
        Debug.Log($"[SimpleButtonManager] Initialized with {buttons.Count} buttons on {gameObject.name}");

        // SimpleButton은 각자 독립적으로 작동하므로
        // 특별한 초기화 로직 불필요
        // 필요시 여기서 공통 설정 가능
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 모든 버튼을 Normal 상태로 리셋
    /// </summary>
    public void ResetAllButtons()
    {
        foreach (var button in buttons)
        {
            if (button != null)
            {
                button.SetState(BaseButton.ButtonState.Normal);
            }
        }
    }

    /// <summary>
    /// 특정 버튼을 클릭한 것처럼 이벤트 실행
    /// </summary>
    public void TriggerButton(int index)
    {
        if (IsValidIndex(index) && buttons[index] != null)
        {
            // Reflection을 사용하여 protected 메서드 호출
            var method = typeof(BaseButton).GetMethod("OnButtonClick",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method?.Invoke(buttons[index], null);
        }
        else
        {
            Debug.LogWarning($"[SimpleButtonManager] Cannot trigger button at index {index}");
        }
    }

    #endregion

    #region Editor Only

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        // Inspector에서 버튼이 SimpleButton인지 확인
        foreach (var button in buttons)
        {
            if (button != null && !(button is SimpleButton))
            {
                Debug.LogError($"[SimpleButtonManager] Button {button.name} is not a SimpleButton!");
            }
        }
    }
#endif

    #endregion
}
