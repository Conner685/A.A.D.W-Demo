using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using Steamworks;
using Steamworks.Data;
using System.Threading.Tasks;
using System.Collections; 

public class GameNetworkManager : MonoBehaviour
{
    public static GameNetworkManager instance { get; private set; }

    [Header("Core Assets")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Managers")]
    [SerializeField] private LobbyManager lobbyManager;
    [SerializeField] private ConnectionAndPlayerManager connectionManager;

    public bool IsHostStarted => connectionManager != null && connectionManager.IsHostStarted;

    public static event UnityAction OnLobbyCreated;
    public static event UnityAction<Lobby> OnLobbyEntered;
    public static event UnityAction OnLeftLobby;
    public static event UnityAction<Friend> OnPlayerJoined;
    public static event UnityAction<Friend> OnPlayerLeft;

    #region Event Invokers
    public void InvokeOnLobbyCreated() => OnLobbyCreated?.Invoke();
    public void InvokeOnLobbyEntered(Lobby lobby) => OnLobbyEntered?.Invoke(lobby);
    public void InvokeOnLeftLobby() => OnLeftLobby?.Invoke();
    public void InvokeOnPlayerJoined(Friend friend) => OnPlayerJoined?.Invoke(friend);
    public void InvokeOnPlayerLeft(Friend friend) => OnPlayerLeft?.Invoke(friend);
    public LobbyManager LobbyManager => lobbyManager;
    #endregion

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        connectionManager.playerPrefab = this.playerPrefab;
        connectionManager.mainMenuSceneName = this.mainMenuSceneName;
    }

    public async Task CreateLobby(string lobbyName, int maxMembers, string mapName)
    {
        await lobbyManager.CreateLobby(lobbyName, maxMembers, mapName);
    }

    public async Task<Lobby[]> FindLobbies()
    {
        return await lobbyManager.FindLobbies();
    }

    public async Task JoinLobby(Lobby lobby)
    {
        await lobbyManager.JoinLobby(lobby);
    }

    public void EnterGame()
    {
        if (IsHostStarted && lobbyManager.CurrentLobby.HasValue)
        {
            StartGame();
        }
    }

    public void StartGame()
    {
        if (!IsHostStarted) return;

        string mapToLoad = lobbyManager.CurrentLobby?.GetData("map");
        if (string.IsNullOrEmpty(mapToLoad))
        {
            mapToLoad = "FiringRange"; // Default map
        }

        Debug.Log($"StartGame called. Starting coroutine to load scene '{mapToLoad}' when ready.");
        StartCoroutine(LoadSceneWhenReady_Coroutine(mapToLoad));
    }

    private IEnumerator LoadSceneWhenReady_Coroutine(string sceneName)
    {
        float timeout = 0f;
        float maxWaitTime = 5f; 

        while (NetworkManager.Singleton.SceneManager == null && timeout < maxWaitTime)
        {
            Debug.Log("Waiting for NetworkManager.SceneManager to be ready...");
            yield return new WaitForSeconds(0.1f); 
            timeout += 0.1f;
        }

        if (NetworkManager.Singleton.SceneManager != null)
        {
            Debug.Log($"SceneManager is ready! Loading scene: {sceneName}");
            NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
        else
        {
            Debug.LogError("Timed out waiting for NetworkManager.SceneManager to initialize. Scene load failed. This points to a deeper issue with the Netcode package in your project.");
        }
    }

    public void Disconnect(bool isQuitting = false)
    {
        connectionManager.Shutdown();
        lobbyManager.LeaveLobby();
        if (!isQuitting)
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void OnApplicationQuit()
    {
        Disconnect(true);
    }
}