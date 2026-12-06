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

    private bool isPlayerNearby;
    private Renderer[] ladderRenderers;
    private Material[][] originalMaterials;
    private Material[][] highlightMaterials;
    private Transform player;

    private void Start()
    {
        if (ladder == null)
            ladder = gameObject;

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

    // 다음 씬으로 전환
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
