using UnityEngine;

public class GunManipulation : MonoBehaviour
{
    [Header("Gun Deadzone Settings")]
    [SerializeField]
    private float maxDeadZoneAngle = 5f;
    [SerializeField]
    [Range(0f, 1f)]
    private float verticalFollowFactor = 0.6f;
    [SerializeField]
    private float swaySmoothSpeed = 10f;

    private CharacterRig characterRig;

    private Vector2 targetSwayOffset;
    private Vector2 currentSwayOffset;

    void Awake()
    {
        characterRig = GetComponentInChildren<CharacterRig>();
        if (characterRig == null)
        {
            Debug.LogError("Gun manipulation could not find a CharacterRig component on any child object!", this);
            enabled = false;
        }
    }

    public void UpdateGunPosition(float mouseX, float mouseY, float xRotation)
    {
        targetSwayOffset.x += mouseX;
        targetSwayOffset.y += mouseY;

        targetSwayOffset = Vector2.ClampMagnitude(targetSwayOffset, maxDeadZoneAngle);

        currentSwayOffset = Vector2.Lerp(currentSwayOffset, targetSwayOffset, Time.deltaTime * swaySmoothSpeed);

        float finalGunPitch = -currentSwayOffset.y + (xRotation * verticalFollowFactor);
        float finalGunYaw = currentSwayOffset.x;

        characterRig.gunHolder.localRotation = Quaternion.Euler(finalGunPitch, finalGunYaw, 0f);
    }
}
