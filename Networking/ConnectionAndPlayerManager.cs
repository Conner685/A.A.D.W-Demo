using UnityEngine;
using Unity.Netcode;
using Netcode.Transports.Facepunch;
using Steamworks.Data;
using System.Collections.Generic;
using System.Collections; 

public class ConnectionAndPlayerManager : MonoBehaviour
{
    private FacepunchTransport transport;

    [HideInInspector] public GameObject playerPrefab;
    [HideInInspector] public string mainMenuSceneName;

    private bool isHostStarted = false;
    public bool IsHostStarted => isHostStarted;

    private void Start()
    {
        transport = GetComponent<FacepunchTransport>();

        GameNetworkManager.OnLobbyCreated += StartHost;
        GameNetworkManager.OnLobbyEntered += StartClient;

        StartCoroutine(InitializeSceneManagement());
    }

    private void OnDestroy()
    {
        if (GameNetworkManager.instance != null)
        {
            GameNetworkManager.OnLobbyCreated -= StartHost;
            GameNetworkManager.OnLobbyEntered -= StartClient;
        }

        // Unsubscribe safely
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnSceneLoadComplete;
        }
    }

    private IEnumerator InitializeSceneManagement()
    {
        // Wait until NetworkManager is ready
        yield return new WaitUntil(() => NetworkManager.Singleton != null);

        // Then wait until its SceneManager is ready
        yield return new WaitUntil(() => NetworkManager.Singleton.SceneManager != null);

        Debug.Log("ConnectionAndPlayerManager: SceneManager is now valid. Subscribing to OnLoadEventCompleted.");
        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnSceneLoadComplete;
    }

    private void StartHost()
    {
        isHostStarted = true;
        NetworkManager.Singleton.StartHost();
    }

    private void StartClient(Lobby lobby)
    {
        if (isHostStarted) return;
        transport.targetSteamId = lobby.Owner.Id;
        NetworkManager.Singleton.StartClient();
    }

    public void Shutdown()
    {
        isHostStarted = false;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            //NetworkManager.Singleton.Shutdown();
        }
    }

    private void OnSceneLoadComplete(string sceneName, UnityEngine.SceneManagement.LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if (!NetworkManager.Singleton.IsServer)
        {
            return;
        }

        if (sceneName.Equals(mainMenuSceneName)) return;

        foreach (ulong clientId in clientsCompleted)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("Player Prefab is not assigned!");
                return;
            }
            GameObject playerInstance = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
            NetworkObject networkObject = playerInstance.GetComponent<NetworkObject>();
            networkObject.SpawnAsPlayerObject(clientId, true);
        }
    }
}