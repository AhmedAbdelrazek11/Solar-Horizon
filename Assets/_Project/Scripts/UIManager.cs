using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI; 

/// <summary>LEGACY: replaced by HudController + GameFlowManager. Not used in SolarSystem.unity.</summary>
[System.Obsolete("Legacy UI. Use HudController (dossier) + GameFlowManager (state / [I] key) instead.")]
public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("UI Elements")]
    public TextMeshProUGUI topScreenName;
    public Animator panelAnimator;

    [Header("Planet Details Panel")]
    public GameObject planetDetailsPanel;
    public TextMeshProUGUI detailNameText;
    public TextMeshProUGUI detailTypeText; 
    public TextMeshProUGUI detailDescText; 
    public Image detailPlanetImage; 

    public float fadeDuration = 0.5f;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        Color c = topScreenName.color; c.a = 0f; topScreenName.color = c;
        topScreenName.gameObject.SetActive(false);
        if (panelAnimator) panelAnimator.Play("New State", 0, 0f);

        if (planetDetailsPanel) planetDetailsPanel.SetActive(false);
    }

    public void ShowPlanetInfo(PlanetData data)
    {
        topScreenName.text = data.planetName;

        //  Glow 
        topScreenName.fontMaterial.SetColor(ShaderUtilities.ID_GlowColor, data.titleColor);

        topScreenName.gameObject.SetActive(true);

        if (panelAnimator) panelAnimator.SetBool("show", true);

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeText(1f));
    }

    public void HidePlanetInfo()
    {
        if (panelAnimator) panelAnimator.SetBool("show", false);

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeText(0f));
    }

    public void OpenPlanetDetails(PlanetData data)
    {
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        detailNameText.text = data.planetName;
        detailDescText.text = data.description;
        detailPlanetImage.sprite = data.planetIcon;

        planetDetailsPanel.SetActive(true);
    }

    public void ClosePlanetDetails()
    {
        Time.timeScale = 1f;

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        planetDetailsPanel.SetActive(false);
    }

    IEnumerator FadeText(float targetAlpha)
    {
        float startAlpha = topScreenName.color.a;
        float timer = 0;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            Color c = topScreenName.color;
            c.a = Mathf.Lerp(startAlpha, targetAlpha, timer / fadeDuration);
            topScreenName.color = c;
            yield return null;
        }
        if (targetAlpha == 0) topScreenName.gameObject.SetActive(false);
    }
}