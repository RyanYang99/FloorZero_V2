using UnityEngine;

// 크로스헤어 마우스 팔로우 
public class CrosshairFollow : MonoBehaviour
{
    private RectTransform rectTransform;
    private Canvas canvas;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
    }

    void Update()
    {
        if (canvas == null || rectTransform == null) return;

        // 마우스 위치를 UI 좌표로 -> 크로스헤어 위치를 업데이트
        Vector2 mousePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.transform as RectTransform,
            Input.mousePosition,
            canvas.worldCamera,
            out mousePos
        );

        // 크로스헤어 위치를 마우스 위치로 설정
        rectTransform.anchoredPosition = mousePos;
    }
}