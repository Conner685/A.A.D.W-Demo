using UnityEngine;

public class MouseMovement : MonoBehaviour
{
    [Header("Player Orientation")]
    [SerializeField]
    private Transform orientation; 
    [SerializeField]
    private Transform camHolder; 

    [Header("Input Settings")]
    [SerializeField]
    private float xSens = 30f;
    [SerializeField]
    private float ySens = 30f;

    [Header("Look Limits")]
    [SerializeField]
    private float topLookLimit = 90f;
    [SerializeField]
    private float bottomLookLimit = -90f;

    private CharacterRig characterRig;

    private float xRotation = 0f;
    private float yRotation = 0f;

    void Start()
    {
        characterRig = GetComponentInChildren<CharacterRig>();
        if (characterRig == null)
        {
            Debug.LogError("MouseMovement could not find a CharacterRig component on any child object!", this);
            enabled = false; 
        }
    }

    public void ReceiveLookInput(Vector2 lookDelta, bool isCrouching, GunManipulation gunManipulation)
    {
        if (!enabled || characterRig == null) return;

        if (isCrouching)
        {
            //camHolder.position = characterRig.crouchPoint.position;
        }
        else
        {
            //camHolder.position = characterRig.cameraPoint.position;
        }

        camHolder.position = characterRig.cameraPoint.position;

        float mouseX = lookDelta.x * xSens * 0.01f;
        float mouseY = lookDelta.y * ySens * 0.01f;

        xRotation -= mouseY;
        yRotation += mouseX;
        xRotation = Mathf.Clamp(xRotation, bottomLookLimit, topLookLimit);

        camHolder.rotation = Quaternion.Euler(xRotation, yRotation, 0f);
        orientation.rotation = Quaternion.Euler(0, yRotation, 0);

        if (gunManipulation != null)
        {
            gunManipulation.UpdateGunPosition(mouseX, mouseY, xRotation);
        }
    }
}