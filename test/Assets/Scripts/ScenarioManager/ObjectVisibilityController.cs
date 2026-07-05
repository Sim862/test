using UnityEngine;

/// <summary>
/// GameObject의 활성화/비활성화를 제어하는 간단한 컨트롤러
/// 시나리오 이벤트에서 오브젝트를 보이게/안 보이게 할 때 사용
/// </summary>
public class ObjectVisibilityController : MonoBehaviour
{
    [Header("제어할 오브젝트")]
    [Tooltip("활성화/비활성화할 GameObject (비어있으면 자기 자신)")]
    public GameObject targetObject;


    void Start()
    {
        // targetObject가 할당되지 않으면 자기 자신을 타겟으로 설정
        if (targetObject == null)
        {
            targetObject = gameObject;
        }
    }

    /// <summary>
    /// 오브젝트를 보이게 함 (활성화)
    /// 시나리오 이벤트의 UnityEvent에서 호출 가능
    /// </summary>
    public void Show()
    {
        if (targetObject != null)
        {
            targetObject.SetActive(true);
        }
    }

    /// <summary>
    /// 오브젝트를 숨김 (비활성화)
    /// 시나리오 이벤트의 UnityEvent에서 호출 가능
    /// </summary>
    public void Hide()
    {
        if (targetObject != null)
        {
            targetObject.SetActive(false);
        }
    }

    /// <summary>
    /// 오브젝트의 표시/숨김 상태를 토글
    /// </summary>
    public void Toggle()
    {
        if (targetObject != null)
        {
            targetObject.SetActive(!targetObject.activeSelf);
        }
    }

    /// <summary>
    /// 특정 상태로 설정 (true면 보임, false면 숨김)
    /// </summary>
    /// <param name="visible">true면 활성화, false면 비활성화</param>
    public void SetVisible(bool visible)
    {
        if (targetObject != null)
        {
            targetObject.SetActive(visible);
        }
    }
}
