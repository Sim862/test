using UnityEngine;

public class test : MonoBehaviour
{
    void Update()
    {
        // 휠 클릭 누르는 순간
        if (Input.GetMouseButtonDown(2))
        {
            Debug.Log("휠 클릭 시작");
        }

        // 휠 클릭 누르고 있는 동안
        if (Input.GetMouseButton(2))
        {
            Debug.Log("휠 클릭 유지 중");
        }

        // 휠 클릭 뗄 때
        if (Input.GetMouseButtonUp(2))
        {
            Debug.Log("휠 클릭 종료");
        }
    }
}
