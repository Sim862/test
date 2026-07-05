using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 가장 단순한 버튼 컴포넌트
/// Normal과 Hover 두 상태만 가지며, 클릭 시 UnityEvent 실행
/// UI 오픈/클로즈, 씬 전환 등 단순 이벤트용
/// </summary>
public class SimpleButton : BaseButton
{
    #region Serialized Fields

    [Header("Simple Button Settings")]
    [Tooltip("버튼 클릭 시 실행할 이벤트 (Inspector에서 설정 가능)")]
    [SerializeField] private UnityEvent onClick = new UnityEvent();

    #endregion

    #region BaseButton Implementation

    /// <summary>
    /// 버튼 클릭 시 호출
    /// </summary>
    protected override void OnButtonClick()
    {
        // UnityEvent 실행
        onClick?.Invoke();
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 런타임에서 클릭 이벤트 리스너 추가
    /// </summary>
    public void AddClickListener(UnityAction action)
    {
        onClick.AddListener(action);
    }

    /// <summary>
    /// 런타임에서 클릭 이벤트 리스너 제거
    /// </summary>
    public void RemoveClickListener(UnityAction action)
    {
        onClick.RemoveListener(action);
    }

    /// <summary>
    /// 모든 클릭 이벤트 리스너 제거
    /// </summary>
    public void RemoveAllClickListeners()
    {
        onClick.RemoveAllListeners();
    }

    #endregion

    #region Overrides

    protected override void OnDestroy()
    {
        base.OnDestroy();

        // UnityEvent 정리
        onClick.RemoveAllListeners();
    }

    /// <summary>
    /// SimpleButton은 Normal과 Hover만 사용하므로 Selected 상태는 사용 안함
    /// </summary>
    protected override void UpdateVisuals()
    {
        // Selected 상태를 Normal로 처리
        if (currentState == ButtonState.Selected)
        {
            currentState = ButtonState.Normal;
        }

        base.UpdateVisuals();
    }

    #endregion
}
