using UnityEngine;
/// <summary>Subtle living idle motion for every board figure.</summary>
public sealed class ChessPieceIdleAnimator : MonoBehaviour
{
    private Vector3 restPosition;
    private float phase;
    private void Awake()
    {
        restPosition = transform.localPosition;
        phase = (gameObject.name.GetHashCode() & 1023) * .006f;
    }
    public void CaptureRestPosition()\n    {\n        restPosition = transform.localPosition;\n    }\n    private void Update()
    {
        float wave = Mathf.Sin(Time.time * 1.25f + phase);
        transform.localPosition = restPosition + Vector3.up * (.012f * wave);
    }
}