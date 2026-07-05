using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// TextMeshPro 텍스트 변경 시 Content Size Fitter가 제대로 동작하도록 강제 업데이트
/// TMP의 Content Size Fitter와 함께 사용
/// </summary>
public class ResponsiveTextBox : MonoBehaviour
{
    [Header("컴포넌트 참조")]
    [Tooltip("텍스트를 표시할 TextMeshPro 컴포넌트")]
    public TextMeshProUGUI textComponent;


    void Awake()
    {
        // 참조가 없으면 자동으로 찾기
        if (textComponent == null)
        {
            textComponent = GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    void Start()
    {
        // 씬 시작 시 초기 텍스트가 있으면 레이아웃 강제 업데이트
        if (textComponent != null && !string.IsNullOrEmpty(textComponent.text))
        {
            StartCoroutine(InitialLayoutUpdate());
        }
    }

    /// <summary>
    /// 씬 시작 시 한 프레임 대기 후 레이아웃 업데이트
    /// </summary>
    private IEnumerator InitialLayoutUpdate()
    {
        yield return null; // 한 프레임 대기
        LayoutRebuilder.ForceRebuildLayoutImmediate(textComponent.rectTransform);
    }

    /// <summary>
    /// 텍스트를 설정하고 레이아웃을 강제로 업데이트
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

        // 텍스트 설정
        textComponent.text = text;

        // Content Size Fitter가 제대로 동작하도록 레이아웃 강제 재계산
        LayoutRebuilder.ForceRebuildLayoutImmediate(textComponent.rectTransform);
    }
}
