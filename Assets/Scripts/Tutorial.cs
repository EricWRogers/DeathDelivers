using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class Tutorial : MonoBehaviour
{
    [Header("Canvases")]
    public GameObject tutorialCanvas;
    public GameObject mainUICanvas;

    [Header("Stamp Scale Animation (Stays in Corner)")]
    public Vector3 enlargedScale = new Vector3(17.78f, 11.78f, 10.67f);
    public float animDuration = 0.5f;

    [Header("Tutorial Lists (Drag Disabled Objects in Order)")]
    public List<GameObject> textObjects = new List<GameObject>();
    public List<GameObject> portraitObjects = new List<GameObject>();

    [Header("Input Prompts")]
    public GameObject controllerInputPrompt;
    public GameObject keyboardInputPrompt;
    public AudioSource MainMusic;

    private int currentIndex = 0;
    private int totalSteps = 0;
    private bool isTutorialActive = false;
    private bool isAnimating = false;
    private bool isUsingGamepad = false;

    private Vector3 smallStampScale;

    void Start()
    {
        StartTutorial();
    }

    void StartTutorial()
    {
        // Show controller prompts by default if a gamepad is connected, otherwise keyboard
        isUsingGamepad = Gamepad.current != null;
        UpdatePromptVisuals();

        totalSteps = Mathf.Max(textObjects.Count, portraitObjects.Count);

        if (totalSteps == 0)
        {
            EndTutorial();
            return;
        }

        // Hide ALL text and ALL portraits at the very start
        foreach (GameObject txt in textObjects)
        {
            if (txt != null) txt.SetActive(false);
        }

        foreach (GameObject portrait in portraitObjects)
        {
            if (portrait != null) portrait.SetActive(false);
        }

        currentIndex = 0;

        // Swap canvases and freeze the game
        tutorialCanvas.SetActive(true);
        mainUICanvas.SetActive(false);
        Time.timeScale = 0f;

        // Unlock cursor so the player can click
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(IntroStampSequence());
    }

    IEnumerator IntroStampSequence()
    {
        isAnimating = true;

        GameObject firstPortrait = GetFirstObject(portraitObjects);

        if (firstPortrait != null)
        {
            RectTransform firstStampRect = firstPortrait.GetComponent<RectTransform>();
            smallStampScale = firstStampRect.localScale;
            firstPortrait.SetActive(true);

            yield return null;
            yield return StartCoroutine(AnimateStampScale(firstStampRect, smallStampScale, enlargedScale, animDuration));
        }

        GameObject firstText = GetFirstObject(textObjects);
        if (firstText != null)
        {
            firstText.SetActive(true);
        }

        isAnimating = false;
        isTutorialActive = true;
    }

    void Update()
    {
        // Always listen for device switching (even during the intro stamp animation)
        DetectActiveInputDevice();

        if (!isTutorialActive || isAnimating) return;

        bool clickedMouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool pressedGamepad = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

        if (clickedMouse || pressedGamepad)
        {
            AdvanceTutorial();
        }
    }

    void DetectActiveInputDevice()
    {
        // 1. Check if any gamepad button was pressed or left stick moved
        if (Gamepad.current != null)
        {
            bool stickMoved = Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.04f;
            bool buttonPressed = false;

            foreach (InputControl control in Gamepad.current.allControls)
            {
                if (control is ButtonControl button && button.wasPressedThisFrame)
                {
                    buttonPressed = true;
                    break;
                }
            }

            if ((stickMoved || buttonPressed) && !isUsingGamepad)
            {
                isUsingGamepad = true;
                UpdatePromptVisuals();
                return;
            }
        }

        // 2. Check if any keyboard key was pressed or mouse clicked/moved
        bool keyboardPressed = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool mouseUsed = Mouse.current != null &&
            (Mouse.current.leftButton.wasPressedThisFrame ||
             Mouse.current.rightButton.wasPressedThisFrame ||
             Mouse.current.delta.ReadValue().sqrMagnitude > 4f);

        if ((keyboardPressed || mouseUsed) && isUsingGamepad)
        {
            isUsingGamepad = false;
            UpdatePromptVisuals();
        }
    }

    void UpdatePromptVisuals()
    {
        if (controllerInputPrompt != null)
        {
            controllerInputPrompt.SetActive(isUsingGamepad);
        }

        if (keyboardInputPrompt != null)
        {
            keyboardInputPrompt.SetActive(!isUsingGamepad);
        }
    }

    void AdvanceTutorial()
    {
        SetStepActive(currentIndex, false);
        currentIndex++;

        if (currentIndex < totalSteps)
        {
            SetStepActive(currentIndex, true);
        }
        else
        {
            StartCoroutine(OutroStampSequence());
        }
    }

    IEnumerator OutroStampSequence()
    {
        isTutorialActive = false;
        isAnimating = true;

        GameObject lastPortrait = GetLastObject(portraitObjects);

        if (lastPortrait != null)
        {
            RectTransform lastStampRect = lastPortrait.GetComponent<RectTransform>();
            lastPortrait.SetActive(true);

            Vector3 startScale = lastStampRect.localScale;
            yield return StartCoroutine(AnimateStampScale(lastStampRect, startScale, smallStampScale, animDuration));
        }

        isAnimating = false;
        EndTutorial();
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

    GameObject GetFirstObject(List<GameObject> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) return list[i];
        }
        return null;
    }

    GameObject GetLastObject(List<GameObject> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] != null) return list[i];
        }
        return null;
    }

    void SetStepActive(int index, bool isActive)
    {
        if (index < textObjects.Count && textObjects[index] != null)
        {
            textObjects[index].SetActive(isActive);
        }

        if (index < portraitObjects.Count && portraitObjects[index] != null)
        {
            portraitObjects[index].SetActive(isActive);
        }
    }

    void EndTutorial()
    {
        tutorialCanvas.SetActive(false);
        mainUICanvas.SetActive(true);
        Time.timeScale = 1f;
        MainMusic.Play();
    }
}
