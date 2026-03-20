# Unity 씬 구조 설계 (Login/Lobby/Room/Game/Result)

## 씬 구성 개요

| 씬 이름 | 역할 | 진입 조건 | 주요 UI 요소 (MVP) | 다음 씬 후보 |
|---|---|---|---|---|
| `LoginScene` | 사용자 인증(로그인/회원가입) 처리, 세션 시작 | 앱 최초 실행, 로그아웃 | 닉네임 입력, 비밀번호 입력, 로그인 버튼, 회원가입 버튼, 에러 텍스트 | `LobbyScene` |
| `LobbyScene` | 방 목록 조회/생성/입장, 유저 대기 허브 | 로그인 성공 | 현재 유저 정보, 방 목록 스크롤, 새로고침 버튼, 방 생성 버튼, 로그아웃 버튼 | `RoomScene`, `LoginScene` |
| `RoomScene` | 방 내부 준비 상태/채팅/팀 구성 확인 | 방 입장 성공 | 방 제목, 참여자 2인 슬롯, Ready 버튼, Start 버튼(방장), 채팅 패널, 나가기 버튼 | `GameScene`, `LobbyScene` |
| `GameScene` | 실제 테트리스 플레이(싱글/대전), HUD 표시 | 게임 시작 이벤트 수신 | 보드, 점수/레벨/라인, Next/Hold, 상대 상태(대전 시), 일시정지 버튼 | `ResultScene` |
| `ResultScene` | 승패/점수 결과 표시 및 후속 이동 선택 | 게임 종료 이벤트 수신 | 승패 텍스트, 점수 요약, 리매치 버튼, 로비로 버튼, 방으로 버튼(옵션) | `RoomScene`, `LobbyScene` |

---

## 씬 간 데이터 전달 방식 제안

### 1) 기본 원칙
- Unity `SceneManager.LoadScene`는 씬 전환 시 객체 컨텍스트가 사라지므로, **공통 상태는 DontDestroyOnLoad 객체로 유지**하는 것이 안정적.
- 씬 전환 파라미터(예: 결과 화면용 점수)는 `SceneFlowManager` 내부의 `PendingPayload`로 전달하고, 씬 로드 후 소비.
- 서버 이벤트 기반 전환을 위해 씬 전환 API는 UI 버튼뿐 아니라 네트워크 핸들러에서도 호출 가능해야 함.

### 2) 권장 상태 구조
- `PlayerSessionData`
  - `userId`, `nickname`, `accessToken`, `isLoggedIn`
- `RoomSessionData`
  - `roomId`, `title`, `isHost`, `maxPlayers`, `members`
- `MatchResultData` (ResultScene용)
  - `winnerUserId`, `myScore`, `opponentScore`, `reason`

### 3) PlayerSession 같은 공통 객체 사용 여부
**사용 권장(Yes).**

이유:
1. 로그인 유저 정보/토큰은 모든 씬에서 공통으로 필요.
2. Lobby ↔ Room ↔ Game ↔ Result 이동 중에도 유저/방 상태 보존이 필요.
3. 네트워크 재연결 및 비정상 복귀 흐름에서 단일 소스 오브 트루스가 유리.

주의점:
- 만능 전역 객체가 되지 않도록 `Session`(유저/방)과 `Flow`(씬 전환)를 분리.
- 민감 정보(`accessToken`)는 메모리 보관 최소화 및 로그 출력 금지.

---

## 네트워크 이벤트 연동 전환 흐름 예시
1. Login API 성공 → `SceneFlowManager.SetPlayerSession(...)` → `GoLobby()`
2. Room Join ACK 수신 → `SceneFlowManager.SetRoomSession(...)` → `GoRoom()`
3. Game Start WS 이벤트 수신 → `GoGame(payload)`
4. Game End WS 이벤트 수신 → `GoResult(resultPayload)`
5. 사용자 로그아웃 → `ClearAllSession()` → `GoLogin()`
