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

    [Header("권총 탄약 시작값")]
    [Min(1)] public int pistolMagazineSize = 12;
    [Min(0)] public int pistolStartingReserveAmmo = 50;
    [Min(0)] public float reloadDuration = 1.5f;

    private int currentMagazineAmmo;
    private int reserveAmmo;
    private int activeMagazineCapacity;
    private int pistolMagazineAmmo;
    private int pistolReserveAmmo;
    private int rifleMagazineAmmo;
    private int rifleReserveAmmo;
    private bool hasRifleAmmoProfile;
    private bool activeWeaponIsRifle;
    private bool isReloading = false;

    void Start()
    {
        ResolvePlayerHealth();
        pistolMagazineAmmo = Mathf.Max(1, pistolMagazineSize);
        pistolReserveAmmo = Mathf.Max(0, pistolStartingReserveAmmo);
        LoadPistolAmmo();
        UpdateAmmoUI();
        UpdateHealthUI();
    }

    void Update()
    {
        if (playerHealth == null)
            ResolvePlayerHealth();

        if (playerHealth != null)
        {
            UpdateHealthUI();
        }

        // R키로 재장전
        if (Input.GetKeyDown(KeyCode.R) && !isReloading
            && currentMagazineAmmo < activeMagazineCapacity && reserveAmmo > 0)
        {
            StartCoroutine(Reload());
        }
    }

    private void ResolvePlayerHealth()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            playerHealth = playerObject.GetComponent<PlayerHealth>();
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

        ammoText.text = $"{currentMagazineAmmo} / {reserveAmmo}";
    }

    // 총을 쏠 때 호출 - 탄약이 있으면 true, 없으면 false
    public bool TryConsumeAmmo()
    {
        if (isReloading) return false;

        // 무제한 탄약이면 항상 true
        if (currentMagazineAmmo > 0)
        {
            currentMagazineAmmo--;
            StoreActiveAmmo();
            UpdateAmmoUI();
            return true;
        }
        else
        {
            Debug.Log("탄창이 비었습니다. R키로 재장전하세요.");

            GunShooting gun = FindFirstObjectByType<GunShooting>();
            if (gun != null) gun.PlayEmptySound();

            return false;
        }
    }

    public void EquipRifle(int magazineSize, int startingReserveAmmo)
    {
        StoreActiveAmmo();
        activeWeaponIsRifle = true;

        int requestedMagazineSize = Mathf.Max(1, magazineSize);
        if (!hasRifleAmmoProfile)
        {
            rifleMagazineAmmo = requestedMagazineSize;
            rifleReserveAmmo = Mathf.Max(0, startingReserveAmmo);
            hasRifleAmmoProfile = true;
        }
        else
        {
            rifleMagazineAmmo = Mathf.Min(rifleMagazineAmmo, requestedMagazineSize);
        }

        LoadRifleAmmo(requestedMagazineSize);
        UpdateAmmoUI();
    }

    public void CaptureCurrentAmmo(out bool isRifle, out int magazineAmmo, out int currentReserveAmmo)
    {
        StoreActiveAmmo();
        isRifle = activeWeaponIsRifle;
        magazineAmmo = currentMagazineAmmo;
        currentReserveAmmo = reserveAmmo;
    }

    public void RestoreRifleAmmo(int magazineAmmo, int currentReserveAmmo, int magazineSize)
    {
        StoreActiveAmmo();
        activeMagazineCapacity = Mathf.Max(1, magazineSize);
        hasRifleAmmoProfile = true;
        rifleMagazineAmmo = Mathf.Clamp(magazineAmmo, 0, activeMagazineCapacity);
        rifleReserveAmmo = Mathf.Max(0, currentReserveAmmo);
        LoadRifleAmmo(activeMagazineCapacity);
        UpdateAmmoUI();
    }

    public int CurrentMagazineCapacity => activeMagazineCapacity;

    public void AddReserveAmmo(int amount)
    {
        if (amount <= 0)
            return;

        reserveAmmo += amount;
        StoreActiveAmmo();
        UpdateAmmoUI();
        Debug.Log($"탄약 획득: +{amount}, 현재 {currentMagazineAmmo}/{reserveAmmo}");
    }

    private void LoadPistolAmmo()
    {
        activeWeaponIsRifle = false;
        activeMagazineCapacity = Mathf.Max(1, pistolMagazineSize);
        currentMagazineAmmo = pistolMagazineAmmo;
        reserveAmmo = pistolReserveAmmo;
    }

    private void LoadRifleAmmo(int magazineSize)
    {
        activeWeaponIsRifle = true;
        activeMagazineCapacity = Mathf.Max(1, magazineSize);
        currentMagazineAmmo = Mathf.Min(rifleMagazineAmmo, activeMagazineCapacity);
        reserveAmmo = rifleReserveAmmo;
    }

    private void StoreActiveAmmo()
    {
        if (activeWeaponIsRifle)
        {
            rifleMagazineAmmo = currentMagazineAmmo;
            rifleReserveAmmo = reserveAmmo;
        }
        else
        {
            pistolMagazineAmmo = currentMagazineAmmo;
            pistolReserveAmmo = reserveAmmo;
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
        yield return new WaitForSeconds(Mathf.Max(0f, reloadDuration));

        int neededAmmo = activeMagazineCapacity - currentMagazineAmmo;
        int loadedAmmo = Mathf.Min(neededAmmo, reserveAmmo);
        currentMagazineAmmo += loadedAmmo;
        reserveAmmo -= loadedAmmo;
        StoreActiveAmmo();
        UpdateAmmoUI();
        isReloading = false;
        Debug.Log("재장전 완료");
    }
}
