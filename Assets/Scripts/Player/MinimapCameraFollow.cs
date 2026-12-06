using UnityEngine;

/// <summary>미니맵 카메라를 플레이어 위의 일정 높이에 고정해 플레이어 위치를 추적합니다.</summary>
public class MinimapCameraFollow : MonoBehaviour
{
    [Header("추적 대상")]
    public Transform player;

    [Header("카메라 높이")]
    public float height = 30f;

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
    }

    void LateUpdate()
    {
        if (player == null) return;

        // 플레이어 위치 + 높이만큼 위로
        Vector3 newPos = new Vector3(
            player.position.x,
            player.position.y + height,
            player.position.z
        );

        transform.position = newPos;
    }
}
