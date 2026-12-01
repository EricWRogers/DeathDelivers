
using UnityEngine;

public class FireHydrantDestruction : MonoBehaviour
{
    [Header("Hydrant Components")]
    [SerializeField] private Rigidbody hydrantTop;
    [SerializeField] private ParticleSystem[] waterEffects;

    [Header("Destruction Settings")]
    [SerializeField] private float breakForce = 6f;
    [SerializeField] private float spinForce = 3f;

    private bool isBroken = false;

    public void BreakHydrant(Vector3 direction)
    {
        if (isBroken || hydrantTop == null) return;

        isBroken = true;

        // Detach the top from the hydrant
        hydrantTop.transform.SetParent(null, true);

    
        hydrantTop.isKinematic = false;

        // Launch the top upward and outward^^
        hydrantTop.AddForce(
            (direction.normalized + Vector3.up).normalized
            * breakForce,
            ForceMode.Impulse
        );

        // Make the top spin
        hydrantTop.AddTorque(
            Random.onUnitSphere * spinForce,
            ForceMode.Impulse
        );

        // Activate the water effects
        foreach (ParticleSystem effect in waterEffects)
        {
            if (effect != null)
                effect.Play();
        }
    }

    //[ContextMenu("Test Hydrant Destruction")]
    //private void TestDestruction()
    //{
        //if (!Application.isPlaying) return;

        //BreakHydrant(Vector3.right);
    //}
}
