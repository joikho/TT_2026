# 2인 대전 테트리스 API/WS 메시지 스펙 초안 (MVP)

> 본 문서는 `docs/project-plan-draft.md`의 다음 단계 문서로, Unity(Client) ↔ Node.js(Server) 연동을 위한 REST/WebSocket 계약 초안입니다.

## 1) 공통 규칙

### 1.1 Base URL
- REST: `http://{HOST}:{PORT}/api`
- WS: `ws://{HOST}:{PORT}/ws`

### 1.2 인증 방식 (MVP)
- 로그인 성공 시 `accessToken`(JWT 또는 임의 서명 토큰) 발급
- REST: `Authorization: Bearer {accessToken}` 헤더 사용
- WS: 연결 직후 `auth` 메시지로 토큰 전달

### 1.3 공통 응답 포맷 (REST)

#### 성공
```json
{
  "ok": true,
  "data": {}
}
```

#### 실패
```json
{
  "ok": false,
  "error": {
    "code": "ROOM_FULL",
    "message": "Room is full"
  }
}
```

### 1.4 에러 코드 (초안)
- `UNAUTHORIZED`
- `INVALID_INPUT`
- `USER_EXISTS`
- `USER_NOT_FOUND`
- `INVALID_PASSWORD`
- `ROOM_NOT_FOUND`
- `ROOM_FULL`
- `ROOM_ALREADY_STARTED`
- `WS_AUTH_REQUIRED`

---

## 2) REST API

## 2.1 Auth

### POST `/auth/signup`
회원가입

#### Request
```json
{
  "nickname": "player1",
  "password": "1234"
}
```

#### Response
```json
{
  "ok": true,
  "data": {
    "userId": 1,
    "nickname": "player1"
  }
}
```

---

### POST `/auth/login`
로그인

#### Request
```json
{
  "nickname": "player1",
  "password": "1234"
}
```

#### Response
```json
{
  "ok": true,
  "data": {
    "accessToken": "<token>",
    "user": {
      "id": 1,
      "nickname": "player1"
    }
  }
}
```

---

## 2.2 Room

### GET `/rooms`
방 목록 조회

#### Response
```json
{
  "ok": true,
  "data": {
    "rooms": [
      {
        "roomId": "r-101",
        "title": "초보 환영",
        "hostUserId": 1,
        "currentPlayers": 1,
        "maxPlayers": 2,
        "status": "waiting"
      }
    ]
  }
}
```

---

### POST `/rooms`
방 생성

#### Request
```json
{
  "title": "같이 한 판",
  "isPrivate": false
}
```

#### Response
```json
{
  "ok": true,
  "data": {
    "roomId": "r-102"
  }
}
```

---

### POST `/rooms/{roomId}/join`
방 입장

#### Response
```json
{
  "ok": true,
  "data": {
    "roomId": "r-102",
    "joinedUserId": 2
  }
}
```

---

### POST `/rooms/{roomId}/leave`
방 퇴장

#### Response
```json
{
  "ok": true,
  "data": {
    "roomId": "r-102",
    "leftUserId": 2
  }
}
```

---

### POST `/rooms/{roomId}/ready`
게임 준비 상태 토글

#### Request
```json
{
  "ready": true
}
```

#### Response
```json
{
  "ok": true,
  "data": {
    "roomId": "r-102",
    "userId": 2,
    "ready": true
  }
}
```

---

## 3) WebSocket 메시지

## 3.1 Envelope 형식
모든 WS 메시지는 아래 공통 형식 사용.

```json
{
  "type": "chat.send",
  "requestId": "c-1001",
  "payload": {}
}
```

- `type`: 이벤트 타입
- `requestId`: 클라이언트 추적용(선택)
- `payload`: 실제 데이터

서버 응답/브로드캐스트도 동일 envelope 사용.

---

## 3.2 연결/인증

### C → S `auth`
```json
{
  "type": "auth",
  "payload": {
    "accessToken": "<token>"
  }
}
```

### S → C `auth.ok`
```json
{
  "type": "auth.ok",
  "payload": {
    "userId": 1,
    "nickname": "player1"
  }
}
```

### S → C `error`
```json
{
  "type": "error",
  "payload": {
    "code": "WS_AUTH_REQUIRED",
    "message": "Authentication required"
  }
}
```

---

## 3.3 Room 이벤트

### C → S `room.subscribe`
특정 방 이벤트 구독

```json
{
  "type": "room.subscribe",
  "payload": {
    "roomId": "r-102"
  }
}
```

### S → Room `room.state`
방 상태 브로드캐스트

```json
{
  "type": "room.state",
  "payload": {
    "roomId": "r-102",
    "status": "waiting",
    "players": [
      { "userId": 1, "nickname": "player1", "ready": true },
      { "userId": 2, "nickname": "player2", "ready": false }
    ]
  }
}
```

---

## 3.4 Chat 이벤트

### C → S `chat.send`
```json
{
  "type": "chat.send",
  "payload": {
    "roomId": "r-102",
    "message": "안녕하세요"
  }
}
```

### S → Room `chat.message`
```json
{
  "type": "chat.message",
  "payload": {
    "roomId": "r-102",
    "messageId": "m-9001",
    "senderUserId": 1,
    "senderNickname": "player1",
    "message": "안녕하세요",
    "sentAt": "2026-03-20T12:00:00Z"
  }
}
```

---

## 3.5 Game 이벤트 (대전 기본)

### S → Room `game.start`
두 플레이어 ready 완료 시 시작

```json
{
  "type": "game.start",
  "payload": {
    "roomId": "r-102",
    "seed": 123456,
    "startedAt": "2026-03-20T12:00:00Z"
  }
}
```

### C → S `game.input`
클라이언트 입력 이벤트 전송

```json
{
  "type": "game.input",
  "payload": {
    "roomId": "r-102",
    "seq": 31,
    "action": "rotate_cw",
    "clientTime": 1710936000
  }
}
```

`action` 후보(초안):
- `move_left`
- `move_right`
- `soft_drop`
- `hard_drop`
- `rotate_cw`
- `rotate_ccw`
- `hold`

### C → S `game.lines_cleared`
라인 클리어 결과 보고(서버 검증용)

```json
{
  "type": "game.lines_cleared",
  "payload": {
    "roomId": "r-102",
    "count": 2,
    "combo": 3,
    "backToBack": true
  }
}
```

### S → C `game.garbage`
상대에게 공격 라인 전달

```json
{
  "type": "game.garbage",
  "payload": {
    "roomId": "r-102",
    "lines": 2,
    "delayMs": 500
  }
}
```

### C → S `game.topout`
패배 상태 보고

```json
{
  "type": "game.topout",
  "payload": {
    "roomId": "r-102"
  }
}
```

### S → Room `game.end`

```json
{
  "type": "game.end",
  "payload": {
    "roomId": "r-102",
    "winnerUserId": 1,
    "reason": "topout"
  }
}
```

---

## 3.6 Item 이벤트 (아이템전 MVP)

### S → C `item.granted`
아이템 획득

```json
{
  "type": "item.granted",
  "payload": {
    "roomId": "r-102",
    "itemId": "blind",
    "slot": 0
  }
}
```

### C → S `item.use`
아이템 사용

```json
{
  "type": "item.use",
  "payload": {
    "roomId": "r-102",
    "itemId": "blind",
    "targetUserId": 2
  }
}
```

### S → Room `item.used`
아이템 적용 결과 브로드캐스트

```json
{
  "type": "item.used",
  "payload": {
    "roomId": "r-102",
    "itemId": "blind",
    "sourceUserId": 1,
    "targetUserId": 2,
    "durationMs": 3000
  }
}
```

---

## 4) SQLite 스키마 초안 (MVP)

## 4.1 `users`
- `id` INTEGER PK AUTOINCREMENT
- `nickname` TEXT UNIQUE NOT NULL
- `password_hash` TEXT NOT NULL
- `created_at` DATETIME NOT NULL

## 4.2 `rooms`
- `id` TEXT PK (`r-xxx` 형태)
- `title` TEXT NOT NULL
- `host_user_id` INTEGER NOT NULL
- `status` TEXT NOT NULL (`waiting` | `playing` | `ended`)
- `is_private` INTEGER NOT NULL DEFAULT 0
- `created_at` DATETIME NOT NULL

## 4.3 `room_members`
- `room_id` TEXT NOT NULL
- `user_id` INTEGER NOT NULL
- `joined_at` DATETIME NOT NULL
- PK(`room_id`, `user_id`)

---

## 5) 버전 관리 규칙 (권장)
- REST: `/api/v1/...`
- WS: 최초 `auth` 이후 서버가 `protocolVersion` 전달
- 브레이킹 변경 시 `v2` 분리, MVP 기간에는 필드 추가 중심으로 하위 호환 유지

---

## 6) 구현 우선순위 체크리스트
1. Auth REST (`/auth/signup`, `/auth/login`)
2. Room REST (`/rooms`, `/rooms/:id/join`)
3. WS 인증(`auth`) + 룸 구독(`room.subscribe`)
4. 방 채팅(`chat.send`/`chat.message`)
5. 게임 시작/종료(`game.start`/`game.end`)
6. 공격 라인(`game.lines_cleared`/`game.garbage`)
7. 아이템전 2~3종(`item.granted`, `item.use`, `item.used`)

---

## 7) 참고
- 이 문서는 **초안**이며, 서버 구현 시 DTO 검증 스키마(Joi/Zod 등)와 함께 확정합니다.
- Unity 쪽에서는 `type` 기반 핸들러 맵(딕셔너리)으로 메시지 디스패치를 권장합니다.
