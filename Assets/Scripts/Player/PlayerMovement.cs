using UnityEngine;

// 플레이어 이동 스크립트
// (카메라뷰 고정 이동 , 회전 보정 , 애니메이션 상태 전환)
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("방향별 이동 속도")]
    public float forwardSpeed = 3f;
    public float backSpeed = 2f;
    public float strafeSpeed = 2.2f;
    public float gravity = -9.81f;

    [Header("방향 판정 각도")]
    public float forwardAngle = 60f;
    public float backAngle = 120f;

    [Header("상태 전환 안정화")]
    public float switchDelay = 0.12f;
    public float hysteresis = 8f;

    [Header("조준 자세")]
    public float aimStanceHoldTime = 6f;

    [Header("캐릭터 회전")]
    public float characterRotationSpeed = 10f;

    [Header("회전 보정")] // 모델 방향 틀어짐
    public float rotationOffset = 45f;

    [Header("애니메이션 판정 보정")]
    public float animRotationOffset = -10f;

    [Header("디버그")]
    public bool drawDebug = true;
    public bool showDebugUI = true;

    [Header("라이플 애니메이터")]
    public RuntimeAnimatorController rifleAnimatorController;

    private CharacterController controller;
    private Animator animator;
    private Camera mainCamera;
    private RuntimeAnimatorController defaultAnimatorController;
    private Vector3 verticalVelocity;

    private int currentState;
    private int rawState;
    private int pendingState;
    private float pendingTime;
    private float signedAngle;
    private Vector3 lastWorldMoveDir;
    private float lastActiveTime = -999f;
    private bool isAiming;
    private bool isRifleEquipped;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        mainCamera = Camera.main;

        if (animator != null)
        {
            animator.applyRootMotion = false;
            defaultAnimatorController = animator.runtimeAnimatorController;
        }
    }

    private void Update()
    {
        // 키보드 입력
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector2 input = new Vector2(h, v);
        if (input.sqrMagnitude > 1f)
            input.Normalize();

        // 활동 입력 감지 - 이동 시
        bool activeInput = input.sqrMagnitude > 0.01f;
        if (activeInput)
            lastActiveTime = Time.time;

        isAiming = isRifleEquipped || (Time.time - lastActiveTime) <= aimStanceHoldTime;

        // 고정 이동 방향 - 월드 좌표계 기준
        Vector3 worldMoveDir = new Vector3(h, 0f, v);

        if (worldMoveDir.sqrMagnitude > 1f)
            worldMoveDir.Normalize();

        lastWorldMoveDir = worldMoveDir;

        // 마우스 광선/지면 교차 검사는 조준 중에만 필요합니다.
        if (Input.GetMouseButton(1) && mainCamera != null)
        {
            if (TryGetAimDirection(mainCamera, out Vector3 directionToMouse))
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToMouse);
                targetRotation *= Quaternion.Euler(0f, rotationOffset, 0f);

                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    characterRotationSpeed * Time.deltaTime
                );
            }
        }
        // 우클릭을 하지 않을 때는 이동 방향을 바라봅니다.
        else if (worldMoveDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(worldMoveDir);
            targetRotation *= Quaternion.Euler(0f, rotationOffset, 0f);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                characterRotationSpeed * Time.deltaTime
            );
        }

        // 애니메이션 판정
        if (worldMoveDir.sqrMagnitude < 0.001f)
        {
            rawState = 0;
            signedAngle = 0f;
        }
        else
        {
            // 캐릭터 정면에 애니메이션 보정각도 적용
            Vector3 animForward = Quaternion.Euler(0f, animRotationOffset, 0f) * transform.forward;
            signedAngle = Vector3.SignedAngle(animForward, worldMoveDir, Vector3.up);
            rawState = RawStateFromAngle(signedAngle);
        }

        // 상태 전환
        if (rawState != currentState)
        {
            // 입력 방향이 다시 바뀌면 이전 방향에서 누적한 대기 시간을 버립니다.
            // 이전에는 서로 다른 방향 입력의 시간이 합산되어 새 방향으로
            // 너무 빨리/늦게 튀는 전환이 발생할 수 있었습니다.
            if (rawState != pendingState)
            {
                pendingState = rawState;
                pendingTime = 0f;
            }

            pendingTime += Time.deltaTime;
            bool immediate = (rawState == 0 || currentState == 0);

            if (immediate || pendingTime >= switchDelay)
            {
                currentState = rawState;
                pendingTime = 0f;
                pendingState = rawState;
            }
        }
        else
        {
            pendingTime = 0f;
            pendingState = currentState;
        }

        // Animator 파라미터
        if (animator != null)
        {
            animator.SetInteger("MoveState", currentState);
            animator.SetBool("IsAiming", isAiming);
            animator.SetBool("IsRifleEquipped", isRifleEquipped);
        }

        // 속도 적용
        float speed = 0f;
        switch (currentState)
        {
            case 1: speed = forwardSpeed; break;
            case 2: speed = backSpeed; break;
            case 3:
            case 4: speed = strafeSpeed; break;
        }

        // 중력 처리
        if (controller.isGrounded && verticalVelocity.y < 0f)
            verticalVelocity.y = -2f;

        verticalVelocity.y += gravity * Time.deltaTime;

        // 이동 적용
        Vector3 velocity = worldMoveDir * speed + verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // 위치를 기준으로 캐릭터 회전 - 디버깅용
        if (drawDebug && worldMoveDir.sqrMagnitude > 0.01f)
        {
            Debug.DrawLine(transform.position, transform.position + worldMoveDir * 2f, Color.green);
            Debug.DrawLine(transform.position, transform.position + transform.forward * 2f, Color.blue);
        }
    }

    /// <summary>
    /// Gets the horizontal aim direction from the screen cursor using a plane
    /// one unit above the player's feet. Shooting uses this same direction so
    /// the character facing and the rifle ray cannot disagree.
    /// </summary>
    public bool TryGetAimDirection(Camera aimCamera, out Vector3 direction)
    {
        direction = Vector3.zero;
        if (aimCamera == null)
            return false;

        Vector3 aimPlaneOrigin = transform.position + Vector3.up;
        Plane aimPlane = new Plane(Vector3.up, aimPlaneOrigin);
        Ray mouseRay = aimCamera.ScreenPointToRay(Input.mousePosition);
        if (!aimPlane.Raycast(mouseRay, out float distance))
            return false;

        Vector3 aimPoint = mouseRay.GetPoint(distance);
        direction = aimPoint - aimPlaneOrigin;
        direction.y = 0f;

        // Near the player's position the direction is undefined and can flip
        // abruptly as the cursor crosses the player. Keep the previous facing.
        if (direction.sqrMagnitude < 0.01f)
        {
            direction = Vector3.zero;
            return false;
        }

        direction.Normalize();
        return true;
    }

    public void SetRifleEquipped(bool equipped)
    {
        isRifleEquipped = equipped;

        if (animator != null && animator.isActiveAndEnabled)
        {
            RuntimeAnimatorController targetController = equipped
                ? rifleAnimatorController
                : defaultAnimatorController;

            if (targetController != null && animator.runtimeAnimatorController != targetController)
            {
                animator.runtimeAnimatorController = targetController;
                animator.Rebind();
                animator.Update(0f);
            }
        }

        if (equipped)
        {
            isAiming = true;
            lastActiveTime = Time.time;
        }

        if (animator != null && animator.isActiveAndEnabled)
        {
            animator.SetInteger("MoveState", equipped ? 0 : currentState);
            animator.SetBool("IsRifleEquipped", isRifleEquipped);
            animator.SetBool("IsAiming", isAiming);
            if (equipped)
                animator.Play(Animator.StringToHash("Base Layer.RifleIdle"), 0, 0f);
        }
    }

    // 각도에 따른 상태 판정
    private int RawStateFromAngle(float angle)
    {
        float abs = Mathf.Abs(angle);
        float fwdBound = forwardAngle;
        float backBound = backAngle;

        if (currentState == 1) fwdBound += hysteresis;
        else if (currentState == 2) backBound -= hysteresis;
        else if (currentState == 3 || currentState == 4)
        {
            fwdBound -= hysteresis;
            backBound += hysteresis;
        }

        if (abs <= fwdBound) return 1;
        if (abs >= backBound) return 2;
        return angle > 0f ? 4 : 3;
    }

    //// 디버그 UI
    //private void OnGUI()
    //{
    //    if (!showDebugUI) return;

    //    string text =
    //        "State: " + currentState + " (raw: " + rawState + ")\n" +
    //        "IsAiming: " + isAiming + "\n" +
    //        "SignedAngle: " + signedAngle.ToString("F1");

    //    GUI.Label(new Rect(10, 10, 420, 120), text);
    //}
}
