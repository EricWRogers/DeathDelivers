using UnityEngine;
using UnityEngine.InputSystem;

public class TutorialInputSwitcher : MonoBehaviour
{
    [Header("Input Reference")]
    public PlayerInput playerInput;

    [Header("Prompt Groups")]
    public GameObject keyboardPromptsGroup;
    public GameObject gamepadPromptsGroup;

    void Start()
    {
        OnControlsChanged();
    }

    public void OnControlsChanged()
    {
        if (playerInput == null) return;

        bool isGamepad = playerInput.currentControlScheme == "Gamepad";

        if (gamepadPromptsGroup != null)
        {
            gamepadPromptsGroup.SetActive(isGamepad);
        }

        if (keyboardPromptsGroup != null)
        {
            keyboardPromptsGroup.SetActive(!isGamepad);
        }
    }
}
