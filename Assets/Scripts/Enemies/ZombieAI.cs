using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.UI;

/// <summary>NavMesh 추적·공격, 체력과 피격/사망 애니메이션, 사운드 및 탄약 드롭을 관리합니다.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public class ZombieAI : MonoBehaviour
{
    [Header("대상")]
    public Transform player;

    [Header("범위")]
    public float detectionRange = 10f;
    public float attackRange = 1.5f;

    [Header("이동 및 공격")]
    public float moveSpeed = 2f;
    public float attackCooldown = 2f;
    public float attackDamage = 20f;

    // AI활용코드: Stage 2의 다수 좀비가 매 프레임 목적지를 다시 계산하던 부담을 줄였습니다.
    // 일정 간격으로만 의사결정하고, 플레이어 위치가 충분히 달라졌을 때 NavMesh 경로를 갱신합니다.
    [Header("AI 성능")]
    [Min(0.05f)] public float decisionInterval = 0.15f;
    [Min(0.05f)] public float destinationUpdateDistance = 0.5f;

    [Header("체력")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("사망 시 탄약 드롭")]
    public bool dropAmmoOnDeath = true;
    public float ammoDropOffsetY = 0.2f;

    [Header("체력바 UI")]
    public GameObject healthBarUI;
    public Image healthBarFill;
    public float healthBarShowTime = 2f;

    [Header("좀비 사운드")]
    public AudioClip idleSound;
    public AudioClip walkSound;
    public AudioClip screamSound;
    public AudioClip hitSound;
    public AudioClip attackSound;
    public AudioClip dieSound;

    private Animator animator;
    private NavMeshAgent agent;
    private PlayerHealth playerHealth;
    private bool playerHealthLookupAttempted;
    private AudioSource audioSource;
    private bool isDead = false;
    private bool isHitStunned = false;
    private bool hasEnteredHitAnimation = false;
    private bool hasScreamed = false;
    private float lastAttackTime = 0f;
    private bool isAttacking = false;
    private Coroutine hideHealthBarCoroutine;
    private AudioClip currentLoopClip;
    private float nextDecisionTime;
    private Vector3 lastDestination;
    private bool hasDestination;

    void Start()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        currentHealth = maxHealth;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 3f;
            audioSource.maxDistance = 30f;
        }

        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = true;
            agent.speed = moveSpeed;
            agent.stoppingDistance = attackRange;
        }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
            playerHealthLookupAttempted = true;
        }

        if (animator != null)
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        nextDecisionTime = Time.time;

        if (healthBarUI != null)
        {
            healthBarUI.SetActive(false);
        }

        PlayLoopSound(idleSound);
    }

    void Update()
    {
        if (isDead || player == null) return;

        if (Time.time < nextDecisionTime)
            return;
        float interval = decisionInterval > 0f ? decisionInterval : 0.15f;
        nextDecisionTime = Time.time + Mathf.Max(0.05f, interval);

        if (!playerHealthLookupAttempted && player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
            playerHealthLookupAttempted = true;
        }

        // AI활용코드: 피격 모션 중 좀비가 플레이어를 향해 미끄러지듯 추적하던 현상을 막았습니다.
        // 피격 전환 시작부터 피격 애니메이션이 끝날 때까지 NavMesh 이동을 멈춥니다.
        // 현재 상태뿐 아니라 다음 상태도 확인해 전환 블렌드 중 이동이 새지 않게 합니다.
        if (isHitStunned)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            animator.SetFloat("Speed", 0f);
            StopLoopSound();

            AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
            bool hitStateActive = currentState.IsName("Zombie_Hit");
            if (animator.IsInTransition(0))
            {
                AnimatorStateInfo nextState = animator.GetNextAnimatorStateInfo(0);
                hitStateActive |= nextState.IsName("Zombie_Hit");
            }

            if (hitStateActive)
                hasEnteredHitAnimation = true;
            else if (hasEnteredHitAnimation)
            {
                isHitStunned = false;
                hasEnteredHitAnimation = false;
            }

            if (isHitStunned) return;
        }

        // 플레이어 체력 확인
        if (playerHealth != null && playerHealth.IsDead)
        {
            agent.isStopped = true;
            ClearDestination();
            animator.SetFloat("Speed", 0f);
            return;
        }
        // 플레이어와의 거리 계산
        float distanceSquared = (transform.position - player.position).sqrMagnitude;

        // 공격 범위 안
        if (distanceSquared <= attackRange * attackRange)
        {
            agent.isStopped = true;
            ClearDestination();
            animator.SetFloat("Speed", 0f);

            // 공격 범위에서는 루프 사운드 끄기
            StopLoopSound();

            // 공격 쿨다운 확인 후 공격
            if (!isAttacking && Time.time - lastAttackTime >= attackCooldown)
            {
                StartCoroutine(AttackSequence());
            }
        }
        // 발견 범위 안 (추적)
        else if (distanceSquared <= detectionRange * detectionRange)
        {
            if (!hasScreamed)
            {
                animator.SetTrigger("IsScreaming");
                PlayOneShotSound(screamSound);
                hasScreamed = true;
            }

            agent.isStopped = false;
            UpdateDestination(player.position);

            // 걷기/Idle 전환
            if (agent.velocity.sqrMagnitude > 0.01f)
            {
                animator.SetFloat("Speed", 1f);
                PlayLoopSound(walkSound);
            }
            else
            {
                animator.SetFloat("Speed", 0f);
                PlayLoopSound(idleSound);
            }
        }
        // 범위 밖
        else
        {
            agent.isStopped = true;
            ClearDestination();
            animator.SetFloat("Speed", 0f);
            PlayLoopSound(idleSound);
        }
    }

    /// <summary>공격 모션·사운드 후 플레이어에게 피해를 적용합니다.</summary>
    private IEnumerator AttackSequence()
    {
        isAttacking = true;
        animator.SetTrigger("IsAttacking");
        lastAttackTime = Time.time;

        PlayOneShotSound(attackSound);

        // 공격 애니메이션이 끝난 후 데미지 적용
        yield return new WaitForSeconds(0.8f);

        // 플레이어에게 데미지 적용
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
        }

        isAttacking = false;
    }

    /// <summary>좀비가 피해를 받고 체력바·피격 모션을 갱신하거나 사망 처리합니다.</summary>
    public void TakeDamage(float damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        isHitStunned = true;
        hasEnteredHitAnimation = false;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        animator.SetFloat("Speed", 0f);
        animator.SetTrigger("IsHit");
        PlayOneShotSound(hitSound);

        // 체력바 업데이트 및 표시
        UpdateHealthBar();
        ShowHealthBarTemporarily();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    // 체력바 업데이트
    private void UpdateHealthBar()
    {
        if (healthBarFill != null)
        {
            float healthPercent = currentHealth / maxHealth;
            healthBarFill.fillAmount = healthPercent;
        }
    }

    // 체력바를 일정 시간 동안 표시
    private void ShowHealthBarTemporarily()
    {
        if (healthBarUI != null)
        {
            healthBarUI.SetActive(true);

            if (hideHealthBarCoroutine != null)
            {
                StopCoroutine(hideHealthBarCoroutine);
            }

            hideHealthBarCoroutine = StartCoroutine(HideHealthBarAfterDelay());
        }
    }

    // 일정 시간 후 체력바 숨기기
    private IEnumerator HideHealthBarAfterDelay()
    {
        yield return new WaitForSeconds(healthBarShowTime);

        if (healthBarUI != null && !isDead)
        {
            healthBarUI.SetActive(false);
        }

        hideHealthBarCoroutine = null;
    }

    // 좀비 사망 처리
    private void Die()
    {
        if (isDead) return;

        isDead = true;
        animator.SetTrigger("IsDead");
        agent.isStopped = true;

        if (dropAmmoOnDeath)
            AmmoPickup.Spawn(transform.position + Vector3.up * ammoDropOffsetY);

        StopLoopSound();
        PlayOneShotSound(dieSound);

        // 체력바 숨기기
        if (hideHealthBarCoroutine != null)
        {
            StopCoroutine(hideHealthBarCoroutine);
            hideHealthBarCoroutine = null;
        }

        // 체력바 UI 비활성화
        if (healthBarUI != null)
        {
            healthBarUI.SetActive(false);
        }

        // 사망 후 Collider와 NavMeshAgent 비활성화
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (agent != null) agent.enabled = false;

        // AI활용코드: Female 좀비의 RedDot이 모델 하위에 있어 기존 직계 자식 검색으로 남던 문제를 해결합니다.
        // Female zombie prefab nests its marker under the model hierarchy, unlike
        // the original zombie's direct child. Search the full hierarchy so both work.
        Transform[] descendants = GetComponentsInChildren<Transform>(true);
        foreach (Transform descendant in descendants)
        {
            if (descendant.name == "RedDot")
                descendant.gameObject.SetActive(false);
        }

        // 사망 후 AudioSource 비활성화 - 사망음만 재생
        StartCoroutine(DisableAudioAfterDeath());
    }

    private void UpdateDestination(Vector3 destination)
    {
        float updateDistance = destinationUpdateDistance > 0f
            ? Mathf.Max(0.05f, destinationUpdateDistance)
            : 0.5f;
        if (!hasDestination
            || (destination - lastDestination).sqrMagnitude >= updateDistance * updateDistance
            || !agent.hasPath)
        {
            agent.SetDestination(destination);
            lastDestination = destination;
            hasDestination = true;
        }
    }

    private void ClearDestination()
    {
        if (agent != null && agent.enabled && agent.hasPath)
            agent.ResetPath();
        hasDestination = false;
    }

    private IEnumerator DisableAudioAfterDeath()
    {
        yield return new WaitForSeconds(3f); // 사망음 길이만큼 대기
        if (audioSource != null)
        {
            audioSource.enabled = false;
        }
    }

    private void PlayLoopSound(AudioClip clip)
    {
        if (clip == null || audioSource == null) return;
        if (currentLoopClip == clip && audioSource.isPlaying) return;

        StopLoopSound();
        currentLoopClip = clip;
        audioSource.clip = clip;
        audioSource.loop = true;
        audioSource.Play();
    }

    private void StopLoopSound()
    {
        if (audioSource != null && audioSource.loop)
        {
            audioSource.Stop();
        }
        currentLoopClip = null;
    }

    private void PlayOneShotSound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}
