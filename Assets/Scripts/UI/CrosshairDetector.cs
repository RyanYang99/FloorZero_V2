using UnityEngine;
using UnityEngine.UI;

/// <summary>화면 커서 방향으로 레이를 쏴 좀비 조준 여부와 크로스헤어 색상을 갱신합니다.</summary>
public class CrosshairDetector : MonoBehaviour
{
    [Header("크로스헤어 UI")]
    public Image crosshairImage;

    [Header("색상")]
    public Color normalColor = Color.white;
    public Color enemyColor = Color.red;

    [Header("감지 거리")]
    public float detectRange = 50f;

    [Header("좀비 레이어")]
    public LayerMask zombieLayer;

    [Header("플레이어 (총구 위치)")]
    public Transform playerTransform;

    [Header("카메라")]
    public Camera mainCamera;

    private bool isAimingAtZombie = false;

    void Start()
    {
        if (crosshairImage != null)
            crosshairImage.color = normalColor;

        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    void Update()
    {
        if (playerTransform == null || crosshairImage == null || mainCamera == null) return;

        // 플레이어 총구 위치
        Vector3 shootOrigin = playerTransform.position + Vector3.up * 1.0f;

        // 마우스 위치를 기준으로 방향 계산
        Ray mouseRay = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, shootOrigin);

        Vector3 shootDirection;

        if (groundPlane.Raycast(mouseRay, out float enter))
        {
            // 마우스 위치에 따른 방향 계산
            Vector3 aimPoint = mouseRay.GetPoint(enter);
            shootDirection = (aimPoint - shootOrigin).normalized;
        }
        else
        {
            // fallback: 플레이어 forward 사용
            shootDirection = playerTransform.forward;
            shootDirection.y = 0;
            shootDirection = shootDirection.normalized;
        }

        // 디버깅용 -> 마우스 방향으로 초록선
        Debug.DrawRay(shootOrigin, shootDirection * detectRange, Color.green);

        // 좀비 감지
        RaycastHit finalHit;
        if (Physics.Raycast(shootOrigin, shootDirection, out finalHit, detectRange, zombieLayer))
        {
            isAimingAtZombie = true;
            crosshairImage.color = enemyColor;
        }
        else
        {
            isAimingAtZombie = false;
            crosshairImage.color = normalColor;
        }
    }

    /// <summary>현재 크로스헤어 레이가 좀비 레이어를 맞췄는지 반환합니다.</summary>
    public bool IsAimingAtZombie()
    {
        return isAimingAtZombie;
    }
}
