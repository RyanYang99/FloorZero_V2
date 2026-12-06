using UnityEngine;

// 반동 처리 구현
public class GunRecoil : MonoBehaviour
{
    [Header("반동 설정")]
    public float recoilAmount = 15f;
    public float recoilRecoverySpeed = 10f;

    private float currentRecoil = 0f;
    private Quaternion initialLocalRotation;
    private bool isInitialized = false;

    void Start()
    {
        // 초기 기본 자세 로컬 회전 값을 기억
        initialLocalRotation = transform.localRotation;
        isInitialized = true;
    }

    void Update()
    {
        if (!isInitialized) return;

        if (Input.GetMouseButtonDown(0))
        {
            // 반동 값을 최대치로 설정 (총구가 위로 튀도록)
            currentRecoil = recoilAmount;
        }

        // Lerp - 반동 자연스럽게 회복
        currentRecoil = Mathf.Lerp(currentRecoil, 0f, recoilRecoverySpeed * Time.deltaTime);

        // 회전 적용 (기본 자세 + 반동)
        // X축 기준으로 회전 -> 총구를 위/아래
        transform.localRotation = initialLocalRotation * Quaternion.Euler(currentRecoil, 0f, 0f);
    }
}