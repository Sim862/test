using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 버튼 매니저의 베이스 추상 클래스 (제네릭)
/// 공통 기능: 버튼 리스트 관리, 초기화, 상태 업데이트
/// </summary>
/// <typeparam name="T">관리할 버튼 타입 (BaseButton을 상속한 클래스)</typeparam>
public abstract class ButtonManager<T> : MonoBehaviour where T : BaseButton
{
    #region Serialized Fields

    [Header("Button References")]
    [SerializeField] protected List<T> buttons = new List<T>();

    [Header("Settings")]
    [Tooltip("시작 시 자동으로 초기화할지 여부")]
    [SerializeField] protected bool autoInitialize = true;

    #endregion

    #region Protected Fields

    protected bool isInitialized = false;

    #endregion

    #region Unity Lifecycle

    protected virtual void Awake()
    {
        if (autoInitialize)
        {
            Initialize();
        }
    }

    protected virtual void OnEnable()
    {
        // GameObject가 비활성화 상태로 시작하면 Awake가 실행되지 않으므로
        // OnEnable에서도 초기화 시도 (Initialize는 중복 초기화 방지 기능 내장)
        if (autoInitialize && !isInitialized)
        {
            Initialize();
        }
    }

    protected virtual void OnDestroy()
    {
        Cleanup();
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 매니저 초기화
    /// </summary>
    public virtual void Initialize()
    {
        if (isInitialized)
        {
            Debug.LogWarning($"[ButtonManager] {GetType().Name} is already initialized on {gameObject.name}");
            return;
        }

        ValidateButtons();
        InitializeButtons();

        isInitialized = true;
    }

    /// <summary>
    /// 모든 버튼 활성화/비활성화
    /// </summary>
    public virtual void SetAllButtonsInteractable(bool interactable)
    {
        foreach (var button in buttons)
        {
            if (button != null)
            {
                button.SetInteractable(interactable);
            }
        }
    }

    /// <summary>
    /// 특정 인덱스의 버튼 활성화/비활성화
    /// </summary>
    public virtual void SetButtonInteractable(int index, bool interactable)
    {
        if (IsValidIndex(index))
        {
            buttons[index].SetInteractable(interactable);
        }
        else
        {
            Debug.LogWarning($"[ButtonManager] Invalid button index: {index}");
        }
    }

    /// <summary>
    /// 버튼 리스트 반환
    /// </summary>
    public List<T> GetButtons()
    {
        return buttons;
    }

    /// <summary>
    /// 특정 인덱스의 버튼 반환
    /// </summary>
    public T GetButton(int index)
    {
        if (IsValidIndex(index))
        {
            return buttons[index];
        }

        Debug.LogWarning($"[ButtonManager] Invalid button index: {index}");
        return null;
    }

    /// <summary>
    /// 버튼 개수 반환
    /// </summary>
    public int GetButtonCount()
    {
        return buttons.Count;
    }

    #endregion

    #region Protected Abstract Methods

    /// <summary>
    /// 버튼 초기화 로직 (서브클래스에서 구현)
    /// </summary>
    protected abstract void InitializeButtons();

    #endregion

    #region Protected Virtual Methods

    /// <summary>
    /// 매니저 정리 (메모리 해제 등)
    /// </summary>
    protected virtual void Cleanup()
    {
        // 서브클래스에서 필요시 오버라이드
    }

    /// <summary>
    /// 버튼 유효성 검사
    /// </summary>
    protected virtual void ValidateButtons()
    {
        // null인 버튼이 있으면 경고
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] == null)
            {
                Debug.LogWarning($"[ButtonManager] Button at index {i} is null on {gameObject.name}");
            }
        }
    }

    /// <summary>
    /// 인덱스 유효성 검사
    /// </summary>
    protected bool IsValidIndex(int index)
    {
        return index >= 0 && index < buttons.Count;
    }

    #endregion

    #region Editor Only

#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        // Inspector에서 버튼 리스트 변경 시 처리
        // 서브클래스에서 필요시 오버라이드
    }
#endif

    #endregion
}
