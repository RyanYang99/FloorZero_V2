using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 플레이어 UI 관리 (체력, 탄약, 재장전)
public class PlayerUI : MonoBehaviour
{
    [Header("UI 참조")]
    public TextMeshProUGUI ammoText;
    public Image healthFill;
    public Color highHealthColor = Color.green;
    public Color lowHealthColor = Color.red;
    public float lowHealthThreshold = 0.3f;

    [Header("플레이어 참조")]
    public PlayerHealth playerHealth;

    [Header("총알 설정")]
    public int maxAmmo = 12;
    private int currentAmmo;
    public bool infiniteAmmo = true; // 무제한 탄창
    private bool isReloading = false;

    void Start()
    {
        currentAmmo = maxAmmo;
        UpdateAmmoUI();
        UpdateHealthUI();
    }

    void Update()
    {
        if (playerHealth != null)
        {
            UpdateHealthUI();
        }

        // R키로 재장전
        if (Input.GetKeyDown(KeyCode.R) && !isReloading && currentAmmo < maxAmmo)
        {
            StartCoroutine(Reload());
        }
    }

    // 체력 UI 업데이트
    void UpdateHealthUI()
    {
        if (healthFill == null || playerHealth == null) return;

        float healthPercent = playerHealth.GetCurrentHealth() / playerHealth.GetMaxHealth();
        healthFill.fillAmount = healthPercent;

        healthFill.color = healthPercent <= lowHealthThreshold ? lowHealthColor : highHealthColor;
    }

    // 탄약 UI 업데이트
    void UpdateAmmoUI()
    {
        if (ammoText == null) return;

        // 무제한 표시는 항상 유지 (추후 탄 수급 기능 추가할 예정) 
        ammoText.text = $"{currentAmmo} / ∞";
    }

    // 총을 쏠 때 호출 - 탄약이 있으면 true, 없으면 false
    public bool TryConsumeAmmo()
    {
        if (isReloading) return false;

        // 무제한 탄약이면 항상 true
        if (currentAmmo > 0)
        {
            currentAmmo--;
            UpdateAmmoUI();
            return true;
        }
        else
        {
            Debug.Log("탄약이 없음 -> R키로 재장전필요");

            GunShooting gun = FindFirstObjectByType<GunShooting>();
            if (gun != null) gun.PlayEmptySound();

            return false;
        }
    }

    // 재장전 코루틴
    private System.Collections.IEnumerator Reload()
    {
        isReloading = true;
        Debug.Log("재장전 중...");

        GunShooting gunShooting = FindFirstObjectByType<GunShooting>();
        if (gunShooting != null)
        {
            gunShooting.PlayReloadSound();
        }

        // 재장전 시간
        yield return new WaitForSeconds(1.5f);

        currentAmmo = maxAmmo;
        UpdateAmmoUI();
        isReloading = false;
        Debug.Log("재장전 완료");
    }
}