using UnityEngine;
using UnityEngine.SceneManagement;

public class UIStartBtnFn: MonoBehaviour
{
    // 인스펙터에서 씬 이름을 지정하거나
    public string sceneName;

    // 또는 씬 인덱스를 사용
    public int sceneIndex;

    // 씬 이름으로 이동
    public void LoadSceneByName()
    {
        SceneManager.LoadScene(sceneName);
    }

    // 씬 인덱스로 이동
    public void LoadSceneByIndex()
    {
        SceneManager.LoadScene(sceneIndex);
    }

    // 직접 씬 이름을 파라미터로 받아서 이동
    public void LoadScene(string name)
    {
        SceneManager.LoadScene(name);
    }
}