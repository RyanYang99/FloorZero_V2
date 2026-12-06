using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>씬의 무기 스폰 지점에서 AR 모델을 띄우고 회전시키며, 근접 하이라이트와 E 획득을 처리합니다.</summary>
public class WeaponPickupSpawnPoint : MonoBehaviour
{
    [Header("Weapon prefab in Resources")]
    public string weaponResourcePath = "Weapons/Low Poly AR Weapon Pack 1/Prefabs/Weapons/AR_A_1";
    [Min(0.01f)]
    [Tooltip("이 무기의 발사 간격(초). AR_A_1은 기본 0.15초, AR_C는 0.1초로 설정합니다.")]
    public float fireInterval = 0.15f;

    [Header("Pickup presentation")]
    public float hoverHeight = 0.9f;
    public float hoverAmplitude = 0.12f;
    public float hoverFrequency = 1.6f;
    public float rotationSpeed = 35f;
    public float displayScale = 0.75f;

    [Header("Interaction")]
    public float interactionDistance = 2.5f;
    public Color highlightColor = new Color(1f, 0.9f, 0.5f, 1f);
    [Range(0f, 1f)] public float highlightStrength = 0.35f;

    private GameObject weaponPrefab;
    private GameObject floatingWeapon;
    private Transform player;
    private WeaponEquip weaponEquip;
    private PlayerMovement playerMovement;
    private TextMeshProUGUI prompt;
    private RendererMaterialState[] rendererStates;
    private bool playerIsNear;
    private bool pickedUp;
    private Vector3 visualBasePosition;

    /// <summary>하이라이트 해제 시 복원할 Renderer 재질 색상 정보를 보관합니다.</summary>
    private struct RendererMaterialState
    {
        public Renderer renderer;
        public int materialIndex;
        public string colorProperty;
        public Color originalColor;
    }

    private void Start()
    {
        weaponPrefab = Resources.Load<GameObject>(weaponResourcePath);
        if (weaponPrefab == null)
        {
            Debug.LogError($"[WeaponPickup] Resources에서 무기를 찾지 못했습니다: {weaponResourcePath}", this);
            enabled = false;
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("[WeaponPickup] Player 태그가 지정된 플레이어를 찾지 못했습니다.", this);
            enabled = false;
            return;
        }

        player = playerObject.transform;
        weaponEquip = playerObject.GetComponent<WeaponEquip>();
        playerMovement = playerObject.GetComponent<PlayerMovement>();

        visualBasePosition = transform.position + Vector3.up * hoverHeight;
        floatingWeapon = Instantiate(weaponPrefab, visualBasePosition, transform.rotation);
        floatingWeapon.name = $"{weaponPrefab.name}_PickupDisplay";
        floatingWeapon.transform.localScale *= displayScale;

        foreach (Collider pickupCollider in floatingWeapon.GetComponentsInChildren<Collider>())
            pickupCollider.enabled = false;

        CacheRendererColors();
        prompt = CreatePrompt();
        if (prompt != null)
            prompt.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (pickedUp || floatingWeapon == null || player == null)
            return;

        floatingWeapon.transform.position = visualBasePosition
            + Vector3.up * (Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude);
        floatingWeapon.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

        bool nearby = (player.position - transform.position).sqrMagnitude <= interactionDistance * interactionDistance;
        if (nearby != playerIsNear)
        {
            playerIsNear = nearby;
            SetHighlighted(nearby);
            if (prompt != null)
                prompt.gameObject.SetActive(nearby);
        }

        if (nearby && Input.GetKeyDown(KeyCode.E))
            PickUp();
    }

    /// <summary>무기 프리팹을 장착하고 애니메이터, 탄약 UI, 모델 오프셋을 라이플 상태로 전환합니다.</summary>
    private void PickUp()
    {
        if (weaponEquip == null || !weaponEquip.EquipPickupWeapon(weaponPrefab, fireInterval))
        {
            Debug.LogError("[WeaponPickup] WeaponEquip 또는 GunSocket을 찾지 못해 무기를 장착하지 못했습니다.", this);
            return;
        }

        pickedUp = true;
        if (prompt != null)
            prompt.gameObject.SetActive(false);
        SetHighlighted(false);

        // AI활용코드: 라이플을 획득해도 권총 애니메이션/자세가 남던 문제를 해결했습니다.
        // 전용 Rifle Animator Controller와 이동 상태를 적용하고, 오른손 소켓 오프셋을 다시 반영합니다.
        if (playerMovement != null)
            playerMovement.SetRifleEquipped(true);

        PlayerUI playerUI = FindFirstObjectByType<PlayerUI>();
        if (playerUI != null)
            playerUI.EquipRifle(
                weaponEquip.RifleMagazineSize,
                weaponEquip.RifleStartingReserveAmmo);

        // Animator Controller 교체와 Rebind 이후 무기 Transform을 다시 맞춥니다.
        weaponEquip.ApplyCurrentOffsets();

        Destroy(floatingWeapon);
        floatingWeapon = null;
    }

    private void CacheRendererColors()
    {
        Renderer[] renderers = floatingWeapon.GetComponentsInChildren<Renderer>();
        List<RendererMaterialState> states = new List<RendererMaterialState>();

        foreach (Renderer targetRenderer in renderers)
        {
            Material[] materials = targetRenderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                    continue;

                string colorProperty = material.HasProperty("_BaseColor") ? "_BaseColor"
                    : material.HasProperty("_Color") ? "_Color" : null;
                if (colorProperty == null)
                    continue;

                states.Add(new RendererMaterialState
                {
                    renderer = targetRenderer,
                    materialIndex = i,
                    colorProperty = colorProperty,
                    originalColor = material.GetColor(colorProperty)
                });
            }
        }

        rendererStates = states.ToArray();
    }

    private void SetHighlighted(bool highlighted)
    {
        if (rendererStates == null)
            return;

        foreach (RendererMaterialState state in rendererStates)
        {
            if (state.renderer == null)
                continue;

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            state.renderer.GetPropertyBlock(block, state.materialIndex);
            Color targetColor = highlighted
                ? Color.Lerp(state.originalColor, highlightColor, highlightStrength)
                : state.originalColor;
            block.SetColor(state.colorProperty, targetColor);
            state.renderer.SetPropertyBlock(block, state.materialIndex);
        }
    }

    private TextMeshProUGUI CreatePrompt()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("PickupPromptCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        GameObject promptObject = new GameObject("WeaponPickupPrompt", typeof(RectTransform));
        promptObject.transform.SetParent(canvas.transform, false);
        RectTransform rect = promptObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 145f);
        rect.sizeDelta = new Vector2(720f, 76f);

        TextMeshProUGUI text = promptObject.AddComponent<TextMeshProUGUI>();
        text.text = "Press E to pick up AR-A1";
        text.fontSize = 30f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null)
            text.font = font;
        text.outlineWidth = 0.2f;
        text.outlineColor = Color.black;

        return text;
    }
}
