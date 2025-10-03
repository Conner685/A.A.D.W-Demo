using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class PlayerHealthController : NetworkBehaviour
{
    [SerializeField] private MovementModifierController modifierController;
    [SerializeField] private Camera playerCamera;

    [Header("Limb Health Values")]
    [SerializeField] private float headHealth = 30f;
    [SerializeField] private float chestHealth = 60f;
    [SerializeField] private float armHealth = 25f;
    [SerializeField] private float legHealth = 40f;

    [Header("Debuff Settings")]
    [SerializeField] private float oneLegCrippledSpeedMultiplier = 0.7f;
    [SerializeField] private float twoLegsCrippledSpeedMultiplier = 0.4f;

    private List<LimbHealth> limbs = new List<LimbHealth>();

    private NetworkVariable<bool> isDead = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> leftLegCrippled = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> rightLegCrippled = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> leftArmCrippled = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> rightArmCrippled = new NetworkVariable<bool>(false);

    public bool IsOneArmCrippled => leftArmCrippled.Value ^ rightArmCrippled.Value;
    public bool AreBothArmsCrippled => leftArmCrippled.Value && rightArmCrippled.Value;
    public bool IsDead() => isDead.Value;

    public override void OnNetworkSpawn()
    {
        GetComponentsInChildren(true, limbs);

        if (IsServer)
        {
            isDead.Value = false;
            foreach (var limb in limbs)
            {
                switch (limb.bodyPart)
                {
                    case BodyPart.Head:
                        limb.Initialize(headHealth);
                        break;
                    case BodyPart.Chest:
                        limb.Initialize(chestHealth);
                        break;
                    case BodyPart.LeftArm:
                    case BodyPart.RightArm:
                        limb.Initialize(armHealth);
                        break;
                    case BodyPart.LeftLeg:
                    case BodyPart.RightLeg:
                        limb.Initialize(legHealth);
                        break;
                }
            }
        }
    }

    // ===SERVER-SIDE LOGIC===
    public void OnlimbCrippled(BodyPart crippledPart)
    {
        if (!IsServer || isDead.Value) return;

        OnLimbCrippledClientRpc(crippledPart); // Makes Client side request
    }

    public void TakeDamage(BodyPart bodyPart, float damageAmount)
    {
        if (!IsServer || isDead.Value) return;

        foreach (var limb in limbs)
        {
            if (limb.bodyPart == bodyPart)
            {
                limb.currentHealth.Value = Mathf.Max(0, limb.currentHealth.Value - damageAmount);
                break;
            }
        }
    }

    // ===CLIENT-SIDE LOGIC===
    [ServerRpc(RequireOwnership = false)] // Makes Request to deal damage
    public void RequestDamageServerRpc(BodyPart bodyPart, float damageAmount)
    {
        TakeDamage(bodyPart, damageAmount);
    }

    // Broadcasts to clients
    [ClientRpc]
    private void OnLimbCrippledClientRpc(BodyPart crippledPart)
    {
        Debug.Log($"Client {OwnerClientId} recieved OnLimbClientRpc for {crippledPart}");
        switch (crippledPart)
        {
            case BodyPart.Head:
            case BodyPart.Chest:
                if (!isDead.Value) Die();
                break;

            case BodyPart.LeftLeg:
                if (IsServer) leftLegCrippled.Value = true;
                if (IsOwner) ApplyMovementDebuff();
                break;

            case BodyPart.RightLeg:
                if (IsServer) rightLegCrippled.Value = true;
                if (IsOwner) ApplyMovementDebuff();
                break;

            case BodyPart.LeftArm:
                if (IsServer) leftArmCrippled.Value = true;
                if (IsOwner) HandleArmDebuff();
                break;

            case BodyPart.RightArm:
                if (IsServer) rightArmCrippled.Value = true;
                if (IsOwner) HandleArmDebuff();
                break;
        }
    }

    private void ApplyMovementDebuff()
    {
        if (modifierController == null) return;

        float currentMultiplier = 1.0f;

        if (leftLegCrippled.Value && rightLegCrippled.Value)
        {
            currentMultiplier = twoLegsCrippledSpeedMultiplier;
            Debug.Log("Both Legs Dead");
        }
        else if (leftLegCrippled.Value || rightLegCrippled.Value)
        {
            currentMultiplier = oneLegCrippledSpeedMultiplier;
            Debug.Log("One Leg Dead");
        }

        var speedModifier = new MovementModifier("CrippledLegs", MovementAttribute.WalkSpeed, currentMultiplier);
        modifierController.AddModifier(speedModifier);
    }

    private void HandleArmDebuff()
    {
        if (AreBothArmsCrippled)
        {
            Debug.Log("Both Arms Crippled");
        }
        else if (IsOneArmCrippled)
        {
            Debug.Log("One Arm Crippled");
        }
    }

    private void Die()
    {
        if (IsServer) isDead.Value = true;

        Debug.Log($"Player {OwnerClientId} has died.");

        if (IsOwner)
        {
            GetComponent<LocalPlayerController>().enabled = false;
            GetComponent<PlayerMovement>().enabled = false;
            GetComponent<CapsuleCollider>().enabled = false;
            var rootRb = GetComponent<Rigidbody>();
            if (rootRb) rootRb.isKinematic = true;
        }

        Rigidbody[] ragdollRigidbodies = GetComponentsInChildren<Rigidbody>();
        foreach (Rigidbody rb in ragdollRigidbodies)
        {
            if (rb.gameObject != this.gameObject)
            {
                rb.isKinematic = false;
            }
        }
    }
}
