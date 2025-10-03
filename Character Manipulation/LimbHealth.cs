using UnityEngine;
using Unity.Netcode;

public enum BodyPart
{
    Head,
    Chest,
    LeftArm,
    RightArm,
    LeftLeg,
    RightLeg
}

public class LimbHealth : NetworkBehaviour
{
    [SerializeField] public BodyPart bodyPart;

    public NetworkVariable<float> currentHealth = new NetworkVariable<float>();
    private PlayerHealthController healthController;
    private bool isCrippled = false;

    public override void OnNetworkSpawn()
    {
        healthController = GetComponentInParent<PlayerHealthController>();
        currentHealth.OnValueChanged += OnHealthChanged;
    }

    public override void OnNetworkDespawn()
    {
        currentHealth.OnValueChanged -= OnHealthChanged;
    }

    public void Initialize(float healthValue)
    {
        if (!IsServer) return;

        currentHealth.Value = healthValue;
        isCrippled = false;
    }

    private void OnHealthChanged(float previousValue, float newValue)
    {
        if (IsServer && !isCrippled && newValue <= 0)
        {
            isCrippled = true;
            if (healthController != null)
            {
                healthController.OnlimbCrippled(bodyPart);
            }
        }
    }
}
