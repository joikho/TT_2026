using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 역할:
/// - 씬 전환을 중앙에서 관리한다.
/// - 로그인 유저 정보(PlayerSession)와 방 정보(RoomSession)를 씬 간 유지한다.
/// - 추후 네트워크 이벤트(ws, REST 콜백)에서 직접 호출 가능한 API를 제공한다.
/// </summary>
public class SceneFlowManager : MonoBehaviour
{
    public static SceneFlowManager Instance { get; private set; }

    public PlayerSessionData PlayerSession { get; private set; } = new PlayerSessionData();
    public RoomSessionData RoomSession { get; private set; } = new RoomSessionData();

    public object PendingPayload { get; private set; }

    public event Action<SceneId, SceneId> OnBeforeSceneChange;
    public event Action<SceneId> OnAfterSceneChange;

    private bool isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }
    }

    public void SetPlayerSession(PlayerSessionData session)
    {
        PlayerSession = session ?? new PlayerSessionData();
    }

    public void SetRoomSession(RoomSessionData session)
    {
        RoomSession = session ?? new RoomSessionData();
    }

    public void ClearRoomSession()
    {
        RoomSession = new RoomSessionData();
    }

    public void ClearAllSession()
    {
        PlayerSession = new PlayerSessionData();
        RoomSession = new RoomSessionData();
        PendingPayload = null;
    }

    public void GoLogin(object payload = null)
    {
        ClearRoomSession();
        TransitionTo(SceneId.Login, payload);
    }

    public void GoLobby(object payload = null)
    {
        TransitionTo(SceneId.Lobby, payload);
    }

    public void GoRoom(object payload = null)
    {
        TransitionTo(SceneId.Room, payload);
    }

    public void GoGame(object payload = null)
    {
        TransitionTo(SceneId.Game, payload);
    }

    public void GoResult(object payload = null)
    {
        TransitionTo(SceneId.Result, payload);
    }

    public void TransitionTo(SceneId targetScene, object payload = null)
    {
        if (isTransitioning)
        {
            return;
        }

        StartCoroutine(LoadSceneRoutine(targetScene, payload));
    }

    public T ConsumePayload<T>() where T : class
    {
        T result = PendingPayload as T;
        PendingPayload = null;
        return result;
    }

    public bool TryConsumePayload<T>(out T payload) where T : class
    {
        payload = PendingPayload as T;
        PendingPayload = null;
        return payload != null;
    }

    public SceneId GetCurrentSceneId()
    {
        string activeName = SceneManager.GetActiveScene().name;
        return SceneCatalog.FromName(activeName);
    }

    private IEnumerator LoadSceneRoutine(SceneId targetScene, object payload)
    {
        isTransitioning = true;

        SceneId from = GetCurrentSceneId();
        OnBeforeSceneChange?.Invoke(from, targetScene);

        PendingPayload = payload;

        AsyncOperation op = SceneManager.LoadSceneAsync(SceneCatalog.GetName(targetScene));
        while (!op.isDone)
        {
            yield return null;
        }

        isTransitioning = false;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        OnAfterSceneChange?.Invoke(SceneCatalog.FromName(scene.name));
    }
}

/// <summary>
/// enum-like 씬 식별자. 문자열 하드코딩 분산을 방지한다.
/// </summary>
public enum SceneId
{
    Unknown = 0,
    Login,
    Lobby,
    Room,
    Game,
    Result
}

/// <summary>
/// 씬 이름 상수/매핑 테이블.
/// </summary>
public static class SceneCatalog
{
    public const string LoginScene = "LoginScene";
    public const string LobbyScene = "LobbyScene";
    public const string RoomScene = "RoomScene";
    public const string GameScene = "GameScene";
    public const string ResultScene = "ResultScene";

    private static readonly Dictionary<SceneId, string> IdToName = new Dictionary<SceneId, string>
    {
        { SceneId.Login, LoginScene },
        { SceneId.Lobby, LobbyScene },
        { SceneId.Room, RoomScene },
        { SceneId.Game, GameScene },
        { SceneId.Result, ResultScene }
    };

    public static string GetName(SceneId id)
    {
        return IdToName.TryGetValue(id, out string sceneName) ? sceneName : LoginScene;
    }

    public static SceneId FromName(string sceneName)
    {
        foreach (KeyValuePair<SceneId, string> pair in IdToName)
        {
            if (pair.Value == sceneName)
            {
                return pair.Key;
            }
        }

        return SceneId.Unknown;
    }
}

[Serializable]
public class PlayerSessionData
{
    public long userId;
    public string nickname;
    public string accessToken;
    public bool isLoggedIn;
}

[Serializable]
public class RoomSessionData
{
    public string roomId;
    public string roomTitle;
    public bool isHost;
    public int maxPlayers = 2;
    public List<RoomMemberData> members = new List<RoomMemberData>();
}

[Serializable]
public class RoomMemberData
{
    public long userId;
    public string nickname;
    public bool isReady;
}

[Serializable]
public class GameStartPayload
{
    public int seed;
    public long startUnixTime;
}

[Serializable]
public class MatchResultPayload
{
    public long winnerUserId;
    public int myScore;
    public int opponentScore;
    public string reason;
}
