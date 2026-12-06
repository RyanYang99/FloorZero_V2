using UnityEngine;

// 총 발사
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

    [Header("이펙트 (선택사항)")]
    public GameObject impactEffect;
    public Camera fpsCam;

    [Header("좀비 피격 혈흔")]
    public Color bloodColor = new Color(0.62f, 0.025f, 0.035f, 1f);
    [Range(1, 24)] public int bloodParticleCount = 8;
    [Min(0.005f)] public float bloodParticleSize = 0.045f;
    [Min(0.05f)] public float bloodParticleSpeed = 1.1f;
    [Min(0.05f)] public float bloodParticleLifetime = 0.45f;
    [Min(0f)] public float bloodGravity = 1.5f;

    [Header("탄피 연출")]
    public float casingScale = 2f;
    public float casingEjectionForce = 0.45f;
    public float casingLifetime = 5f;
    private GameObject shellCasingPrefab;

    [Header("좀비 레이어")]
    public LayerMask zombieLayer;

    [Header("크로스헤어 감지")]
    public CrosshairDetector crosshairDetector;

    private float nextFireTime = 0f;
    private Animator animator;
    private WeaponEquip weaponEquip;
    private PlayerMovement playerMovement;
    private bool isAiming = false;
    private static Material muzzleFlashMaterial;
    private static Material bloodParticleMaterial;

    void Start()
    {
        if (fpsCam == null)
            fpsCam = Camera.main;

        animator = GetComponentInChildren<Animator>();
        weaponEquip = GetComponent<WeaponEquip>();
        playerMovement = GetComponent<PlayerMovement>();
        shellCasingPrefab = Resources.Load<GameObject>("Weapons/Ammo/ShellCasing");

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

        // RifleAnimController's Shoot state has no motion clip. Re-triggering it
        // for every 0.1 s burst shot interrupts the rifle locomotion pose.
        if (animator != null && (weaponEquip == null || !weaponEquip.IsRifleEquipped))
            animator.SetTrigger("Shoot");

        // 발사음
        PlayShootSound();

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
        CreateMuzzleFlash(shootOrigin, shootDirection);

        // 디버깅용 -> 마우스 방향으로 초록선
        Ray shootRay = new Ray(shootOrigin, shootDirection);

        EjectShellCasing(shootDirection);

        RaycastHit finalHit;
        if (Physics.Raycast(shootRay, out finalHit, range, zombieLayer))
        {
            Debug.Log("좀비 맞음 - 이름: " + finalHit.transform.name);

            ZombieAI zombie = finalHit.collider.GetComponentInParent<ZombieAI>();
            if (zombie != null)
            {
                zombie.TakeDamage(damage);
                CreateBloodSplatter(finalHit.point, finalHit.normal);
            }

            if (impactEffect != null)
            {
                GameObject effect = Instantiate(impactEffect, finalHit.point, Quaternion.LookRotation(finalHit.normal));
                Destroy(effect, 2f);
            }
        }
    }

    private void CreateBloodSplatter(Vector3 position, Vector3 surfaceNormal)
    {
        GameObject bloodObject = new GameObject("BloodImpact");
        bloodObject.SetActive(false);
        Vector3 normal = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : -transform.forward;
        bloodObject.transform.SetPositionAndRotation(
            position + normal * 0.008f,
            Quaternion.LookRotation(normal));

        ParticleSystem particles = bloodObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.08f;
        main.maxParticles = Mathf.Clamp(bloodParticleCount, 1, 24);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = bloodGravity;
        main.startLifetime = new ParticleSystem.MinMaxCurve(
            bloodParticleLifetime * 0.55f,
            bloodParticleLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(
            bloodParticleSpeed * 0.35f,
            bloodParticleSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(
            bloodParticleSize * 0.55f,
            bloodParticleSize);
        main.startColor = bloodColor;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Clamp(bloodParticleCount, 1, 24))
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 32f;
        shape.radius = 0.012f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[]
            {
                new GradientColorKey(bloodColor, 0f),
                new GradientColorKey(bloodColor * 0.7f, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer particleRenderer = bloodObject.GetComponent<ParticleSystemRenderer>();
        if (bloodParticleMaterial == null)
        {
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null)
                particleShader = Shader.Find("Particles/Standard Unlit");
            if (particleShader != null)
                bloodParticleMaterial = new Material(particleShader);
        }
        if (bloodParticleMaterial != null)
            particleRenderer.sharedMaterial = bloodParticleMaterial;

        bloodObject.SetActive(true);
        particles.Play();
        Destroy(bloodObject, bloodParticleLifetime + 0.2f);
    }

    private Transform GetWeaponTransform()
    {
        WeaponEquip weaponEquip = GetComponent<WeaponEquip>();
        return weaponEquip != null ? weaponEquip.EquippedGunTransform : null;
    }

    private Vector3 GetMuzzlePosition(Vector3 shotDirection)
    {
        Transform weapon = GetWeaponTransform();
        if (weapon == null)
            return transform.position + Vector3.up * 1.2f + shotDirection * 0.25f;

        Renderer[] renderers = weapon.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return weapon.position + shotDirection * 0.3f + transform.up * 0.04f;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Vector3 extents = bounds.extents;
        float extentAlongShot = Mathf.Abs(shotDirection.x) * extents.x
            + Mathf.Abs(shotDirection.y) * extents.y
            + Mathf.Abs(shotDirection.z) * extents.z;
        return bounds.center + shotDirection * (extentAlongShot + 0.015f);
    }

    private void CreateMuzzleFlash(Vector3 position, Vector3 direction)
    {
        GameObject flashObject = new GameObject("MuzzleFlash");
        // ParticleSystem이 기본 활성 상태로 재생을 시작하기 전에 설정을 끝냅니다.
        flashObject.SetActive(false);
        flashObject.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));

        ParticleSystem particles = flashObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.06f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.035f, 0.06f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
        main.startColor = new Color(1f, 0.96f, 0.84f, 1f);
        main.maxParticles = 3;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 6f;
        shape.radius = 0.004f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient flameGradient = new Gradient();
        flameGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.98f, 0.9f), 0f),
                new GradientColorKey(new Color(1f, 0.85f, 0.58f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(flameGradient);

        ParticleSystemRenderer particleRenderer = flashObject.GetComponent<ParticleSystemRenderer>();
        if (muzzleFlashMaterial == null)
        {
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Particles/Standard Unlit");
            if (particleShader != null)
                muzzleFlashMaterial = new Material(particleShader);
        }
        if (muzzleFlashMaterial != null)
            particleRenderer.sharedMaterial = muzzleFlashMaterial;

        Light flashLight = flashObject.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(1f, 0.94f, 0.78f);
        flashLight.intensity = 1.6f;
        flashLight.range = 0.9f;
        flashLight.shadows = LightShadows.None;

        flashObject.SetActive(true);
        particles.Play();
        Destroy(flashObject, 0.07f);
    }

    private void EjectShellCasing(Vector3 shotDirection)
    {
        if (shellCasingPrefab == null) return;

        Vector3 ejectionDirection = transform.right + Vector3.up * 0.15f;
        if (Vector3.Dot(ejectionDirection, shotDirection) > 0f)
            ejectionDirection -= shotDirection;
        ejectionDirection.Normalize();

        Transform weapon = GetWeaponTransform();
        Vector3 weaponPosition = weapon != null
            ? weapon.position
            : transform.position + Vector3.up * 1.2f;
        Vector3 ejectionPosition = weaponPosition + transform.right * 0.18f + Vector3.up * 0.08f;
        GameObject casing = Instantiate(shellCasingPrefab, ejectionPosition, Random.rotation);
        casing.transform.localScale *= casingScale;

        if (casing.GetComponent<Collider>() == null)
        {
            CapsuleCollider capsule = casing.AddComponent<CapsuleCollider>();
            capsule.radius = 0.08f;
            capsule.height = 0.35f;
        }

        Rigidbody body = casing.GetComponent<Rigidbody>();
        if (body == null) body = casing.AddComponent<Rigidbody>();
        body.useGravity = true;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.AddForce(ejectionDirection * casingEjectionForce + Vector3.up * 0.25f, ForceMode.Impulse);
        body.AddTorque(Random.insideUnitSphere * 1.2f, ForceMode.Impulse);

        Destroy(casing, casingLifetime);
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
