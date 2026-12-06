using UnityEngine;

/// <summary>발사 입력, 조준 방향, 탄약 소모, 히트스캔 피해와 무기 이펙트를 처리합니다.</summary>
public class GunShooting : MonoBehaviour
{
    [Header("총 설정")]
    public float damage = 20f;
    public float range = 50f;
    public float fireRate = 0.3f;

    [Header("라이플 연사")]
    [Min(0.01f)]
    [Tooltip("라이플 발사 간격(초). 값을 낮추면 더 빠르게 연사합니다.")]
    public float rifleFireInterval = 0.1f;

    [Header("오디오")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip emptySound;
    private AudioSource audioSource;

    [Header("이펙트")]
    public WeaponEffects weaponEffects;
    public Camera fpsCam;

    [Header("좀비 레이어")]
    public LayerMask zombieLayer;

    [Header("크로스헤어 감지")]
    public CrosshairDetector crosshairDetector;

    private float nextFireTime = 0f;
    private Animator animator;
    private WeaponEquip weaponEquip;
    private PlayerMovement playerMovement;
    private bool isAiming = false;
    private PlayerUI playerUI;
    private Transform cachedWeaponTransform;
    private Renderer[] cachedWeaponRenderers = System.Array.Empty<Renderer>();

    void Start()
    {
        if (fpsCam == null)
            fpsCam = Camera.main;

        animator = GetComponentInChildren<Animator>();
        weaponEquip = GetComponent<WeaponEquip>();
        playerMovement = GetComponent<PlayerMovement>();
        playerUI = FindFirstObjectByType<PlayerUI>();
        if (weaponEffects == null) weaponEffects = GetComponent<WeaponEffects>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1)) isAiming = true;
        if (Input.GetMouseButtonUp(1)) isAiming = false;

        bool rifleEquipped = weaponEquip != null && weaponEquip.IsRifleEquipped;
        bool fireInput = rifleEquipped ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        float currentFireInterval = rifleEquipped && weaponEquip != null
            ? weaponEquip.EquippedFireInterval
            : fireRate;

        if (fireInput && isAiming && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + Mathf.Max(0.01f, currentFireInterval);
        }
    }

    void Shoot()
    {
        if (playerUI == null) playerUI = FindFirstObjectByType<PlayerUI>();
        // 탄약 확인
        if (playerUI != null && !playerUI.TryConsumeAmmo())
        {
            return; // 탄약이 없으면 발사 취소
        }
        
        //if (crosshairDetector != null && !crosshairDetector.IsAimingAtZombie())
        //{
        //    Debug.Log("좀비를 조준안됬음");
        //    return;
        //}

        // AI활용코드: 라이플 연사 때 매 발사마다 Shoot 전이를 재호출해 걷기 모션이 끊기는 문제를 해결했습니다.
        if (animator != null && (weaponEquip == null || !weaponEquip.IsRifleEquipped))
            animator.SetTrigger("Shoot");

        // 발사음
        PlayShootSound();

        // AI활용코드: 조준 회전과 발사 레이가 서로 달라 연사 중 플레이어가 옆으로 튀는 문제를 해결했습니다.
        // PlayerMovement와 같은 마우스 조준 방향 함수를 사용해 캐릭터와 총알 방향을 일치시킵니다.
        // 마우스 위치를 기준으로 발사 방향 계산
        if (fpsCam == null) return;
        Vector3 shootDirection;
        if (playerMovement != null && playerMovement.TryGetAimDirection(fpsCam, out shootDirection))
        {
            // Already normalized by PlayerMovement; use the same horizontal
            // direction for facing and the hitscan ray.
        }
        else
        {
            shootDirection = transform.forward;
            shootDirection.y = 0;
            shootDirection = shootDirection.normalized;
        }

        Vector3 shootOrigin = GetMuzzlePosition(shootDirection);
        if (weaponEffects != null) weaponEffects.PlayMuzzleFlash(shootOrigin, shootDirection);

        // 디버깅용 -> 마우스 방향으로 초록선
        Ray shootRay = new Ray(shootOrigin, shootDirection);

        if (weaponEffects != null) weaponEffects.EjectShell(transform, GetWeaponTransform(), shootDirection);

        RaycastHit finalHit;
        if (Physics.Raycast(shootRay, out finalHit, range, zombieLayer))
        {
            Debug.Log("좀비 맞음 - 이름: " + finalHit.transform.name);

            ZombieAI zombie = finalHit.collider.GetComponentInParent<ZombieAI>();
            if (zombie != null)
            {
                zombie.TakeDamage(damage);
            }
            if (weaponEffects != null)
                weaponEffects.PlayHitEffects(finalHit.point, finalHit.normal, zombie != null);
        }
    }

    private Transform GetWeaponTransform()
    {
        return weaponEquip != null ? weaponEquip.EquippedGunTransform : null;
    }

    /// <summary>현재 장착 무기의 렌더러 경계를 이용해 총구 이펙트와 탄피가 나올 위치를 계산합니다.</summary>
    private Vector3 GetMuzzlePosition(Vector3 shotDirection)
    {
        Transform weapon = GetWeaponTransform();
        if (weapon == null)
            return transform.position + Vector3.up * 1.2f + shotDirection * 0.25f;

        if (weapon != cachedWeaponTransform)
        {
            cachedWeaponTransform = weapon;
            cachedWeaponRenderers = weapon.GetComponentsInChildren<Renderer>();
        }
        if (cachedWeaponRenderers.Length == 0)
            return weapon.position + shotDirection * 0.3f + transform.up * 0.04f;

        Bounds bounds = cachedWeaponRenderers[0].bounds;
        for (int i = 1; i < cachedWeaponRenderers.Length; i++)
            if (cachedWeaponRenderers[i] != null) bounds.Encapsulate(cachedWeaponRenderers[i].bounds);

        Vector3 extents = bounds.extents;
        float extentAlongShot = Mathf.Abs(shotDirection.x) * extents.x
            + Mathf.Abs(shotDirection.y) * extents.y
            + Mathf.Abs(shotDirection.z) * extents.z;
        return bounds.center + shotDirection * (extentAlongShot + 0.015f);
    }

    // 발사음 재생
    void PlayShootSound()
    {
        if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound);
        }
    }

    // 재장전음 재생
    public void PlayReloadSound()
    {
        if (audioSource != null && reloadSound != null)
        {
            audioSource.PlayOneShot(reloadSound);
        }
    }

    // 탄약이 없을 때 재생
    public void PlayEmptySound()
    {
        if (audioSource != null && emptySound != null)
        {
            audioSource.PlayOneShot(emptySound);
        }
    }
}
