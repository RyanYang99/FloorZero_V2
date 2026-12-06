using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// 사다리 탈출 스크립트
public class LadderEscape : MonoBehaviour
{
    [Header("UI 참조")]
    public GameObject escapeText;

    [Header("사다리 오브젝트")]
    public GameObject ladder;

    [Header("다음 씬")]
    public string nextSceneName = "Stage_2";

    [Header("설정")]
    public float interactionDistance = 3f;
    public Color highlightColor = Color.yellow;

    private bool isPlayerNearby = false;
    private Renderer ladderRenderer;
    private Material originalMaterial;
    private Material highlightMaterial;

    void Start()
    {
        // UI 초기화
        if (escapeText != null)
        {
            escapeText.SetActive(false);
        }

        // 사다리 렌더러
        if (ladder != null)
        {
            ladderRenderer = ladder.GetComponent<Renderer>();
            if (ladderRenderer != null)
            {
                originalMaterial = ladderRenderer.material;

                // 하이라이트 머티리얼 생성
                highlightMaterial = new Material(originalMaterial);
                highlightMaterial.color = highlightColor;
                highlightMaterial.EnableKeyword("_EMISSION");
                highlightMaterial.SetColor("_EmissionColor", highlightColor * 0.5f);
            }
        }
    }

    void Update()
    {
        // 플레이어가 근처에 있을 때
        if (isPlayerNearby)
        {
            // E키 입력 시 -> Stage_2
            if (Input.GetKeyDown(KeyCode.E))
            {
                EscapeToNextStage();
            }
        }
    }

    // 플레이어가 트리거에 들어왔을 때
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = true;
            ShowEscapeUI();
            HighlightLadder(true);
        }
    }

    // 플레이어가 트리거에서 나갔을 때
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = false;
            ShowEscapeUI(false);
            HighlightLadder(false);
        }
    }

    // UI 표시/숨기기
    void ShowEscapeUI(bool show = true)
    {
        if (escapeText != null)
        {
            escapeText.SetActive(show);
        }
    }

    // 사다리 하이라이트
    void HighlightLadder(bool highlight)
    {
        if (ladderRenderer != null)
        {
            if (highlight)
            {
                ladderRenderer.material = highlightMaterial;
            }
            else
            {
                ladderRenderer.material = originalMaterial;
            }
        }
    }

    // 다음 씬으로 전환
    void EscapeToNextStage()
    {
        Debug.Log("탈출 성공! 다음 스테이지로 이동합니다.");

        // 다음 씬의 Player 프리팹은 새로 생성되므로, 획득한 라이플과 탄약을
        // 씬 전환 전에 런타임 상태에 기록해 Stage 2에서 복원합니다.
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        WeaponEquip weaponEquip = playerObject != null
            ? playerObject.GetComponent<WeaponEquip>()
            : null;
        PlayerUI playerUI = FindFirstObjectByType<PlayerUI>();

        if (weaponEquip != null && weaponEquip.IsRifleEquipped)
        {
            int magazineAmmo = weaponEquip.RifleMagazineSize;
            int reserveAmmo = weaponEquip.RifleStartingReserveAmmo;
            if (playerUI != null)
            {
                playerUI.CaptureCurrentAmmo(out bool isRifle, out int currentMagazine, out int currentReserve);
                if (isRifle)
                {
                    magazineAmmo = currentMagazine;
                    reserveAmmo = currentReserve;
                }
            }

            StageRunState.RecordRifle(magazineAmmo, reserveAmmo, weaponEquip.EquippedFireInterval);
        }
        else
        {
            StageRunState.ClearRifle();
        }

        // UI 숨기기
        ShowEscapeUI(false);

        // 씬 전환
        SceneManager.LoadScene(nextSceneName);
    }
}
