using UnityEngine;

// 총 발사
public class GunShooting : MonoBehaviour
{
    [Header("총 설정")]
    public float damage = 20f;
    public float range = 50f;
    public float fireRate = 0.3f;

    [Header("오디오")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip emptySound;
    private AudioSource audioSource;

    [Header("이펙트 (선택사항)")]
    public GameObject impactEffect;
    public Camera fpsCam;

    [Header("좀비 레이어")]
    public LayerMask zombieLayer;

    [Header("크로스헤어 감지")]
    public CrosshairDetector crosshairDetector;

    private float nextFireTime = 0f;
    private Animator animator;
    private bool isAiming = false;

    void Start()
    {
        if (fpsCam == null)
            fpsCam = Camera.main;

        animator = GetComponentInChildren<Animator>();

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

        if (Input.GetMouseButtonDown(0) && isAiming && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    void Shoot()
    {
        // 탄약 확인
        PlayerUI playerUI = FindFirstObjectByType<PlayerUI>();
        if (playerUI != null && !playerUI.TryConsumeAmmo())
        {
            return; // 탄약이 없으면 발사 취소
        }
        
        //if (crosshairDetector != null && !crosshairDetector.IsAimingAtZombie())
        //{
        //    Debug.Log("좀비를 조준안됬음");
        //    return;
        //}

        if (animator != null)
            animator.SetTrigger("Shoot");

        // 발사음
        PlayShootSound();

        // 총구 위치
        Vector3 shootOrigin = transform.position + Vector3.up * 1.0f;

        // 마우스 위치를 기준으로 발사 방향 계산
        Ray mouseRay = fpsCam.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, shootOrigin);

        Vector3 shootDirection;

        if (groundPlane.Raycast(mouseRay, out float enter))
        {
            Vector3 aimPoint = mouseRay.GetPoint(enter);
            shootDirection = (aimPoint - shootOrigin).normalized;
        }
        else
        {
            shootDirection = transform.forward;
            shootDirection.y = 0;
            shootDirection = shootDirection.normalized;
        }

        // 디버깅용 -> 마우스 방향으로 초록선
        Ray shootRay = new Ray(shootOrigin, shootDirection);

        RaycastHit finalHit;
        if (Physics.Raycast(shootRay, out finalHit, range, zombieLayer))
        {
            Debug.Log("좀비 맞음 - 이름: " + finalHit.transform.name);

            ZombieAI zombie = finalHit.transform.GetComponent<ZombieAI>();
            if (zombie != null)
            {
                zombie.TakeDamage(damage);
            }

            if (impactEffect != null)
            {
                GameObject effect = Instantiate(impactEffect, finalHit.point, Quaternion.LookRotation(finalHit.normal));
                Destroy(effect, 2f);
            }
        }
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