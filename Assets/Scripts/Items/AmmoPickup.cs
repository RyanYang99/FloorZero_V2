using UnityEngine;

/// <summary>좀비 사망 시 생성되는 탄약 모델의 호버·하이라이트·회수를 처리합니다.</summary>
public class AmmoPickup : MonoBehaviour
{
    [Header("Ammo model in Resources")]
    public string ammoResourcePath = "Weapons/Ammo/Ammo";

    [Header("Display")]
    public float hoverHeight = 1.25f;
    public float hoverAmplitude = 0.2f;
    public float hoverFrequency = 2f;
    public float rotationSpeed = 45f;
    public float displayScale = 5f;

    [Header("Collection")]
    public float pickupDistance = 1.5f;
    public float highlightDistance = 3f;
    public Color highlightColor = new Color(1f, 0.9f, 0.5f, 1f);
    [Range(0f, 1f)] public float highlightStrength = 0.35f;

    private Transform player;
    private PlayerUI playerUI;
    private Transform ammoVisual;
    private float hoverPhase;
    private RendererMaterialState[] rendererStates;
    private bool isHighlighted;

    /// <summary>하이라이트 해제 시 복원할 Renderer 재질 색상 정보를 보관합니다.</summary>
    private struct RendererMaterialState
    {
        public Renderer renderer;
        public int materialIndex;
        public string colorProperty;
        public Color originalColor;
    }

    public static AmmoPickup Spawn(Vector3 position)
    {
        GameObject pickupObject = new GameObject("AmmoPickup");
        pickupObject.transform.position = position;
        return pickupObject.AddComponent<AmmoPickup>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;

        playerUI = FindFirstObjectByType<PlayerUI>();

        GameObject ammoPrefab = Resources.Load<GameObject>(ammoResourcePath);
        if (ammoPrefab == null)
        {
            Debug.LogError($"[AmmoPickup] Resources에서 Ammo 모델을 찾지 못했습니다: {ammoResourcePath}", this);
            enabled = false;
            return;
        }

        GameObject visual = Instantiate(ammoPrefab, transform);
        visual.name = "Ammo_Display";
        visual.transform.localPosition = Vector3.up * hoverHeight;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one * displayScale;
        ammoVisual = visual.transform;

        foreach (Collider visualCollider in visual.GetComponentsInChildren<Collider>())
            visualCollider.enabled = false;

        CacheRendererColors(visual);

        hoverPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    // AI활용코드: 떨어진 탄약이 작거나 어두워 식별하기 어려웠던 문제를 보완했습니다.
    // 표시 모델 스케일과 노란 하이라이트를 적용하고, 가까이 다가가면 현재 무기 탄창 크기만큼 예비 탄약에 더합니다.
    private void Update()
    {
        if (ammoVisual != null)
        {
            float bob = Mathf.Sin(Time.time * hoverFrequency + hoverPhase) * hoverAmplitude;
            ammoVisual.localPosition = Vector3.up * (hoverHeight + bob);
            ammoVisual.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }

        if (player == null)
            return;

        float distanceSquared = (player.position - transform.position).sqrMagnitude;
        bool nearby = distanceSquared <= highlightDistance * highlightDistance;
        if (nearby != isHighlighted)
        {
            isHighlighted = nearby;
            SetHighlighted(nearby);
        }

        if (distanceSquared <= pickupDistance * pickupDistance && playerUI != null)
        {
            int ammoAmount = playerUI.CurrentMagazineCapacity;
            playerUI.AddReserveAmmo(ammoAmount);
            Destroy(gameObject);
        }
    }

    private void CacheRendererColors(GameObject visual)
    {
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
        var states = new System.Collections.Generic.List<RendererMaterialState>();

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
}
