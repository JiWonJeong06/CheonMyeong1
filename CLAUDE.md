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
  - 각 씬: Main Camera(+ Pixel Perfect Camera: PPU 64, 360×640), Global Light 2D, Canvas(Screen Space - Camera, Render Camera = Main Camera, Plane Distance 100, Sorting Layer UI / Scale With Screen Size 360×640, Reference PPU 64) 아래 SafeArea, EventSystem(Input System UI 모듈)
- 스크립트: `Assets/Scripts/SafeArea.cs` (안전 영역에 UI 판을 맞춤)
- 프로토타입 (Game 씬): 스크립트 `Assets/Scripts/{Data,Game,UI}` (namespace CheonMyeong), 데이터 `Assets/Data/{Characters,Enemies,Waves,LevelUp}`, 프리팹 `Assets/Prefabs` (원귀 3종·Soul), 애니메이션 `Assets/Animations` (PC에서 복사).
  - Game 씬: Player(하영, Dynamic 질량 50), Map_Dalbam160(PC 씬에서 옮긴 달밤 폐장터 맵 + MapArea), GameManager, SpawnRoot, SafeArea 아래 Joystick·HUD·LevelUpPanel·ResultPanel. Main Camera에 CameraFollow(맵 밖 안 보이게).
  - Game 씬 Pixel Perfect Camera만 540×960 (세로 15칸). Title·Loading·Lobby는 360×640 그대로. UI Canvas Scaler는 360×640 그대로.
  - 2D 렌더러(Renderer2D.asset) 정렬: Custom Axis (0,1,0) — 아래쪽에 있는 것이 앞에 그려짐.
  - 거리·속도는 PC 값 그대로 (맵 기준 유닛, 맵 PPU는 PC도 64였음).
  - 공격 표시(PlayerAttackVisuals): 사거리 고리, 노리는 원귀 빨간 고리, 하영 베기 이펙트(PC EFFECT 9프레임, 50ms).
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
