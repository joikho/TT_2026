using UnityEngine;

/// <summary>
/// 역할:
/// - SceneFlowManager 사용 예시.
/// - 실제 프로젝트에서는 네트워크 응답/이벤트 콜백 위치에서 동일하게 호출하면 된다.
/// </summary>
public class SceneFlowUsageExample : MonoBehaviour
{
    // 예시 1) 로그인 성공 후 호출
    public void OnLoginSucceeded(long userId, string nickname, string token)
    {
        SceneFlowManager.Instance.SetPlayerSession(new PlayerSessionData
        {
            userId = userId,
            nickname = nickname,
            accessToken = token,
            isLoggedIn = true
        });

        SceneFlowManager.Instance.GoLobby();
    }

    // 예시 2) 방 입장 성공 후 호출
    public void OnRoomJoined(string roomId, string roomTitle, bool isHost)
    {
        SceneFlowManager.Instance.SetRoomSession(new RoomSessionData
        {
            roomId = roomId,
            roomTitle = roomTitle,
            isHost = isHost,
            maxPlayers = 2
        });

        SceneFlowManager.Instance.GoRoom();
    }

    // 예시 3) WS 게임 시작 이벤트 수신 시 호출
    public void OnGameStartEvent(int seed, long startUnixTime)
    {
        SceneFlowManager.Instance.GoGame(new GameStartPayload
        {
            seed = seed,
            startUnixTime = startUnixTime
        });
    }

    // 예시 4) ResultScene에서 payload 사용
    private void Start()
    {
        if (SceneFlowManager.Instance != null &&
            SceneFlowManager.Instance.TryConsumePayload(out MatchResultPayload result))
        {
            Debug.Log($"[Result] Winner={result.winnerUserId}, My={result.myScore}, Opp={result.opponentScore}");
        }
    }

    // 예시 5) 로그아웃
    public void Logout()
    {
        SceneFlowManager.Instance.ClearAllSession();
        SceneFlowManager.Instance.GoLogin();
    }
}
