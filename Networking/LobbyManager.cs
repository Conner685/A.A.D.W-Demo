// LobbyManager.cs
using UnityEngine;
using Steamworks;
using Steamworks.Data;
using System.Threading.Tasks;

/// <summary>
/// Manages all Steam lobby functionality. Correctly differentiates between a host and client entering a lobby.
/// </summary>
public class LobbyManager : MonoBehaviour
{
    public Lobby? CurrentLobby { get; private set; } = null;
    private const string GameIdKey = "AADW_Game";
    private (string lobbyName, string mapName) lobbyCreationData;

    private void Start()
    {
        SteamMatchmaking.OnLobbyCreated += OnLobbyCreatedCallback;
        SteamMatchmaking.OnLobbyEntered += OnLobbyEnteredCallback;
        SteamMatchmaking.OnLobbyMemberJoined += OnLobbyMemberJoinedCallback;
        SteamMatchmaking.OnLobbyMemberLeave += OnLobbyMemberLeftCallback;
        SteamFriends.OnGameLobbyJoinRequested += OnGameLobbyJoinRequestedCallback;
    }

    private void OnDestroy()
    {
        SteamMatchmaking.OnLobbyCreated -= OnLobbyCreatedCallback;
        SteamMatchmaking.OnLobbyEntered -= OnLobbyEnteredCallback;
        SteamMatchmaking.OnLobbyMemberJoined -= OnLobbyMemberJoinedCallback;
        SteamMatchmaking.OnLobbyMemberLeave -= OnLobbyMemberLeftCallback;
        SteamFriends.OnGameLobbyJoinRequested -= OnGameLobbyJoinRequestedCallback;
    }

    public async Task CreateLobby(string lobbyName, int maxMembers, string mapName)
    {
        lobbyCreationData = (lobbyName, mapName);
        await SteamMatchmaking.CreateLobbyAsync(maxMembers);
    }

    private void OnLobbyCreatedCallback(Result result, Lobby lobby)
    {
        if (result != Result.OK)
        {
            Debug.LogError($"Lobby could not be created! Result: {result}");
            return;
        }

        CurrentLobby = lobby;

        lobby.SetPublic();
        lobby.SetData("Name", string.IsNullOrEmpty(lobbyCreationData.lobbyName) ? $"{SteamClient.Name}'s Game" : lobbyCreationData.lobbyName);
        lobby.SetData("map", lobbyCreationData.mapName);
        lobby.SetData("GameID", GameIdKey);
        lobby.SetJoinable(true);

        Debug.Log($"Lobby created: {lobby}");

        GameNetworkManager.instance.InvokeOnLobbyCreated();
    }

    private void OnLobbyEnteredCallback(Lobby lobby)
    {
        CurrentLobby = lobby;
        Debug.Log($"Entered lobby: {lobby.Id}. Firing OnLobbyEntered event.");
        GameNetworkManager.instance.InvokeOnLobbyEntered(lobby);
    }

    public async Task JoinLobby(Lobby lobby)
    {
        if (await lobby.Join() != RoomEnter.Success)
        {
            Debug.LogError("Failed to join lobby.");
        }
    }

    private async void OnGameLobbyJoinRequestedCallback(Lobby lobby, SteamId friendSteamId)
    {
        await JoinLobby(lobby);
    }

    public void LeaveLobby()
    {
        CurrentLobby?.Leave();
        CurrentLobby = null;
        GameNetworkManager.instance.InvokeOnLeftLobby();
    }

    public async Task<Lobby[]> FindLobbies()
    {
        try
        {
            //var lobbies = await SteamMatchmaking.LobbyList.WithKeyValue("GameID", GameIdKey).RequestAsync();
            var lobbies = await SteamMatchmaking.LobbyList.WithKeyValue("GameID", GameIdKey).FilterDistanceWorldwide().RequestAsync();

            if (lobbies == null)
            {
                Debug.LogWarning("Lobby request returned null.");
                return new Lobby[0];
            }
            Debug.Log($"Found {lobbies.Length} lobbies.");
            return lobbies;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error fetching lobbies: " + e);
            return new Lobby[0];
        }
    }

    private void OnLobbyMemberJoinedCallback(Lobby lobby, Friend friend) => GameNetworkManager.instance.InvokeOnPlayerJoined(friend);
    private void OnLobbyMemberLeftCallback(Lobby lobby, Friend friend) => GameNetworkManager.instance.InvokeOnPlayerLeft(friend);
}