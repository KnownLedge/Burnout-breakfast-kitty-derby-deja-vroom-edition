using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LobbyScript : MonoBehaviour
{
    //Mostly copy pasted from my networking project, very shoddy implementation of a lobby system

    //Functions learned from CodeMonkeys Lobby and Relay tutorial, however all UI and maingame connections are done by me
    // https://www.youtube.com/watch?v=-KDlEBfCBiU&t=1071s
    //https://www.youtube.com/watch?v=msPNJ2cxWfw&t=6s

    public List<string> MapSceneList;

    private Lobby hostLobby;
    private Lobby joinLobby;
    private Lobby currentLobby;
    private float heartbeatTimer;
    private float heartbeatTimerMax = 7f;
    private float lobbyUpdateTimer;
    private float lobbyUpdateTimerMax = 1.1f;
    public string playerName;
    public int IconID = 0;
    public int ColorID = 0;
    public TMP_InputField playerNameInputField;
    [SerializeField] private float lobbyUIDistance = 70f;

    [SerializeField] private GameObject lobbyList;
    [SerializeField] private GameObject lobbyUI;
    [SerializeField] private GameObject createLobbyButton;

    [SerializeField] private GameObject joinedLobbyUI;
    [SerializeField] private GameObject startLobbyButton;
    [SerializeField] private List<TMP_Text> joinedLobbyPlayerNames;
    [SerializeField] private List<Image> joinedLobbyPlayerBackground;
    [SerializeField] private List<Image> joinedLobbyPlayerIcons;
    [SerializeField] private NetworkPlayerCustomization customizationInfo;

    [SerializeField] private GameObject lobbySettingUI;

    [SerializeField] private Toggle LobbySetting_PrivateToggle;
    [SerializeField] private TMP_Text LobbySetting_MaxPlayersTextPrompt;
    [SerializeField] private Slider LobbySetting_MaxPlayersSlider;
    [SerializeField] private TMP_Dropdown LobbySetting_GMDropDown;
    [SerializeField] private TMP_Dropdown LobbySetting_ItemDropDown;
    [SerializeField] private TMP_Dropdown LobbySetting_MapRotDropDown;
    [SerializeField] private TMP_Dropdown LobbySetting_StartMapDropDown;
    [SerializeField] private TMP_InputField LobbySetting_ForceStartMap;


    [SerializeField] private int maxLobbyPlayerId = 5;
    [SerializeField] private string defaultGameScene = "RyanTestScene";

    private string targetGameScene = "RACESCENE";

    public RelayScript relayScript;

    public static string gamePlayerName = "Player";
    public static int gameIconID = 0;
    public static int gameColorID = 0;
    public static int expectedPlayers = 2;

    private string KEY_START_GAME = "0";

    private string KEY_GAMEMODE_S_ONE = "Game_Mode";
    private string KEY_ITEMOP_S_TWO = "Item Options";
    private string KEY_MAPOP_S_THREE = "Map Rotation";
    private string KEY_STARTMAP_S_FOUR = "Starting Map";

    private static string lobbyCode;

    private async void Start()
    {
        if (lobbyCode == null)
        {

            NetworkInfo.PLAYING_ONLINE = true;
            playerName = "Player" + UnityEngine.Random.Range(10, 99); //Placeholder player name incase player avoids setting it somehow

            await UnityServices.InitializeAsync();


            AuthenticationService.Instance.SignedIn += () =>
            {
                Debug.Log("Signed in " + AuthenticationService.Instance.PlayerId);
            };

            await AuthenticationService.Instance.SignInAnonymouslyAsync(); //makes new account

            Debug.Log(playerName);
        }
        else
        {
            customizationInfo.UpdateColor(gameColorID);
            customizationInfo.UpdateIcon(gameIconID);
            customizationInfo.UpdateName(gamePlayerName);

            customizationInfo.CompleteCustomization();


           // createLobbyButton.SetActive(false);
          //  lobbyList.SetActive(false);
          //  joinedLobbyUI.SetActive(true);

            KEY_START_GAME ="0";

            try
            {
               // currentLobby = await LobbyService.Instance.GetLobbyAsync(lobbyCode);

                if (currentLobby != null)
                {
                    UpdateJoinedLobbyUI(currentLobby);
                }
                else
                {
                    Debug.Log("ISSUE: Current lobby doesn't exists as a variable");
                }
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
        }
    }

    private async void HandleLobbyHeartBeat()
    {
        if (hostLobby != null)
        {
            heartbeatTimer -= Time.deltaTime;
            if (heartbeatTimer <= 0f)
            {
                heartbeatTimer = heartbeatTimerMax;

                await LobbyService.Instance.SendHeartbeatPingAsync(hostLobby.Id);
                UpdateJoinedLobbyUI(currentLobby);

            }
            else
            {

            }

        }
        else
        {
        }
    }

    private async void HandleLobbyPollForUpdates()
    {
        if (joinLobby != null)
        {
            lobbyUpdateTimer -= Time.deltaTime;
            if (lobbyUpdateTimer <= 0f)
            {
                lobbyUpdateTimer = lobbyUpdateTimerMax;

                Lobby lobby = await LobbyService.Instance.GetLobbyAsync(joinLobby.Id);
                joinLobby = lobby;
                UpdateJoinedLobbyUI(currentLobby);

                if (joinLobby.Data[KEY_START_GAME].Value != "0")
                {
                    gamePlayerName = playerName;
                    gameIconID = IconID;
                    gameColorID = ColorID;
                    expectedPlayers = lobby.Players.Count;
                    targetGameScene = joinLobby.Data[KEY_STARTMAP_S_FOUR].Value;
                    try
                    {
                        SceneManager.LoadScene(targetGameScene);
                    }
                    catch (UnityException e)
                    {
                        Debug.Log("Scene error: " + e.Message);
                        SceneManager.LoadScene(defaultGameScene);
                    }
                    if (hostLobby == null)
                    {
                        relayScript.JoinRelay(joinLobby.Data[KEY_START_GAME].Value);
                    }

                    joinLobby = null;

                }


            }
            else
            {
            }

        }
        else if (hostLobby != null)
        {

            lobbyUpdateTimer -= Time.deltaTime;
            if (lobbyUpdateTimer <= 0f)
            {
                lobbyUpdateTimer = lobbyUpdateTimerMax;

                Lobby lobby = await LobbyService.Instance.GetLobbyAsync(hostLobby.Id);
                hostLobby = lobby;
                currentLobby = lobby;


            }
            else
            {

            }

        }
    }

    public async void CreateLobby() //public to connect to the create lobby button on the ui
    {
        try
        {
            string lobbyName = playerName + "'s Lobby";
            int maxPlayers = 6;

            CreateLobbyOptions createOptions = new CreateLobbyOptions
            {
                IsPrivate = false,
                Player = GetPlayer(),
                Data = new Dictionary<string, DataObject>
                {
                    { KEY_START_GAME, new DataObject(DataObject.VisibilityOptions.Member, "0") },
                    { KEY_GAMEMODE_S_ONE, new DataObject(DataObject.VisibilityOptions.Public, "0", DataObject.IndexOptions.S1)},
                    { KEY_ITEMOP_S_TWO, new DataObject(DataObject.VisibilityOptions.Public, "0", DataObject.IndexOptions.S2)},
                    { KEY_MAPOP_S_THREE, new DataObject(DataObject.VisibilityOptions.Public, "0", DataObject.IndexOptions.S3)},
                    { KEY_STARTMAP_S_FOUR, new DataObject(DataObject.VisibilityOptions.Public, defaultGameScene, DataObject.IndexOptions.S4)}
                }
            };

            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, maxPlayers, createOptions);


            hostLobby = lobby;
            currentLobby = hostLobby;

            Debug.Log("Created Lobby! " + lobby.Name + " " + lobby.MaxPlayers + " " + lobby.Id + " " + lobby.LobbyCode);
            lobbyCode = lobby.LobbyCode;
            createLobbyButton.SetActive(false);
            lobbyList.SetActive(false);
            joinedLobbyUI.SetActive(true);
            startLobbyButton.SetActive(true);
            lobbySettingUI.SetActive(true); //Show Lobby settings to host
            SettingsInteraction(true);
            UpdateJoinedLobbyUI(lobby);
        }
        catch (LobbyServiceException e)
        {
            Debug.Log(e);
        }
    }

    private void SettingsInteraction(bool canInteract) //Turns On/Off being able to change settings, should be on for the host and off for any joiners
    {
        LobbySetting_PrivateToggle.interactable = canInteract;

        LobbySetting_MaxPlayersSlider.interactable = canInteract;

        LobbySetting_GMDropDown.interactable = canInteract;
        LobbySetting_ItemDropDown.interactable = canInteract;
        LobbySetting_MapRotDropDown.interactable = canInteract;
        LobbySetting_StartMapDropDown.interactable = canInteract;

    }

    public async void ListLobbies() //Public to connect to Refresh button
    {
        QueryLobbiesOptions options = new QueryLobbiesOptions
        {
            Count = 25,
            Filters = new List<QueryFilter>()
            {
                new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
            },
            Order = new List<QueryOrder> {
                new QueryOrder(false, QueryOrder.FieldOptions.Created )
            }
        };
        try
        {
            QueryResponse queryResponse = await LobbyService.Instance.QueryLobbiesAsync(options);

            Debug.Log("Lobbies found: " + queryResponse.Results.Count);
            foreach (Lobby lobby in queryResponse.Results)
            {
                Debug.Log(lobby.Name + " " + lobby.MaxPlayers);
            }
            ShowLobbiesUi(queryResponse);

        }
        catch (LobbyServiceException e)
        {
            Debug.Log(e);
        }
    }

    private void ShowLobbiesUi(QueryResponse queryResponse)
    {
        foreach (Transform child in lobbyList.transform)
        {
            child.gameObject.SetActive(false);
            // child.gameObject.transform.SetParent(null);
            Destroy(child.gameObject);
        }
        for (int i = 0; i < queryResponse.Results.Count; i++)
        {
            GameObject newLobbyUI = GameObject.Instantiate(lobbyUI);
            newLobbyUI.transform.SetParent(lobbyList.transform, false);
            LobbyRoomUI lobbyinfo = newLobbyUI.GetComponent<LobbyRoomUI>();

            newLobbyUI.transform.position -= new Vector3(0, i * lobbyUIDistance, 0);

            lobbyinfo.ownerName = queryResponse.Results[i].Name;
            lobbyinfo.OwnerText.text = queryResponse.Results[i].Name;
            lobbyinfo.playerCountText.text = "Players " + queryResponse.Results[i].Players.Count + "/" + queryResponse.Results[i].MaxPlayers;
            Debug.Log("added ui thing at " + newLobbyUI.transform.position.y);

            string code = queryResponse.Results[i].Id;
            Debug.Log("Code is " + code);
            lobbyinfo.joinButton.onClick.AddListener(() => { JoinLobby(code); });
        }
    }

    private void UpdateJoinedLobbyUI(Lobby lobby)
    {
        for (int i = 0; i < lobby.Players.Count; i++)
        {
            Debug.Log("trying to update player info");
            joinedLobbyPlayerNames[i].text = lobby.Players[i].Data["PlayerName"].Value;

            joinedLobbyPlayerBackground[i].color = customizationInfo.IconColors[int.Parse(lobby.Players[i].Data["PlayerColor"].Value)];
            joinedLobbyPlayerIcons[i].sprite = customizationInfo.IconSprites[int.Parse(lobby.Players[i].Data["PlayerIcon"].Value)];
            joinedLobbyPlayerIcons[i].color = new Color(1, 1, 1, 1);
        }
        for (int i = maxLobbyPlayerId; i >= lobby.Players.Count; i--)
        {
            joinedLobbyPlayerNames[i].text = ""; //Hide playername, as no player is in this slot
            joinedLobbyPlayerBackground[i].color = new Color(0, 0, 0, 0);
            joinedLobbyPlayerIcons[i].sprite = null;
            joinedLobbyPlayerIcons[i].color = new Color(0, 0, 0, 0);
        }
        if (joinLobby != null)
        {
            LobbySetting_PrivateToggle.isOn = joinLobby.IsPrivate;

            LobbySetting_MaxPlayersSlider.value = joinLobby.MaxPlayers;

            LobbySetting_GMDropDown.value = int.Parse(joinLobby.Data[KEY_GAMEMODE_S_ONE].Value);
            LobbySetting_ItemDropDown.value = int.Parse(joinLobby.Data[KEY_ITEMOP_S_TWO].Value);
            LobbySetting_MapRotDropDown.value = int.Parse(joinLobby.Data[KEY_MAPOP_S_THREE].Value);
            int tally = 0; //Foreach loop was comfy im sorry
                           //Start map has to account for dev inputted map values, so this option is tracked by string in the lobby, and therefore needs to be converted to a drop down value if at all possible
            foreach (string option in MapSceneList)
            {
                if (option == joinLobby.Data[KEY_STARTMAP_S_FOUR].Value)
                {
                    LobbySetting_StartMapDropDown.value = tally;
                }
                tally++;
            }
        }

    }

    private void Update()
    {
        //if (Input.GetKeyDown(KeyCode.T)) {
        //    CreateLobby();

        //}
        //if (Input.GetKeyDown(KeyCode.Y))
        //{
        //    ListLobbies();
        //}
        //if (Input.GetKeyDown(KeyCode.J))
        //{
        //    JoinLobby(playerNameInputField.text);
        //}
        //if (Input.GetKeyDown(KeyCode.P))
        //{
        //    PrintPlayers(hostLobby);
        //}
        //if (Input.GetKeyDown(KeyCode.L))
        //{
        //    LeaveLobby();
        //}
        //if (Input.GetKeyDown(KeyCode.R))
        //{
        //  // await relayScript.CreateRelay();
        //}

        //Debug buttons, no longer needed and causes issue with name entry

        HandleLobbyHeartBeat();
        HandleLobbyPollForUpdates();
    }

    private async void JoinLobby(string lobbyID)
    {
        Debug.Log("trying to join a lobby!");
        try
        {
            JoinLobbyByIdOptions joinCodeOptions = new JoinLobbyByIdOptions
            {
                Player = GetPlayer()
            };
            joinLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyID, joinCodeOptions);
            currentLobby = joinLobby;
            Debug.Log("Joined Lobby with code " + lobbyCode);
            PrintPlayers(joinLobby);
            createLobbyButton.SetActive(false);
            lobbyList.SetActive(false);
            joinedLobbyUI.SetActive(true);
            startLobbyButton.SetActive(false);
            lobbySettingUI.SetActive(true); //Show Lobby settings to player
            SettingsInteraction(false); //Prevent them from changing settings (they are not the host)
            UpdateJoinedLobbyUI(joinLobby);
        }
        catch (LobbyServiceException e)
        {
            Debug.Log(e);
        }
    }

    //private async void JoinLobby(string lobbyCode)
    //{
    //    Debug.Log("trying to join a lobby!");
    //    try
    //    {
    //        JoinLobbyByCodeOptions joinCodeOptions = new JoinLobbyByCodeOptions
    //        {
    //            Player = GetPlayer()
    //        };
    //      joinLobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode, joinCodeOptions);

    //        Debug.Log("Joined Lobby with code " + lobbyCode);
    //        PrintPlayers(joinLobby);
    //    }
    //    catch (LobbyServiceException e)
    //    {
    //        Debug.Log(e);
    //    }
    //}

    private async void QuickJoinLobby()
    {
        try
        {
            await LobbyService.Instance.QuickJoinLobbyAsync();
            Debug.Log("tried to join lobby");
        }
        catch (LobbyServiceException e)
        {
            Debug.Log(e);
        }
    }
    private Player GetPlayer()
    {
        return new Player
        {
            Data = new Dictionary<string, PlayerDataObject>
                    {
                        {"PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, playerName) },
                        {"PlayerIcon", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, IconID.ToString())},
                        {"PlayerColor", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, ColorID.ToString())}
                    }
        };
    }
    private void PrintPlayers(Lobby lobby)
    {
        Debug.Log("Players in Lobby " + lobby.Name);

        foreach (Player player in lobby.Players)
        {
            Debug.Log(player.Id + " " + player.Data["PlayerName"].Value);
        }
    }

    public async void LeaveLobby() //Public to connect to leave button on ui
    {
        try
        {
            await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationService.Instance.PlayerId);
            createLobbyButton.SetActive(true);
            joinedLobbyUI.SetActive(false);
            lobbyList.SetActive(true);
            lobbySettingUI.SetActive(false); //Hide Lobby settings
            SettingsInteraction(false); //Disable changing lobby settings as a fail safe
            hostLobby = null;
            joinLobby = null;
            currentLobby = null;
        }
        catch (LobbyServiceException e)
        {


        }
    }

    //private async string CreateRelay()
    //{
    //    try
    //    {
    //        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);

    //        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

    //        Debug.Log(joinCode);

    //        NetworkManager.Singleton.GetComponent<UnityTransport>().SetHostRelayData(
    //            allocation.RelayServer.IpV4,
    //            (ushort)allocation.RelayServer.Port,
    //            allocation.AllocationIdBytes,
    //            allocation.Key,
    //            allocation.ConnectionData
    //            );
    //        NetworkManager.Singleton.StartHost();

    //        return joinCode;

    //    }
    //    catch (RelayServiceException e) {

    //        Debug.Log(e);
    //        return null;
    //    }
    //}

    public async void StartGame()
    {
        if (hostLobby != null)
        {
            try
            {

                gamePlayerName = playerName;
                gameIconID = IconID;
                gameColorID = ColorID;
                expectedPlayers = hostLobby.Players.Count;
                targetGameScene = hostLobby.Data[KEY_STARTMAP_S_FOUR].Value;
                try
                {
                    SceneManager.LoadScene(targetGameScene);
                }
                catch(UnityException e)
                {
                    Debug.Log("Scene error: " + e.Message);
                    SceneManager.LoadScene(defaultGameScene);
                }


                string relayCode = await relayScript.CreateRelay();

                Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(currentLobby.Id, new UpdateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject> {
                        { KEY_START_GAME, new DataObject(DataObject.VisibilityOptions.Member, relayCode) }
                        }
                });
                hostLobby = lobby;
                currentLobby = lobby;


            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
        }
    }


    public void ReturnToMenu()
    {
        if(hostLobby != null || joinLobby != null)
        {
            LeaveLobby();
        }
        SceneManager.LoadScene("MainMenu");
    }

    //LOBBY SETTINGS FUNCTIONS

    public async void SetLobbyPrivate(bool setting) //Sets current lobby to private
    {
        Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(hostLobby.Id, new UpdateLobbyOptions
        {

            IsPrivate = LobbySetting_PrivateToggle.isOn

        });
        //Update lobby settings to set lobby to private
    }

    public async void SetLobbyPlayerCount() //Sets max player count
    {
        if (hostLobby != null)
        {
            int setting = (int)LobbySetting_MaxPlayersSlider.value;
            if(setting < hostLobby.Players.Count)
            {
                LobbySetting_MaxPlayersSlider.value = hostLobby.Players.Count;
                setting = hostLobby.Players.Count;
                //Don't allow host to set playercount lower than current amount of players in the lobby (That would be confusing)
            }
            Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(hostLobby.Id, new UpdateLobbyOptions
            {

                MaxPlayers = setting

            });
            //Update lobby settings to change PlayerCount
        }
        LobbySetting_MaxPlayersTextPrompt.text = "Max Players: " + LobbySetting_MaxPlayersSlider.value.ToString();
    }

    public async void SetLobbyGameMode()
    {
        if (hostLobby != null)
        {
            try
            {

                int setting = LobbySetting_GMDropDown.value;
                Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(hostLobby.Id, new UpdateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject> {
                        { KEY_GAMEMODE_S_ONE, new DataObject(DataObject.VisibilityOptions.Public, setting.ToString(), DataObject.IndexOptions.S1)}
                        }
                });
                //Update lobby settings to change GameMode
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
        }
    }


    public async void SetLobbyStartMap()
    {
        if (hostLobby != null)
        {
            try
            {
                int setting = LobbySetting_StartMapDropDown.value;


                Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(hostLobby.Id, new UpdateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject> {
                        { KEY_STARTMAP_S_FOUR, new DataObject(DataObject.VisibilityOptions.Public, MapSceneList[setting], DataObject.IndexOptions.S4)}
                        }
                });
                //Update lobby settings to change Starting Map
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
        }
    }

    public async void SetLobbyStartMapDebugMap()
    {
        if (hostLobby != null)
        {
            try
            {
                string setting = LobbySetting_ForceStartMap.text;

                Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(hostLobby.Id, new UpdateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject> {
                        { KEY_STARTMAP_S_FOUR, new DataObject(DataObject.VisibilityOptions.Public, setting, DataObject.IndexOptions.S4)}
                        }
                });
                //Update lobby settings to change Starting Map, to whatever scene we so wish (Provided it is infact in build settings.)
                Debug.Log("Scene changed to: " + setting);
            }
            catch (LobbyServiceException e)
            {
                Debug.Log(e);
            }
        }
    }

}
