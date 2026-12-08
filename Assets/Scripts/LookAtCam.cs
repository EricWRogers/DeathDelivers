using UnityEngine;

public class LookAtCam : MonoBehaviour
{
    [Header("References")]
    public Camera camera;
    public Transform body;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (camera == null)
            camera = Camera.main;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void LateUpdate()
    {
        if (camera != null)
        {
            body.LookAt(camera.transform);
        }
    }
}
