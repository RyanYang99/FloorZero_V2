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
            animator.SetTrigger(IsDeadParameter);
            // 두 플레이어 컨트롤러 모두 Base Layer에 Die 상태가 있으므로
            // 파라미터 전이 조건에만 의존하지 않고 사망 상태로 즉시 진입합니다.
            animator.CrossFadeInFixedTime(DieState, 0.05f, 0, 0f);
        }

        // 플레이어 제어 비활성화
        if (playerMovement != null) playerMovement.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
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
