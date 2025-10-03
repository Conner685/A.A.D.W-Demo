using UnityEngine;

public class CharacterRig : MonoBehaviour
{
    [Header("Model Dependant Points")]
    [Tooltip("The transform representing the camera's position when standing.")]
    public Transform cameraPoint;

    [Tooltip("The transform representing the camera's position when crouching.")]
    public Transform crouchPoint;

    [Tooltip("The transform where the gun will be held and aimed from.")]
    public Transform gunHolder;
}