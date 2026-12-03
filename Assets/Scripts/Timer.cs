using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Timer : MonoBehaviour
{
    public float maxTime = 10f;
    public float timeBonusPerCheckpoint = 10f; // Adjustable in the Inspector
    private float timeRemaining;
    private int lastCheckPointCount = 0;

    [Header("UI Elements")]
    public TMP_Text timerText;
    
    [Header("Raw Image Fill Settings")]
    public RectTransform maskContainer; // Drag the 'Mask_Container' here
    private float maxHeight;            // Stores the starting height of the mask

    void Start()
    {
        timeRemaining = maxTime;
        lastCheckPointCount = CheckPoint.checkPointCount;

        // Remember the original maximum height of the mask container
        if (maskContainer != null)
        {
            maxHeight = maskContainer.rect.height;
        }
    }

    void Update()
    {
        // Check if a new checkpoint was reached
        if (CheckPoint.checkPointCount > lastCheckPointCount)
        {
            int checkpointsGained = CheckPoint.checkPointCount - lastCheckPointCount;
            AddTime(timeBonusPerCheckpoint * checkpointsGained);
            lastCheckPointCount = CheckPoint.checkPointCount;
        }

        if (timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;

            // 1. Update UI Text
            if (timerText != null)
                timerText.text = "Time: " + timeRemaining.ToString("0.00");

            // 2. Update Raw Image Mask Height
            if (maskContainer != null)
            {
                // Clamp01 prevents the mask from stretching taller than maxHeight if bonus time exceeds maxTime
                float timePercentage = Mathf.Clamp01(timeRemaining / maxTime);

                // Adjust the height of the masking container dynamically
                maskContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, maxHeight * timePercentage);
            }
        }
        else
        {
            timeRemaining = 0;
            if (timerText != null) timerText.text = "Time: 0.00";
            if (maskContainer != null) maskContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0);
        }
    }

    public void AddTime(float extraTime)
    {
        timeRemaining += extraTime;
    }
}

