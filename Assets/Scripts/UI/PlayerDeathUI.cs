using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>화면을 어둡게 전환하고 사망/스테이지 완료 메시지를 표시한 뒤 Space 재시작을 처리합니다.</summary>
public sealed class PlayerDeathUI : MonoBehaviour
{
    [Header("Death screen timing")]
    [Min(0f)] public float fadeDuration = 2f;
    [Min(0f)] public float replayPromptDelay = 1f;
    [Range(0f, 1f)] public float finalFadeAlpha = 1f;
    [Header("Text appearance")]
    public Color deathTextColor = new Color(1f, 0.08f, 0.08f, 1f);
    [Min(1f)] public float deathTextSize = 48f;
    [Min(1f)] public float replayTextSize = 26f;

    private GameObject overlay;
    private Image fadeImage;
    private TMP_Text deathText;
    private TMP_Text replayText;
    private bool sequenceStarted;
    private bool replayAvailable;
    private string replaySceneName = "Stage_1";
    private string titleMessage = "You Are Dead...!";
    private Color titleColor;

    private void Awake()
    {
        titleColor = deathTextColor;
        BuildOverlay();
    }

    public void ShowDeathSequence()
    {
        if (sequenceStarted)
            return;

        sequenceStarted = true;
        replaySceneName = "Stage_1";
        titleMessage = "You Are Dead...!";
        titleColor = deathTextColor;
        overlay.SetActive(true);
        StartCoroutine(PlaySequence());
    }

    public void ShowCompletionSequence(string sceneToReplay = "Stage_1")
    {
        if (sequenceStarted)
            return;

        sequenceStarted = true;
        replaySceneName = string.IsNullOrWhiteSpace(sceneToReplay) ? "Stage_1" : sceneToReplay;
        titleMessage = "Stage Completed";
        titleColor = Color.white;
        overlay.SetActive(true);
        StartCoroutine(PlaySequence());
    }

    // AI활용코드: 사망 및 스테이지 완료 이후 씬마다 다른 재시작 목표를 사용하도록 수정했습니다.
    // 사망은 Stage 1에서 다시 시작하고, 완료 화면의 Space 입력은 지정한 재시작 씬을 열립니다.
    private void Update()
    {
        if (replayAvailable && Input.GetKeyDown(KeyCode.Space))
        {
            replayAvailable = false;
            Time.timeScale = 1f;
            StageRunState.ClearRifle();
            SceneManager.LoadScene(replaySceneName);
        }
    }

    /// <summary>비활성 시간 기준 페이드, 제목 표시, 재시작 안내 순서로 화면 연출을 재생합니다.</summary>
    private IEnumerator PlaySequence()
    {
        float duration = Mathf.Max(0f, fadeDuration);
        if (duration <= 0f)
        {
            fadeImage.color = new Color(0f, 0f, 0f, finalFadeAlpha);
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(0f, finalFadeAlpha, Mathf.Clamp01(elapsed / duration));
                fadeImage.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }
        }

        deathText.text = titleMessage;
        deathText.color = titleColor;
        deathText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, replayPromptDelay));
        replayText.gameObject.SetActive(true);
        replayAvailable = true;
    }

    private void BuildOverlay()
    {
        overlay = new GameObject("PlayerDeathOverlay", typeof(RectTransform));
        overlay.transform.SetParent(transform, false);

        RectTransform overlayRect = (RectTransform)overlay.transform;
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        GameObject fadeObject = new GameObject("Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fadeObject.transform.SetParent(overlay.transform, false);
        RectTransform fadeRect = (RectTransform)fadeObject.transform;
        fadeRect.anchorMin = Vector2.zero;
        fadeRect.anchorMax = Vector2.one;
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;
        fadeImage = fadeObject.GetComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0f);
        fadeImage.raycastTarget = true;

        deathText = CreateText("DeathText", "You Are Dead...!", deathTextSize,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), deathTextColor);
        replayText = CreateText("ReplayText", "Press Space to Replay", replayTextSize,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), Color.white);
        deathText.transform.SetAsLastSibling();
        replayText.transform.SetAsLastSibling();
        deathText.gameObject.SetActive(false);
        replayText.gameObject.SetActive(false);
        overlay.SetActive(false);
    }

    private TMP_Text CreateText(string objectName, string message, float size, Vector2 anchor, Vector2 position, Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(overlay.transform, false);
        RectTransform rect = (RectTransform)textObject.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(900f, size * 1.8f);

        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = message;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }
}
