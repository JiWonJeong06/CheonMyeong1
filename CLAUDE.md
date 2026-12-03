# CLAUDE.md — 천명(CheonMyeong) 모바일

이 저장소는 PC 2인 협동 로그라이크 「천명」을 **Android 세로형 모바일**로 다시 만드는 프로젝트다.
작업자는 정지원 한 명이다(기획·아트·코드). 정책·법 기준은 `docs/천명_GooglePlay_개발지침서.md`, 게임 내용은 `docs/천명_기획서_v1.3.md`를 따른다.

## 0. 가장 먼저 할 일

- **코드나 설정을 고치기 전에 `docs/작업전_질문.md`의 질문을 사용자에게 하고 답을 받는다.** 답을 받기 전에는 값을 임의로 정하지 않는다.
- 받은 답은 이 파일의 「2. 확정된 결정」에 날짜와 함께 적는다.

## 1. 프로젝트 정보

| 항목 | 값 |
|---|---|
| 저장소 | `C:\CMG\CheonMyeong1` (GitHub JiWonJeong06/CheonMyeong1) |
| Unity 프로젝트 | `Mobile_CheonMyeong/` 폴더 (저장소 맨 위가 아님) |
| Unity | 6000.3.29f1 (Unity 6.3 LTS), URP 2D 템플릿 |
| 플랫폼 | Android (Google Play), 세로형 |
| 모드 | 싱글 + 멀티 두 가지 제작 예정 |
| 회사 | 깡정 컴퍼니 (KKANGJEONG) |
| 패키지명(안) | `com.kkangjeong.cheonmyeong` — Play Console에 올리면 변경 불가. 넣기 전에 사용자 확인 |
| 아트 | 도트 픽셀. PixelLab으로 원본 생성 → Aseprite로 수정 |
| 출시 | 한국 + 해외, 출시일 미정 |
| 수익 모델 | 인앱 결제 또는 광고 검토 중 (미정) |
| 대상 연령 | 12세 이상 예상 (미정) |
| 서버 | 없음 (멀티 방식 미정) |

### 2026-12-02 기준 프로젝트 설정 현재값 (작업전 질문 답 반영, Unity에서 열어 확인 전)
- 패키지명 `com.kkangjeong.cheonmyeong`, 회사명 KKANGJEONG, 앱 이름 천명, 버전 1.0 (빌드 번호 1)
- 화면 방향: 세로(Portrait) 고정. PC용 기본 해상도 1920×1080은 손대지 않음
- Android: IL2CPP(켜짐), ARM64만(켜짐), Min SDK 25, Target SDK 36, keystore 없음
- 지운 패키지: Visual Scripting, PSD Importer, Sprite Shape, Collab(Unity VCS)
- 씬 (Build 목록 순서): `Assets/Scenes/` Title → Loading → Lobby → Game. SampleScene은 지움
  - 각 씬: Main Camera(+ Pixel Perfect Camera: PPU 64, 360×640), Global Light 2D, Canvas(Screen Space - Overlay / Scale With Screen Size 360×640, Reference PPU 64) 아래 SafeArea, EventSystem(Input System UI 모듈)
- 스크립트: `Assets/Scripts/SafeArea.cs` (안전 영역에 UI 판을 맞춤)
- 프로토타입 (Game 씬): 스크립트 `Assets/Scripts/{Data,Game,UI}` (namespace CheonMyeong), 데이터 `Assets/Data/{Characters,Enemies,Waves,LevelUp}`, 프리팹 `Assets/Prefabs` (원귀 3종·Soul), 애니메이션 `Assets/Animations` (PC에서 복사).
  - Game 씬: Player(하영, Dynamic 질량 50), Map_Dalbam160(PC 씬에서 옮긴 달밤 폐장터 맵 + MapArea), GameManager, SpawnRoot, SafeArea 아래 Joystick·HUD·LevelUpPanel·ResultPanel. Main Camera에 CameraFollow(맵 밖 안 보이게).
  - Game 씬 Pixel Perfect Camera만 540×960 (세로 15칸). Title·Loading·Lobby는 360×640 그대로. UI Canvas Scaler는 360×640 그대로.
  - 2D 렌더러(Renderer2D.asset) 정렬: Custom Axis (0,1,0) — 아래쪽에 있는 것이 앞에 그려짐.
  - 거리·속도는 PC 값 그대로 (맵 기준 유닛, 맵 PPU는 PC도 64였음).
  - 공격 표시(PlayerAttackVisuals): 사거리 고리, 노리는 원귀 빨간 고리, 하영 베기 이펙트(PC EFFECT 9프레임, 50ms).
- 2026-12-03 보스·로비 구현 (Unity에서 실행 확인 전):
  - 흐름: Title(터치) → Lobby(탭 5개 화면, 2026-12-03 개편) → 시작 → Loading → Game → 결과(다시 하기 / 로비로).
  - Game: 웨이브 10개 (5 = 어린 억쇠), 최종전 억쇠 3분. 중형 원귀 3종(EliteEnemy, 프레임 애니메이션), 엽전(Coin), 원한 단계 HUD, 보스 체력 바.
  - 보스 스크립트 `Assets/Scripts/Game/Boss` (Boss 공통 + EorinEoksoeBoss + EoksoeBoss), 예고 표시 GroundMarker, 이펙트 FxPlayer. 데이터 `Assets/Data/Bosses`.
  - 저장 `SaveData` (persistentDataPath/save.json), 캐릭터 목록 `Assets/Data/Characters/CharacterCatalog.asset` (PC 값 복사, 하영만 playable).
  - Lobby 씬 Pixel Perfect Camera 540×960. 로비 건물 위치는 PC 캔버스 좌표 ÷ 64.
  - Claude가 정한 값 (PC·기획서에 없음): 보스 등장 = 플레이어에게서 5칸 떨어진 곳, 억쇠 원귀 부르기 첫 쿨 20초·땅 꺼짐 첫 쿨 25초, 뚝딱 엽전이 떨어지는 반지름 6칸, 결계 중심 = 억쇠와 플레이어의 가운데, 원귀 부르기 수는 기획서의 절반.
- 플랫폼 전환(Switch Platform)은 아직 확인 안 됨 — Unity 안에서 사용자가 직접 한다

## 2. 확정된 결정

- 2026-12-02: 모바일 천명은 세로형으로 만든다.
- 2026-12-02: Unity 6000.3.29f1을 쓴다.
- 2026-12-02: 기존 앱 「항해하는 갈매기」와 같은 개인 Google Play 계정을 쓴다 (2023-11-13 이후 생성 → 비공개 테스트 12명·14일 필요).
- 2026-12-02: 기획·아트 프롬프트는 Cowork(Claude 앱), **코드 개발과 구현·Unity 설정은 Claude Code에서만** 한다.
- 2026-12-02: 작업·커밋은 **jiwon 브랜치**에서만 한다.
- 2026-12-02 작업전 질문 답 (`docs/작업전_질문.md`):
  - 문서: zip을 `docs/`에 풀고, 맨 위의 `작업전_질문.md`와 `천명_ClaudeCode.zip`은 지운다.
  - 2 작업 방식: 메뉴로 자동 생성하는 에디터 스크립트는 쓰지 않는다. 설정·오브젝트를 씬·에셋에 직접 넣어 Inspector에서 보고 고칠 수 있게 한다.
  - 3 설정 파일을 고칠 때 사용자가 Unity 에디터를 꺼 준다 (작업 전에 요청).
  - 4 Android Build Support 모듈 설치됨. Switch Platform은 사용자가 직접 한다.
  - 5 패키지명 `com.kkangjeong.cheonmyeong` (Play Console에 올리면 변경 불가).
  - 6 회사명 `KKANGJEONG`, 앱 이름 `천명`.
  - 7 버전 1.0, 빌드 번호 1.
  - 8 화면 방향 세로 고정 (태블릿·폴더블에서 무시될 수 있음을 전제로 설계).
  - 9 Min SDK 25 유지. 10 Target SDK 36 고정.
  - 11 keystore는 나중에 (처음 업로드할 때) 만든다.
  - 12 도트 기준 해상도 360×640 (1080×1920의 ×3). 13 Pixels Per Unit 64.
  - 14 Pixel Perfect Camera를 모든 씬 카메라에 넣는다 (사용자가 Claude 추천에 맡김). Safe Area UI 캔버스를 넣는다. 여백 배경은 나중에.
  - 15 Visual Scripting, PSD Importer, Sprite Shape, Collab(Unity VCS) 패키지를 지운다. Multiplayer Center는 멀티 방식을 정할 때까지 둔다.
  - 16 SampleScene을 지우고 빈 씬 Title, Loading, Lobby, Game 4개를 만들어 Build Profile에 이 순서로 넣는다.
  - 14 Safe Area UI 캔버스는 4개 씬 모두에 넣는다.
  - B Assets 폴더 구조 (확인받고 만듦): `Art/{Char, Monster/{Common, Normal, Boss}, Goods, Title, Lobby, UI}`, `Scenes`, `Scripts`, `Prefabs`, `Data`, `Audio`, `Fonts`. 빈 폴더에는 `.gitkeep`을 넣어 git에 남긴다.
  - C 모바일 조작·Input System 설정은 나중에 한다.
- 2026-12-02: 4개 씬 Canvas를 Screen Space - Camera로 바꾼다 (Render Camera = 각 씬 Main Camera, Plane Distance 100). Sorting Layer `UI`를 Default 위에 만들고 Canvas를 거기에 둔다. Canvas Scaler(360×640, Reference PPU 64)는 사용자 지시로 건드리지 않는다.
- 2026-12-02: PC 천명 리소스(`C:\CM\cheonmyeong\Assets\Art`, `...\WAV`)를 .meta와 함께 복사했다 (시트 자르기·타일 연결 유지).
  - 그림 PNG 57개는 PPU를 모두 64로 바꿨다 (PC는 100·64·32·10이 섞여 있었음). 필터 Point·압축 설정은 PC 그대로.
  - 위치: Char·Goods·Lobby·Monster·Title → 같은 이름, ui → `Art/UI`, Icon·Load·Map·Tiles → `Art/` 아래 새 폴더.
  - 소리: `Audio/BGM`(Title_Lobby·Ingame·Boss mp3), `Audio/AMB`(AMB_Dimension), `Audio/SFX`(SFX_ 31개).
- 2026-12-02 첫 프로토타입(Game 씬) 결정:
  - 범위: 하영 1명, 이동 + 자동 공격, 원귀 3종(몽달귀·달걀귀신·손각시), 영혼·경험치·레벨업, 75초 웨이브 1~4.
  - 조작: 떠다니는 조이스틱. 공격: 탕탕특공대처럼 가장 가까운 적을 자동으로 노림 (근접·원거리 모두).
  - 수치: PC Unity 데이터(`C:\CM\cheonmyeong` that 브랜치 `Assets/Data`). 원귀 수는 PC(2인 기준)의 절반. 모두 Inspector에서 고칠 수 있게.
  - 레벨업: 임시 3종 (공격력 +10%, 공격 속도 +10%, 이동 속도 +10%). 신통력 개편 전까지 임시.
  - 맵: Dalbam 타일로 넓은 바닥 (벽·배치 없음). 애니메이션: PC Animations 폴더를 가져와 쓴다.
  - 글자: TextMeshPro + Galmuri11 (SIL OFL, 라이선스 파일 함께 보관). 사용자 요청으로 Claude가 `Assets/Fonts/Galmuri11 SDF.asset`(Dynamic, 48pt, 패딩 5, 아틀라스 1024)을 만들어 TMP Settings 기본 폰트와 Game 씬 글자에 연결했다.
  - 끝: 4웨이브를 버티거나 쓰러지면 결과 창 + 다시 하기. 코드는 싱글용으로 새로 짧게 쓰고 PC 코드는 계산 방식만 참고.
- 2026-12-02 프로토타입 1차 피드백 반영:
  - 맵: PC 씬 Gameplay_DalbamPyejangteo의 Map_Dalbam160(당산나무·신당·폐가·장터 등)을 그대로 옮긴다. MapBounds·CanopyFade는 단순하게 새로 만들고, 원귀 길찾기(MapFlowField)는 나중에 최적화하기 편한 방식으로 만든다.
  - 카메라: Game 씬 Pixel Perfect Camera 540×960 (PC처럼 세로 약 15칸).
  - 크기: 사용자가 "카메라를 멀리"를 골라 PPU 64는 유지. 그래서 캐릭터·원귀는 맵 대비 PC보다 1.56배 크게 보인다 (PC는 캐릭터 PPU 100). 거리·속도의 ×1.5625 변환은 잘못이라 PC 값으로 되돌렸다.
- 2026-12-03 보스·로비 작업 결정:
  - 카메라: Game 씬 7.5 유지 (540×960, 사용자가 추천안 선택). 맵 끝에서는 카메라가 멈추고 가운데로 돌아오면 다시 따라간다 (파란 배경 안 보이게).
  - 흐름: 1~4 → 5웨이브 중간 보스(어린 억쇠) → 6~10 → 최종전 억쇠(3분). 3분 안에 못 잡으면 패배.
  - 보스 수치: PC Unity 데이터, 체력만 절반 (어린 억쇠 1,750 / 억쇠 3,000). 원한 단계 기준·5웨이브 실패 벌칙도 절반 (125·315·630, 실패 +125).
  - 어린 억쇠를 쫓아내면 영혼 125 + 엽전 20 (리롤권은 없음).
  - 중형 원귀 3종(아귀 돌진·물귀신 은신·역귀 독)은 스킬까지 다 만든다.
  - 억쇠 스킬 6종 다 만든다. 정신병은 바꾼다: 억쇠 본체가 플레이어를 차원으로 끌고 가 그 자리 반지름 4칸 원형 결계 안에서 둘만 8초 싸움 (모데카이저 궁 느낌). 밖은 어둡게·밖 원귀는 멈춤, 안에서 억쇠는 기본 공격만 + 원한 단계별 피해 +40/50/60/100%, 준 피해는 억쇠 체력에 그대로.
  - 엽전을 만들고 로비를 PC처럼 만든다: 건물 4개(출격·모집·신내림 스킬트리·스토리 보관함) 모두. 신내림은 개편 예정이지만 사용자가 넣기로 함 — 화면·구매·저장만, 게임 효과는 개편 뒤 연결. 모집으로 해금해도 지금은 하영만 플레이.
  - 로비 화면: PC 가로 마당 그대로 + 세로 화면은 캐릭터를 따라 좌우로 움직이는 카메라. 출격 → 맵·캐릭터 선택(멀티 '친구와 함께' 제외) → Loading → Game.
  - 시작: 간단한 타이틀(대문 + 로고, 터치) → 로비. 결과 창에 다시 하기 + 로비로. 스토리 보관함은 PC 그대로 옮긴다.
  - 저장: 엽전·해금·스킬트리·스토리 진행을 기기 안 JSON 파일(Application.persistentDataPath)에. 개인정보는 저장하지 않는다.
- 2026-12-03: 캐릭터가 크게 보여서 PPU를 나눈다. 캐릭터·원귀·보스·보스 이펙트·드롭(Art/Char, Art/Monster, Art/Goods) = **PPU 100** (PC와 같은 비율), 맵·타일·로비·UI·타이틀 등 나머지 = 64. (위 "PPU 64 통일" 결정을 이것으로 바꿈. 128은 너무 작아서 100으로 확정) 도트가 화면 픽셀에 딱 맞지 않아 미세하게 들쭉날쭉할 수 있음. 보스 Visual 높이는 PC 값 (억쇠 1.21, 어린 억쇠 0.61), 보스 이펙트 크기는 그림 크기 기준으로 계산.
- 2026-12-03: 개발자 키를 PC와 같은 키로 만든다 (`Assets/Scripts/Dev/DevCheats.cs`, 에디터·Development Build에서만). F1 배속 · F2 단계 끝 · F3/F4 엽전 ∓1,000(Shift ×10) · F5/F10/F11 5웨이브/10웨이브/최종전 · F6 레벨업(Shift 5) · F7 무적 · F8 신내림 초기화 · F9 안내. PC의 "-cheats" 실행 인자는 보안 규칙(커맨드라인 인자 불신) 때문에 뺐다.
- 2026-12-03: 맵을 프리팹으로 나눈다 (사용자 선택: 맵 통째 + 물건별). `Assets/Prefabs/Map/Map_Dalbam160.prefab`(바닥·벽 타일 + MapArea + Objects) 안에 물건 468개가 종류별 프리팹 `Assets/Prefabs/Map/Objects/*.prefab`(34종: house_a, stall_a, stree, tuft1 등)의 중첩 프리팹으로 들어 있다. 각 물건은 위치·이름·좌우 반전(FlipX)만 덮어쓴다. Game 씬에는 맵 프리팹 하나만 둔다.
- 2026-12-03: 앞뒤 느낌·반투명.
  - 반투명(CanopyFade): 당산나무 + 건물(house_a·house_b·shrine·jumak·pavilion·gate·rubble 3종) + 나무·대나무(stree·bamboo_a·bamboo_b) + 키 큰 소품(lamp_on·lamp_off·sotdae·jang_m·jang_f·doltap). 장터 가판은 제외.
  - 앞뒤 정렬: 모든 것이 **발밑(바닥) 기준**으로 정렬된다. 맵 물건 프리팹·원귀·보스·하영(게임·로비) SpriteRenderer의 Sprite Sort Point = Pivot.
  - 캐릭터·원귀·보스 시트의 그림 피벗을 발밑으로 옮겼다 (시트마다 첫 그림의 발 위치 기준, 하영 베기 이펙트 9장은 가운데 그대로). 그래서 캐릭터 위치(충돌·사거리)도 발밑이다. 보스 Visual 높이 0, 노리는 원귀 고리 내림 0, 하영 베기 이펙트는 발밑에서 0.6 위에 그린다.
- 2026-12-03: 하영 자동 공격 대상 = **강한 적 우선** (사거리 안에서 보스 > 중형 > 일반, 같은 등급이면 가장 가까운 적). 베는 순간(타격 프레임)에 대상을 다시 확인해 그쪽으로 벤다. 베는 방향은 발밑 노란 화살표로 보여 준다 (PlayerAttackVisuals, 사거리의 0.75배 거리).
- 2026-12-03 원귀 길찾기 (사용자가 추천안 4개 모두 선택), `Assets/Scripts/Game/Nav/EnemyNavigator.cs` (Game 씬 GameManager 오브젝트에 붙음):
  - 흐름장: 맵을 0.5유닛 칸으로 나눠 플레이어까지 최단 거리를 한 번만 계산(플레이어가 칸을 옮기면 다시, 최소 0.15초 간격). 원귀는 건물을 돌아온다. 땅 꺼짐 구덩이가 생기거나 사라지면 막힌 칸을 다시 본다.
  - 공격 자리: 플레이어 둘레 3줄(안쪽 줄 = 몸이 닿는 거리, 간격 0.9). 원귀마다 비어 있는 가장 가까운 자리(안쪽 줄 먼저)로 가고, 다 차면 바깥 줄에서 기다린다. 0.25초마다 다시 나눈다.
  - 밀어내기: 원귀끼리 겹치지 않고 한 줄로 늘어서지 않게 서로 밀어낸다 (원귀끼리는 물리 충돌도 있음).
  - 플레이어는 원귀·보스에게 막히지 않는다 (코드로 충돌 무시, ProjectSettings 안 건드림).
  - 보스도 건물에 막히면 흐름장을 따라 돌아온다 (공격 자리는 안 씀). 역귀는 호리병 사거리의 0.85배 거리에서 멈춰 던진다.
- 2026-12-03 UI 그림을 PC처럼 (기획서 11장 「UI 버튼 · 바」 + PC 씬에서 쓰던 자리 그대로):
  - 버튼: Btn 0 한지(누름 1) · 2 적=중요(출격·다시 하기·열기·해금, 누름 3) · 4 비활성 · 5 나무 간판(로비 들어가기, 누름 6). 한지 위 글씨는 먹 #080710, 적·나무 위는 한지색.
  - 틀: Frame 0 오방 한지 판(화면 바탕·스토리 칸) · 1 한지(초상화·설명·대화창) · 2 명단 칸 · 4 뒤로 · 6 엽전 상자 · 7~11 신내림 색 칸 · 12 자물쇠, Frame-2ver 7 이름판(제목) · 13 두루마리(결과).
  - HUD(사용자 선택: PC 구성 그대로 세로에): 위 경험치 바(Bar 2/3, ×2, 청) + Lv → 왼쪽 초상화 + 체력 바(Bar 0/1, 적) · 오른쪽 웨이브·시간·엽전 → 원한 4칸(Bar 4·6·6·8, 먹 채움, 넘긴 칸 테두리 짙은 적) → 보스 바(억쇠 Bar 10/11 3칸 · 어린 억쇠 12/13 1칸, ×2, 황).
  - 레벨업(사용자 선택): 부적 카드(powerUp 0, ×1.5) 3장 가로 + 이름판 + 신통력 아이콘.
- 2026-12-03: 타이틀 대문은 처음엔 닫힌 그림에 멈춰 있다가, 화면을 누르면 열리는 애니메이션(8장)을 한 번 재생하고 로비로 간다. 로딩 그림은 애니메이션 없이 첫 그림에 멈춘다 (Loading 씬 FrameLoop 꺼 둠, 진행 바는 그대로).
- 2026-12-03: 캐릭터 일러스트(도트 외 일러스트형)를 추가로 검토한다. 사용자 요청으로 이번에는 Claude Code에서 Gemini용 프롬프트를 만들었다 (아트 프롬프트는 Cowork라는 위 규칙의 예외): `docs/천명_캐릭터_일러스트_프롬프트.md` — 그림체는 **도트 캐릭터 그대로의 2등신(SD)을 매끈한 일러스트로** (처음 7등신 사람 비율 버전은 사용자가 맞지 않다고 해서 바꿈), 도트 참고 이미지 `docs/illust_ref/` 첨부, 용도 모집 전신·컷신 상반신·스토어 가로. 게임에 넣는 방법은 일러스트가 나온 뒤 정한다.
- 2026-12-03: 하영 그림이 오른쪽으로 치우쳐 보여서(왼쪽으로 뻗은 사인검 때문에 몸이 그림 칸 가운데가 아님) 하영 시트 25장의 피벗 가로 위치를 몸 중심(대기 그림 기준 71.5/128 = 0.5586)으로 옮겼다. 시트 전체가 같은 값이라 동작이 바뀌어도 흔들리지 않는다. 베기 이펙트 9장은 가운데 그대로. (신지현도 월도 때문에 75.5/128로 치우침 — 플레이할 수 있게 될 때 같은 방법으로 맞출 것)
- 2026-12-03: 나머지 캐릭터 7명(한주원·박규혁·이아라·최환조·신지현·임훈·심여레)도 플레이할 수 있게 한다 (사용자가 추천안 3개 선택).
  - 범위: **기본 공격 + 스탯만** (PC Unity 데이터 그대로, `Assets/Data/Characters/*.asset`). 고유 패시브·전용 신통력·스킬트리 효과는 개편 뒤.
  - 공격 방식 3가지 (`CharacterStats.attackStyle`): 베기(하영·신지현) / 찌르기(박규혁·임훈, 좁고 길게, 꿰뚫기) / 투사체(한주원 부적 3개 각각 다른 적 유도, 이아라 회전, 최환조 1명 꿰뚫음, 심여레 부채 바람 끝까지 꿰뚫음(-1) + 밀어내기 1칸). 투사체는 잠수한 물귀신을 못 맞힌다.
  - 해금: 로비 모집에서 엽전으로 (PC처럼). 고른 캐릭터가 로비 아바타·로비 초상화·게임 HUD 초상화·게임 캐릭터로 나온다 (`CharacterFrames`가 목록의 그림으로 대기·걷기·공격·쓰러짐을 돌림, Animator는 끔).
  - 사거리 고리는 사거리 4칸 이하일 때만 그린다 (원거리 캐릭터는 고리가 화면을 넘어서).
  - 그림 피벗: 7명 시트의 몸 그림 가로 피벗을 몸 중심으로 (신지현 0.5898, 나머지 0.47~0.50), 공격 이펙트·투사체 그림은 가운데(0.5, 0.5).
- 2026-12-03: 게임 일시정지 (사용자가 추천안 선택).
  - 버튼: HUD 오른쪽 위 (웨이브·시간·엽전 아래) `PauseButton`. 창 `PausePanel` (두루마리): 계속하기 · 다시 하기 · 로비로(포기) · 배경음/효과음 켜기·끄기.
  - 포기(다시 하기·로비로)해도 이번 판에 주운 엽전은 받는다 (쓰러졌을 때와 같음, 클리어 보너스는 없음).
  - 자동 정지: 앱을 나가거나(홈·전화) 화면을 잃으면 창이 열린다. 안드로이드 뒤로 가기(Escape)로 창을 열고 닫는다. 레벨업 고르는 중·결과 창에서는 열지 않는다.
  - 소리 설정은 save.json의 `bgmOn`·`sfxOn`에 저장. 아직 게임에 소리를 내는 코드가 없어서, 소리를 넣을 때 이 값을 따르게 한다.
- 2026-12-03: 앱 아이콘 = 하영 초상화(Portrait-Sheet_0) + 한지색 배경 #F3E8CB (사용자 선택). `Assets/Art/Icon/AppIcon/`: AppIcon_Background·AppIcon_Foreground(적응형 아이콘 두 겹, 432px, 얼굴 ×4 = 256px로 안전 영역 안) + AppIcon(일반·둥근 아이콘). Player Settings Android 아이콘 18칸에 모두 넣었다. Play 스토어용 512px 아이콘은 나중에 따로.
- 2026-12-03 폰 테스트 뒤 개편 (사용자 선택, 위의 로비·마당 결정을 바꿈):
  - 로비 = 탕탕특공대식. 마당·건물 4개·아바타·로비 조이스틱은 씬에서 지웠다 (마당 그림 파일 `Art/Lobby`는 남김). 스크립트 LobbyController·LobbyBuilding·ChoiceMapScreen·RecruitScreen 삭제.
  - 화면: 위 줄(초상화·이름·엽전) + 좌우로 밀어 넘기는 5개 화면 + 아래 탭 5개 [상점 | 영웅 | 시작 | 스토리 | Coming Soon], 처음은 시작. (`LobbyPager`, `LobbyHome`)
  - 상점: 화면만 ("준비 중" 칸 6개). **인앱 결제는 수익 모델을 정한 뒤** (Play 결제 SDK·법적 표시 필요, 사용자 확인 전에는 만들지 않음).
  - 영웅(`HeroScreen`): 8명 해금(엽전)·출전 고르기, 기본 공격·스탯 표시, 신내림 버튼(스킬트리 창). 레벨업은 버튼 자리만(준비 중) — 올릴 스탯·비용은 증강·스킬트리 개편 때 같이 정한다.
  - 시작(`StartPage`): 맵 카드(< > 로 고르기, 달밤의 폐장터만 열림) + 고른 캐릭터 도트 + 큰 적색 시작 버튼. 스토리: 스토리 보관함 6칸 + 컷신. Coming Soon: 안내 글.
  - 게임·로비 UI Canvas를 **Screen Space - Overlay**로 바꿨다 (UI 떨림 줄이기, 위 Screen Space - Camera 결정을 Game·Lobby에서 바꿈). Title·Loading은 그대로.
- 2026-12-03: **UI Canvas는 모두 Screen Space - Overlay가 기본** (사용자 결정: 카메라 거리 계산이 번거로움). Title·Loading도 Overlay로 바꾸고 4개 씬 Canvas의 Render Camera 연결을 비웠다. Overlay라 Canvas Sorting Layer `UI`·Plane Distance는 쓰이지 않는다. 앞으로 새 UI도 Overlay로 만든다. UI 배치는 사용자가 와이어프레임을 주면 그에 맞춰 다시 짠다.
  - 초당 60장 고정 (`AppBoot`, 안드로이드 기본 30장이 끊김·눈 피로의 원인). 끌기로 보는 거리를 화면 밀도에 맞춤 (0.06인치, 누름이 끌기로 바뀌는 것 방지).
  - 원귀·보스 Rigidbody2D 보간(Interpolate) 켬.
  - 이동 속도 0.8배: 캐릭터 8명·원귀 6종·보스 2종 데이터 값을 직접 바꿈 (하영 5 → 4). 스킬 속도(돌진 등)는 그대로.
  - 맵 조명(Game Global Light 2D): 밝기 0.65, 달빛 색 (0.78, 0.84, 1).
  - 발밑 그림자: `Art/Char/Shadow.png`(도트 타원 48×16, PPU 100), 하영·원귀·보스 프리팹 자식 Shadow (검정 35%, 정렬 -50 = 바닥 위·서 있는 것 아래). 너비 일반 0.6 · 억쇠 0.9 · 어린 억쇠 0.55.
  - 타격감 (`HitFeedback`, Game 씬 GameManager에 붙음, 값은 Inspector): 맞으면 0.07초 하얗게 번쩍(셰이더 `Shaders/SpriteHitFlash` = URP Sprite-Lit-Default + 번쩍임, 재질 `Materials/HitFlash`), 데미지 숫자(치명타는 크고 노랗게), 일반 원귀 맞을 때마다 0.1칸 밀림, 치명타 0.04초 멈춤(0.25초 간격) + 화면 흔들림 0.08, 보스 때릴 때 약한 흔들림 0.04. 옛 붉은 깜빡임은 뺐다.
  - 남은 문제: "다른 버튼이 눌림"은 어느 화면인지 사용자에게 확인 필요. 소리가 아직 없어 타격음 없음.
- 2026-12-02: 작업 방식은 지금처럼 Claude가 파일을 직접 고친다. Unity와 Claude Code를 잇는 MCP 연결 도구는 지금 쓰지 않는다 (나중에 다시 검토할 수 있음). Unity는 켜 둬도 되지만, ProjectSettings를 고칠 때는 먼저 꺼 달라고 한다. 열린 씬을 고치면 사용자에게 Unity에서 Reload를 누르라고 알린다.

## 3. 사용자 요구 (원문)

> 사람이 직접 수정도 할 수 있고, 참여할 수 있게, 게임에서 바로 작업을 해야 해. (Build → 새로고침 같은 걸로 하지 말고)

- 참고: 이전 PC 천명은 `UICanvasBuilder.cs` 같은 에디터 스크립트로 메뉴를 눌러 UI를 만들었다. 이 방식이 위 요구에서 말하는 "Build → 새로고침"으로 보인다. 정확한 뜻은 작업전 질문 2번으로 확인한다.

## 4. Git 규칙

- 작업·커밋은 `jiwon` 브랜치에서만. 파일을 고치거나 커밋하기 전에 매번 현재 브랜치가 `jiwon`인지 확인하고, `main`이면 멈추고 사용자에게 알린다.
- push는 사용자가 GitHub Desktop에서 한다.
- `.gitignore`는 저장소 맨 위에 있고 Unity 프로젝트는 하위 폴더라, 규칙이 `**/[Ll]ibrary/`처럼 `**/`로 시작한다. 이 형태를 유지한다.
- Unity 에디터가 켜져 있으면 ProjectSettings 파일을 직접 고친 내용이 덮어써질 수 있다. 설정 파일을 직접 고칠 때는 사용자에게 에디터를 꺼 달라고 먼저 말한다.

## 5. 보안·정책 규칙 (Unity Android 게임)

- Unity는 6000.3.29f1. CVE-2025-59489 및 2026년 10월 공지(CVE-2026-111497 Brotli, CVE-2026-111943 eMudhra)의 패치 버전 이상만 쓴다. 버전을 바꾸거나 새 패치가 나오면 Unity 보안 공지를 확인한다.
- Android targetSdk는 36 이상, 빌드는 AAB + ARM64 + IL2CPP. 16KB 페이지 정렬 경고가 나오면 플러그인을 최신으로 올린다.
- AndroidManifest의 exported Activity는 메인 Activity 외에는 추가하지 않는다. 인텐트 extras나 커맨드라인 인자를 신뢰하지 않는다.
- Development Build로 업로드하지 않는다. 통신은 HTTPS만 쓴다.
- Brotli 압축 해제 API(BrotliStream, BrotliDecoder, HttpClient의 Brotli)에 외부 데이터를 넣지 않는다.
- 불필요한 권한(연락처, 위치, 통화 기록, 로컬 네트워크 등)은 요청하지 않는다. 서드파티 SDK는 꼭 필요한 것만 최소로 쓴다.
- API 키·비밀 값과 keystore를 코드·git에 넣지 않는다.
- 개인정보는 로그·PlayerPrefs에 평문으로 저장하지 않는다. 처음에는 개인정보를 수집하지 않는 설계로 간다.
- 화면 방향 고정이나 크기 조절 차단 코드에 의존하지 않는다 (태블릿·폴더블).
- 유료 확률형 아이템, 사용자 간 채팅은 사용자 확인 없이 만들지 않는다.
- 위 규칙에 어긋나는 제안은 하지 말고, 위반 여부를 먼저 알린다.

## 6. Claude 작업 규칙

1. 지침서에 어긋나는 코드나 방법은 제안하지 말고, 위반 여부를 먼저 알린다.
2. 업로드, 서명 키·비밀번호, 권한·SDK·패키지 추가·삭제, 개인정보·결제·광고 기능, Play Console 설정·제출은 작업 전에 멈추고 쉬운 말로 설명한 뒤 사용자 확인을 받는다. 확신이 없으면 추측하지 말고 묻는다.
3. 플레이어에게 피해가 갈 수 있는 부분은 한 번 더 생각해서 먼저 알린다.
4. 정책·날짜·버전은 바뀔 수 있으니 중요한 내용은 최신 공식 문서로 다시 확인한다.
5. 사용자는 정책에 익숙하지 않으므로, 사용자가 직접 해야 할 일(Unity 안에서 누를 것, Play Console 작업 등)은 따로 간단히 정리해 알려준다.
6. **임의로 값을 정하거나 내용을 덧붙이지 않는다.** 필요하면 먼저 묻는다.
7. 한국 법(게임산업법, 개인정보 보호법, 전자상거래법, 정보통신망법, 청소년 보호법)을 함께 지킨다. 세부는 지침서 참고.
8. 결정·교훈처럼 오래 남길 내용은 이 파일 「2. 확정된 결정」에 적는다.

## 7. 기획서 사용 시 주의

- `docs/천명_기획서_v1.3.md`는 **PC 버전(가로형, 2인 협동)** 기획서(v1.3, 26.11.23)를 MD로 옮긴 것이다. 그림은 빠져 있고, 원본은 `C:\CM\cheonmyeong\CheonMyeong_Resources\[기획서] 천명_261114.docx`다.
- 모바일 리모델링에서 무엇을 그대로 쓰고 무엇을 바꿀지는 아직 정하지 않았다. 기획서 내용을 모바일에 옮길 때는 사용자에게 먼저 확인한다.
- 캐릭터 증강(공통·전용), 스킬트리(신내림), 캐릭터 고유 패시브는 **전부 개편 예정**이다 (26.10.26 공지). 이 수치로 더 쌓지 않는다.
- 이전 PC 버전의 스탯 기준은 기획서·엑셀이 아니라 **실제 Unity 데이터**였다 (예섭 브랜치 `that`의 `Assets/Data/...`). 이동 속도는 게임 단위 × 60 = 문서 단위 (예: 2.5 → 150).
- 함께 있는 원본 문서 (`C:\CM\cheonmyeong\CheonMyeong_Resources`): [스토리] 천명.docx, [맵] 천명_달밤의폐장터_배치_261120.docx, [사운드] 천명_261116.docx, [아트] 천명_UI_에셋.docx, [컷신] 천명_인트로_261124.docx, [스탯] 천명_캐릭터_261012.xlsx, 소개 PPT. 원본 .aseprite는 `Art_Aseprite\`.

## 8. 대화 규칙 (사용자 결정)

- 프로젝트 지침: AI에게 욕설·비방·떼쓰기 금지. 단, 게임 스토리 요소(예: 히로인끼리 말싸움)에서는 허용.
- 사용자가 먼저 욕을 하면 장난 수위에서만 비슷하게 받아치고 「닥쳐」로 마무리한다. 가족·외모·혐오 표현은 쓰지 않고, 사용자가 진짜 기분 상해 보이면 바로 멈춘다 (26.11.22 결정).
