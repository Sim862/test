using UnityEngine;
using TMPro;

/// <summary>
/// 시나리오 이벤트에서 TextMeshPro 텍스트를 간단히 업데이트하는 컨트롤러
/// </summary>
public class TextUpdater : MonoBehaviour
{
    [Header("컴포넌트 참조")]
    [Tooltip("업데이트할 TextMeshPro 컴포넌트")]
    public TextMeshProUGUI textComponent;


    void Awake()
    {
        // 참조가 없으면 자동으로 찾기
        if (textComponent == null)
        {
            textComponent = GetComponent<TextMeshProUGUI>();
        }
    }

    /// <summary>
    /// 텍스트를 설정
    /// 시나리오 이벤트의 UnityEvent에서 호출 가능
    /// </summary>
    /// <param name="text">설정할 텍스트</param>
    public void SetText(string text)
    {
        if (textComponent == null)
        {
            Debug.LogError("TextMeshProUGUI 컴포넌트가 할당되지 않았습니다!");
            return;
        }

        textComponent.text = text;
    }

    /// <summary>
    /// 텍스트를 비움
    /// </summary>
    public void ClearText()
    {
        if (textComponent != null)
        {
            textComponent.text = "";
        }
    }
}
