using UnityEngine;
using System.Collections;

// 플레이어 체력 관리  
[RequireComponent(typeof(Animator))]
public class PlayerHealth : MonoBehaviour
{
    private static readonly int IsDeadParameter = Animator.StringToHash("IsDead");
    private static readonly int DieState = Animator.StringToHash("Base Layer.Die");
    [Header("체력 설정")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("컴포넌트 참조")]
    public Animator animator;
    public PlayerMovement playerMovement;

    [Header("피격 효과")]
    public float hitFlashDuration = 0.5f;

    [Header("사망 연출")]
    [Range(0.05f, 0.95f)]
    [Tooltip("Player_Die에서 완전히 누운 자세가 되는 재생 위치입니다. 일어나기 시작하면 값을 낮춰 조정하세요.")]
    public float deathPoseNormalizedTime = 0.48f;

    private bool isDead = false;
    private bool canTakeDamage = true;
    private bool isHitPlaying = false;

    // 좀비가 플레이어 사망 상태 확인용
    public bool IsDead { get { return isDead; } }

    void Start()
    {
        currentHealth = maxHealth;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
    }

    // 플레이어 현재 체력
    public float GetCurrentHealth()
    {
        return currentHealth;
    }

    // 플레이어 최대 체력
    public float GetMaxHealth()
    {
        return maxHealth;
    }

    // 플레이어 체력 비율
    public float GetHealthPercent()
    {
        return currentHealth / maxHealth;
    }

    // 플레이어 피격 처리
    public void TakeDamage(float damage)
    {
        // 이미 죽었으면 무시
        if (isDead) return;

        // 죽는 데미지라면 피격 애니메이션 스킵하고 사망 처리
        if (currentHealth - damage <= 0f)
        {
            currentHealth = 0f;
            Die();
            return;
        }

        // 살아있는 동안 일반 피격 처리
        if (!canTakeDamage || isHitPlaying) return;

        currentHealth -= damage;
        Debug.Log($"플레이어 피격 - 남은 체력: {currentHealth}");

        animator.SetTrigger("IsHit");
        isHitPlaying = true;

        StartCoroutine(HitCooldown());
    }

    // 플레이어 사망 처리
    private void Die()
    {
        if (isDead) return;

        isDead = true;
        Debug.Log("플레이어 사망");

        // 사망 애니메이션 호출
        if (animator != null)
        {
            animator.ResetTrigger("IsHit");
            animator.ResetTrigger("Shoot");
            animator.enabled = true;

            // Any State에는 MoveState=0~4 조건으로 Pistol Aim/이동 상태에
            // 들어가는 전이들이 있습니다. 마지막 이동 파라미터가 남아 있으면
            // Die 직후 해당 전이가 다시 발동해 사망 애니메이션을 덮어씁니다.
            animator.SetInteger("MoveState", -1);
            animator.SetBool("IsAiming", false);
            animator.SetBool("IsRifleEquipped", false);

            // IsDead 트리거와 Any State 전이는 컨트롤러의 정상 재생 경로로 남겨둡니다.
            animator.SetTrigger(IsDeadParameter);

            // 사망 상태 전이가 누락되거나 다른 전이에 막혀도 Die를 즉시 재생합니다.
            if (animator.HasState(0, DieState))
            {
                animator.Play(DieState, 0, 0f);
                animator.Update(0f);
                StartCoroutine(FreezeAtDeathPose());
            }
            else
            {
                Debug.LogError($"[PlayerHealth] 현재 Animator Controller '{animator.runtimeAnimatorController?.name}'에 Base Layer.Die 상태가 없습니다.", this);
            }
        }

        // 플레이어 제어 비활성화
        if (playerMovement != null) playerMovement.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        PlayerDeathUI deathUI = FindFirstObjectByType<PlayerDeathUI>();
        if (deathUI != null)
            deathUI.ShowDeathSequence();
        else
            Debug.LogError("[PlayerHealth] Canvas에서 PlayerDeathUI를 찾지 못했습니다.", this);
    }

    private IEnumerator FreezeAtDeathPose()
    {
        if (animator == null)
            yield break;

        float targetTime = Mathf.Clamp(deathPoseNormalizedTime, 0.05f, 0.95f);
        while (animator != null && animator.isActiveAndEnabled
            && !animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Die"))
            yield return null;

        if (animator == null || !animator.isActiveAndEnabled)
            yield break;

        while (animator.GetCurrentAnimatorStateInfo(0).normalizedTime < targetTime)
            yield return null;

        animator.Play(DieState, 0, targetTime);
        animator.Update(0f);
        animator.speed = 0f;
    }

    // 피격 쿨다운
    private IEnumerator HitCooldown()
    {
        canTakeDamage = false;
        yield return new WaitForSeconds(hitFlashDuration);
        canTakeDamage = true;
        isHitPlaying = false;
    }
}
