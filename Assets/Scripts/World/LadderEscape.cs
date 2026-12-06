using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>사다리 근접 감지, 하이라이트와 E 상호작용을 처리하고 Stage 이동 또는 완료 화면을 호출합니다.</summary>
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

    private bool isPlayerNearby;
    private Renderer[] ladderRenderers;
    private Material[][] originalMaterials;
    private Material[][] highlightMaterials;
    private Transform player;

    private void Start()
    {
        if (ladder == null)
            ladder = gameObject;

        // AI활용코드: Stage 2에서 오브젝트에는 스크립트가 붙었지만 트리거가 꺼져 반응하지 않던 문제를 해결했습니다.
        // Collider 이벤트 외에도 사다리 렌더러 경계까지의 거리를 직접 계산해 근접 상태를 갱신합니다.
        if (escapeText == null)
        {
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (text.gameObject.name == "EscapeText")
                {
                    escapeText = text.gameObject;
                    break;
                }
            }
        }

        if (escapeText != null)
            escapeText.SetActive(false);

        ladderRenderers = ladder.GetComponentsInChildren<Renderer>(true);
        originalMaterials = new Material[ladderRenderers.Length][];
        highlightMaterials = new Material[ladderRenderers.Length][];
        // AI활용코드: 부모 오브젝트에 Renderer가 없는 계단/사다리 프리팹도 하이라이트되도록
        // 하위 Renderer별 원본 재질과 발광 재질을 보관하고, 범위 안팎에서 교체합니다.
        for (int i = 0; i < ladderRenderers.Length; i++)
        {
            originalMaterials[i] = ladderRenderers[i].sharedMaterials;
            highlightMaterials[i] = new Material[originalMaterials[i].Length];
            for (int materialIndex = 0; materialIndex < originalMaterials[i].Length; materialIndex++)
            {
                Material source = originalMaterials[i][materialIndex];
                if (source == null)
                    continue;

                Material highlight = new Material(source);
                if (highlight.HasProperty("_Color"))
                    highlight.color = highlightColor;
                else if (highlight.HasProperty("_BaseColor"))
                    highlight.SetColor("_BaseColor", highlightColor);
                if (highlight.HasProperty("_EmissionColor"))
                {
                    highlight.EnableKeyword("_EMISSION");
                    highlight.SetColor("_EmissionColor", highlightColor * 0.5f);
                }
                highlightMaterials[i][materialIndex] = highlight;
            }
        }
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject == null)
                return;
            player = playerObject.transform;
        }

        SetPlayerNearby(GetDistanceToLadder() <= interactionDistance);

        if (isPlayerNearby && Input.GetKeyDown(KeyCode.E))
            EscapeToNextStage();
    }

    // 플레이어가 트리거에 들어왔을 때
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            SetPlayerNearby(true);
        }
    }

    // 플레이어가 트리거에서 나갔을 때
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            SetPlayerNearby(false);
        }
    }

    /// <summary>플레이어 위치와 사다리의 렌더링 경계 사이 거리를 계산합니다.</summary>
    private float GetDistanceToLadder()
    {
        if (ladderRenderers != null && ladderRenderers.Length > 0)
        {
            Bounds bounds = ladderRenderers[0].bounds;
            for (int i = 1; i < ladderRenderers.Length; i++)
                bounds.Encapsulate(ladderRenderers[i].bounds);
            return Vector3.Distance(player.position, bounds.ClosestPoint(player.position));
        }

        return Vector3.Distance(player.position, ladder.transform.position);
    }

    /// <summary>근접 상태에 따라 안내 UI와 사다리 하이라이트를 표시하거나 복구합니다.</summary>
    private void SetPlayerNearby(bool nearby)
    {
        if (isPlayerNearby == nearby)
            return;

        isPlayerNearby = nearby;
        if (escapeText != null)
            escapeText.SetActive(nearby);

        for (int i = 0; i < ladderRenderers.Length; i++)
            ladderRenderers[i].sharedMaterials = nearby ? highlightMaterials[i] : originalMaterials[i];
    }

    /// <summary>Stage 1에서는 라이플 상태를 저장해 Stage 2로 이동하고, Stage 2에서는 완료 화면을 표시합니다.</summary>
    void EscapeToNextStage()
    {
        if (SceneManager.GetActiveScene().name == "Stage_2")
        {
            SetPlayerNearby(false);
            PlayerDeathUI completionUI = FindFirstObjectByType<PlayerDeathUI>();
            if (completionUI != null)
                completionUI.ShowCompletionSequence("Stage_1");
            else
                Debug.LogError("Stage 2 완료 UI(PlayerDeathUI)를 찾지 못했습니다.", this);
            return;
        }

        Debug.Log("탈출 성공! 다음 스테이지로 이동합니다.");

        // AI활용코드: Stage 1→2 씬 전환 때 플레이어 프리팹이 다시 생성되어 라이플이 권총으로 초기화되던 문제를 해결했습니다.
        // 무기 종류, 현재 탄창/예비 탄약, 발사 간격을 씬 간 런타임 상태에 기록한 뒤 새 플레이어에 복원합니다.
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

    private void ShowEscapeUI(bool show)
    {
        if (escapeText != null)
            escapeText.SetActive(show);
    }

    private void OnDestroy()
    {
        if (ladderRenderers != null && originalMaterials != null)
        {
            for (int i = 0; i < ladderRenderers.Length; i++)
            {
                if (ladderRenderers[i] != null)
                    ladderRenderers[i].sharedMaterials = originalMaterials[i];
            }
        }

        if (highlightMaterials == null)
            return;

        foreach (Material[] materials in highlightMaterials)
        {
            if (materials == null)
                continue;
            foreach (Material material in materials)
            {
                if (material != null)
                    Destroy(material);
            }
        }
    }
}
