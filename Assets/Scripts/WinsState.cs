using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class WinsState : MonoBehaviour
{
    [Header("Win Condition")]
    public int flagsToWin = 5;

    [Header("Canvases & Panels")]
    public GameObject winCanvas;
    public GameObject mainUIPanel;

    [Header("Stamp Scale Animation (Stays in Corner)")]
    public Vector3 enlargedScale = new Vector3(17.78f, 11.78f, 10.67f);
    public float animDuration = 0.5f;

    [Header("Paper & Portrait Burn Animation")]
    public Graphic paperImage;        // Drag your 'Card' RawImage/Image here
    public float burnDuration = 1.2f; // How long it takes for the card & portrait to burn away
    private Material paperBurnInstance;

    [Header("Win Dialogue Lists (Drag Disabled Objects in Order)")]
    public List<GameObject> textObjects = new List<GameObject>();
    public List<GameObject> portraitObjects = new List<GameObject>();

    [Header("Audio (Optional)")]
    public AudioSource winMusic;

    private int currentIndex = 0;
    private int totalSteps = 0;
    private bool isWinActive = false;
    private bool isAnimating = false;
    private bool hasWon = false;
    public AudioSource MainMusic;

    private Vector3 smallStampScale;
    private bool hasSavedInitialScale = false;

    void Start()
    {
        Time.timeScale = 1f;
        CheckPoint.checkPointCount = 0;

        // Create a temporary instance of the burn material so it starts unburned (0)
        if (paperImage != null && paperImage.material != null)
        {
            paperBurnInstance = Instantiate(paperImage.material);
            paperImage.material = paperBurnInstance;
            paperBurnInstance.SetFloat("_BurnAmount", 0f);
        }

        if (winCanvas != null)
        {
            winCanvas.SetActive(false);
        }
    }

    void Update()
    {
        if (!hasWon && CheckPoint.checkPointCount >= flagsToWin)
        {
            TriggerWinState();
        }

        if (isWinActive && !isAnimating && WasAdvancePressed())
        {
            AdvanceDialogue();
        }
    }

    public void TriggerWinState()
    {
        if (hasWon) return;
        hasWon = true;
        isWinActive = true;
        MainMusic.Stop();

        Time.timeScale = 0f;

        if (mainUIPanel != null) mainUIPanel.SetActive(false);
        if (winCanvas != null) winCanvas.SetActive(true);
        if (winMusic != null) winMusic.Play();

        totalSteps = Mathf.Max(textObjects.Count, portraitObjects.Count);

        foreach (GameObject txt in textObjects)
        {
            if (txt != null) txt.SetActive(false);
        }

        foreach (GameObject portrait in portraitObjects)
        {
            if (portrait != null) portrait.SetActive(false);
        }

        if (totalSteps > 0)
        {
            ShowStep(0);
        }
    }

    void AdvanceDialogue()
    {
        if (currentIndex < textObjects.Count && textObjects[currentIndex] != null)
            textObjects[currentIndex].SetActive(false);

        if (currentIndex < portraitObjects.Count && portraitObjects[currentIndex] != null)
            portraitObjects[currentIndex].SetActive(false);

        currentIndex++;

        if (currentIndex < totalSteps)
        {
            ShowStep(currentIndex);
        }
        else
        {
            StartCoroutine(OutroStampSequence());
        }
    }

    void ShowStep(int index)
    {
        if (index < textObjects.Count && textObjects[index] != null)
        {
            textObjects[index].SetActive(true);
        }

        if (index < portraitObjects.Count && portraitObjects[index] != null)
        {
            GameObject currentPortrait = portraitObjects[index];
            RectTransform stampRect = currentPortrait.GetComponent<RectTransform>();
            currentPortrait.SetActive(true);

            if (!hasSavedInitialScale)
            {
                smallStampScale = stampRect.localScale;
                hasSavedInitialScale = true;
            }

            if (index == 0)
            {
                StartCoroutine(PlayStepGrowAnimation(stampRect));
            }
            else
            {
                stampRect.localScale = enlargedScale;
            }
        }
    }

    IEnumerator PlayStepGrowAnimation(RectTransform target)
    {
        isAnimating = true;
        yield return StartCoroutine(AnimateStampScale(target, smallStampScale, enlargedScale, animDuration));
        isAnimating = false;
    }

    IEnumerator OutroStampSequence()
    {
        isWinActive = false;
        isAnimating = true;

        GameObject lastPortrait = GetLastObject(portraitObjects);
        Material portraitBurnInstance = null;

        if (lastPortrait != null)
        {
            RectTransform lastStampRect = lastPortrait.GetComponent<RectTransform>();
            lastPortrait.SetActive(true);

            // Apply the same burn shader material to the portrait so it burns with the card
            Graphic portraitGraphic = lastPortrait.GetComponent<Graphic>();
            if (portraitGraphic != null && paperBurnInstance != null)
            {
                portraitBurnInstance = Instantiate(paperBurnInstance);
                portraitGraphic.material = portraitBurnInstance;
                portraitBurnInstance.SetFloat("_BurnAmount", 0f);
            }

            // Shrink the portrait back down first
            Vector3 startScale = lastStampRect.localScale;
            yield return StartCoroutine(AnimateStampScale(lastStampRect, startScale, smallStampScale, animDuration));
        }

        // Now burn both the Card and the Portrait away together
        if (paperBurnInstance != null)
        {
            yield return StartCoroutine(BurnPaperAndPortraitCoroutine(portraitBurnInstance, lastPortrait));
        }
        else if (lastPortrait != null)
        {
            lastPortrait.SetActive(false);
        }

        isAnimating = false;
        EndWinDialogue();
    }

    IEnumerator BurnPaperAndPortraitCoroutine(Material portraitMat, GameObject lastPortrait)
    {
        float elapsed = 0f;
        while (elapsed < burnDuration)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            elapsed += dt;

            float progress = Mathf.Clamp01(elapsed / burnDuration);
            paperBurnInstance.SetFloat("_BurnAmount", progress);

            if (portraitMat != null)
            {
                portraitMat.SetFloat("_BurnAmount", progress);
            }

            yield return null;
        }

        paperBurnInstance.SetFloat("_BurnAmount", 1f);
        if (portraitMat != null) portraitMat.SetFloat("_BurnAmount", 1f);

        if (paperImage != null) paperImage.gameObject.SetActive(false);
        if (lastPortrait != null) lastPortrait.SetActive(false);
    }

    IEnumerator AnimateStampScale(RectTransform target, Vector3 startScale, Vector3 endScale, float duration)
    {
        float elapsed = 0f;
        target.localScale = startScale;

        while (elapsed < duration)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            elapsed += dt;

            float progress = Mathf.Clamp01(elapsed / duration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            target.localScale = Vector3.Lerp(startScale, endScale, smoothProgress);

            yield return null;
        }

        target.localScale = endScale;
    }

    GameObject GetLastObject(List<GameObject> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] != null) return list[i];
        }
        return null;
    }

    void EndWinDialogue()
    {
        Debug.Log("Win dialogue finished!");
    }

    bool WasAdvancePressed()
    {
        bool keyPressed = Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
        bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool gamepadPressed = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

        return keyPressed || mousePressed || gamepadPressed;
    }
}
