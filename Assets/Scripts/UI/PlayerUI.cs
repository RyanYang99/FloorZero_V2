using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>플레이어 체력·탄약 UI를 갱신하고 권총/라이플 탄약, 사격 소모와 재장전을 관리합니다.</summary>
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
    // AI활용코드: 무기 전환 뒤 권총·라이플의 탄약이 서로 섞이거나 무한대로 표시되던 문제를 해결했습니다.
    // 무기별 탄창/예비 탄약을 별도로 저장해 실제 잔탄 수를 UI에 표시합니다.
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

    /// <summary>현재 씬에서 Player 태그를 기준으로 체력 컴포넌트를 찾아 연결합니다.</summary>
    private void ResolvePlayerHealth()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            playerHealth = playerObject.GetComponent<PlayerHealth>();
    }

    /// <summary>PlayerHealth의 현재 체력을 읽어 체력바 길이와 색상을 갱신합니다.</summary>
    void UpdateHealthUI()
    {
        if (healthFill == null || playerHealth == null) return;

        float healthPercent = playerHealth.GetCurrentHealth() / playerHealth.GetMaxHealth();
        healthFill.fillAmount = healthPercent;

        healthFill.color = healthPercent <= lowHealthThreshold ? lowHealthColor : highHealthColor;
    }

    /// <summary>현재 탄창과 예비 탄약 수를 숫자로 표시합니다.</summary>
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

    /// <summary>라이플 탄약 프로필을 생성하거나 보존하고 현재 탄약 UI를 라이플 값으로 전환합니다.</summary>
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

    /// <summary>씬 이동 전에 현재 무기 종류와 탄약 수를 저장할 수 있도록 반환합니다.</summary>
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
    /// <summary>재장전 시간 동안 입력을 막고 예비 탄약을 탄창으로 옮깁니다.</summary>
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
