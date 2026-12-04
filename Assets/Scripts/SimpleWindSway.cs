
using UnityEngine;

public class SimpleWindSway : MonoBehaviour
{
    [Header("Sway Settings")]
    public float swayAngle = 2.0f;
    public float swaySpeed = 1.5f;
    public Vector3 windDirection = new Vector3(1f, 0f, 0.4f);

    [Header("Variation")]
    public float phaseOffsetRange = 10f;

    private Quaternion initialRotation;
    private float phaseOffset;
    private Vector3 normalizedAxis;

    void Start()
    {
        initialRotation = transform.localRotation;
        phaseOffset = Random.Range(0f, phaseOffsetRange);

        Vector3 dir = windDirection.sqrMagnitude > 0.0001f ? windDirection.normalized : Vector3.right;
        normalizedAxis = Vector3.Cross(Vector3.up, dir).normalized;
        if (normalizedAxis.sqrMagnitude < 0.0001f)
        {
            normalizedAxis = Vector3.forward;
        }
    }

    void Update()
    {
        float wave = Mathf.Sin((Time.time * swaySpeed) + phaseOffset) * swayAngle;
        Quaternion swayRot = Quaternion.AngleAxis(wave, normalizedAxis);
        transform.localRotation = initialRotation * swayRot;
    }
}