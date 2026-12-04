# 천명 모바일 — UI 배치 v5 (Claude Code 전달용)

> 작성 2026-12-04 · Cowork에서 정리
> 원본 Figma: 「천명 모바일 WireFrame」 https://www.figma.com/design/6mCNtPPKWodV6BxOEJx0WW → 섹션 「v5 (12/04 수정안)」
> Figma 프레임은 1080×1920이고, **이 문서의 숫자는 모두 ÷3 한 UI 기준(360×640) 값**이다. 크기는 대략값이니 비율과 순서를 우선한다.
> 레이어 이름 = Unity 오브젝트 이름(안). 「확인 필요」는 정지원이 아직 정하지 않은 것(추천안으로 그려 둠) — 구현은 하되 쉽게 바꿀 수 있게 둔다.

---

## 0. 정지원 결정 (12/04) — 모든 화면 공통

1. **한지 배경을 쓰지 않는다.** 모든 화면 배경은 먹색 단색(Figma 기준 #121217 정도), 패널은 조금 밝은 먹색(#21212A 정도). (정확한 색은 확인 필요)
2. **로비 아래 탭 바는 따로 떨어진 버튼 모양을 쓰지 않는다.** 화면 가로를 꽉 채운 5칸, 칸 사이는 얇은 선. 지금 화면 칸만 진홍색으로 채운다.
3. **재화에 다이아 추가.** 위쪽 바에 다이아 · 엽전 두 개. (다이아 얻는 법·쓰는 곳은 미정 → 지금은 표시만, 기능은 만들지 않는다)
4. **로비에 설정 버튼 추가** (위쪽 바 오른쪽, 재화 아래).
5. **레벨업 카드는 세로로 긴 부적 모양 3장을 가로로 나란히.** 가로로 긴 카드를 위아래로 쌓지 않는다.
6. **그림은 전부 도트.** Gemini 일러스트는 아직 쓰지 않는다.
7. 사람이 Unity에서 직접 고칠 수 있게: UI는 씬·프리팹에 실제 오브젝트로 두고, 메뉴를 눌러 다시 생성하는 에디터 스크립트 방식은 쓰지 않는다 (CLAUDE.md 「사용자 요구」).

### 공통 틀
- 안전 영역: 위 약 37, 아래 약 23은 버튼·글자를 두지 않는다 (실제 값은 Screen.safeArea).
- 로비 5화면은 같은 틀: **TopBar(위) → Content(남은 높이 전부) → TabBar(아래)**. Content만 좌우로 밀어 넘긴다.

### TopBar (로비 공통, 높이 약 81)
```
TopBar →
  ProfileBox →            (어두운 패널, 크게)
    Portrait [57x57]      출전 영웅 초상 (도트)
    ProfileText ↓
      HeroNameText "하영"
      HeroLevelText "Lv.1"
  (빈 공간)
  RightBox ↓ (오른쪽 정렬)
    CurrencyRow →
      DiamondBox (아이콘 + DiamondText "0")
      CoinBox    (아이콘 + CoinText "926")
    SettingsButton "⚙"    → 04 설정 팝업
```
- ProfileBox 누르기 → 02-2 영웅 (확인 필요)

### TabBar (로비 공통, 높이 약 67, 가로 꽉 채움)
```
TabBar → 5칸 같은 너비, 칸마다 아이콘(위) + 글자(아래)
  Tab_Shop "상점" | Tab_Hero "영웅" | Tab_Start "시작" | Tab_Story "스토리" | Tab_ComingSoon "Coming Soon"
```
- 처음 화면 = 시작. 탭 누르기와 좌우 밀기 둘 다 같은 순서로 이동.
- 선택된 칸: 진홍 채움 + 위쪽 진한 선. 나머지: 어두운 칸.

---

## 1. 화면별 배치

### 01 타이틀
```
(위 여백)
CharacterLineup [360x253]   천명 캐릭터 8명 도트 단체 장면 (문 삭제)
TitleLogo [213x73]          「천명」 제목 도트 글자 — 캐릭터 아래로
TapToStartText "화면을 누르면 시작"
(아래 여백)
VersionText "v1.0.0"        오른쪽 아래 작게 (위치 확인 필요) — Application.version
```
- 아무 곳이나 누르기 → 02-3 시작. 대문 열리는 애니메이션은 삭제.

### 02-1 로비 · 상점
```
Content ↓
  TitleText "상점"
  ShopGrid (2열 × 3행) — ShopSlot_1~6 [157x87] "준비 중"
  NoteText "나중에: 영웅 구매 · 다이아 상품 (수익 모델 정한 뒤)"
```
- 칸 누르기 → 아무것도 안 함(준비 중). **결제·광고 기능은 만들지 않는다.**
- 나중에 영웅 구매가 여기로 온다.

### 02-2 로비 · 영웅
```
Content ↓
  HeroDex (도감, 4열 × 2행) — HeroSlot_하영 … HeroSlot_심여레 [73x61]
      각 칸: HeroImage(도트) / NameText / StateText("보유" 또는 "상점에서 구매")
             왼쪽 위 LvBadge "Lv.1" (보유한 영웅만)
  SelectedHero →
    HeroPreview [60x60]   고른 영웅 도트 IDLE (크게)
    Texts ↓  HeroNameText / AttackTypeText "사인검 · 근접 · 다수" / AttackDescText
  StatRow (5칸 같은 너비) — Stat_1~5: Label + Value
      체력 150 | 공격력 20 | 공격 속도 0.8/초 | 이동 속도 - | 사거리 -   (5칸 이름 확인 필요)
  Buttons → DeployButton "출전" | LevelUpButton "레벨업 (준비 중)" (비활성) | SkillTreeButton "신내림"
  OwnedHeroes ↓
    OwnedTitle "보유 영웅"
    OwnedList (좌우 스크롤) — 보유한 영웅만 HeroSlot으로 (출전 중이면 StateText "출전 중")
```
- 도감 칸 누르기 → SelectedHero에 그 영웅 표시. 미보유는 「상점에서 구매」 → 02-1 상점.
- 출전 → 출전 영웅 변경, TopBar 프로필에 반영.
- 신내림 → 03 신내림 (지금 고른 영웅의 트리, 확인 필요).
- 지금 구현의 「엽전으로 해금」을 상점으로 옮길지는 수익 모델 결정 뒤 — 당장은 기존 해금 기능을 지우지 말고 확인할 것.

### 02-3 로비 · 시작 (처음 화면)
```
Content ↓ (가운데 정렬)
  StageMap [339x300]       1스테이지 맵 크게 · 달밤의 폐장터 — 좌우로 밀어 스테이지 선택
  StageDots               스테이지 위치 점 (지금 칸만 진하게)
  StageNameText "1스테이지 · 달밤의 폐장터"
  StartButton [339x60] "시작"   크게, 글자도 크게
  BottomGap [37]          버튼을 탭 바에서 살짝 위로 띄움
```
- 삭제: 맵 이름판, ◀ ▶ 화살표, 캐릭터 그림(출전 영웅은 TopBar 프로필로 보여 줌).
- 맵 좌우 밀기 → 다른 스테이지 (지금은 1스테이지만 열림). 시작 → 05 로딩 → 06 인게임.
- 주의: Content 좌우 밀기(로비 페이지 전환)와 StageMap 좌우 밀기(스테이지 선택)가 겹친다. 맵 위에서 민 것은 스테이지 선택으로 처리하는 등 구분 필요 — 방식 정하기 전에 정지원에게 확인.

### 02-4 로비 · 스토리
```
Content ↓
  TitleText "스토리 보관함"
  StoryGrid (2열 × 3행) — StorySlot_1~6 [157x100]  (1번 = 억쇠 등장, 나머지 잠김)
```
- 열린 칸 → 그 컷신 재생 · 잠긴 칸 → 열리는 조건 안내.

### 02-5 로비 · Coming Soon
```
Content ↓ (가운데)
  ComingSoonImage [167x167] / TitleText "Coming Soon" / DescText "새로운 콘텐츠를 준비하고 있습니다."
```

### 03 신내림 (스킬트리)
```
Header → BackButton "<"          (「신내림」 두루마리 제목 삭제, 엽전 표시 삭제)
SkillTreeGraph [339x417]          노드 그래프, 아래→위 (기본 → 갈래 → 관문 → 각성), 위아래 스크롤
NodeDescBox ↓  NodeNameText / NodeDescText
UnlockButton [339x41] "열기 · 엽전 100"
NoteText "신내림은 개편 예정이라 지금은 게임에 효과가 없습니다."
```
- 캐릭터 이름 버튼 8개 삭제. < → 02-2 영웅.

### 04 설정 (로비 ⚙ 팝업) — 항목 전체 확인 필요
```
SettingsPanel ↓ (가운데 팝업, 뒤는 어둡게)
  Header → TitleText "설정" | CloseButton "X"
  Row_BGM "배경음" + Toggle
  Row_SFX "효과음" + Toggle
  Row_Vibration "진동" + Toggle
  PrivacyButton "개인정보처리방침"   (출시 때 웹 링크 필요, 지금은 자리만)
  TermsButton "이용약관"
  VersionText "버전 v1.0.0"
```
- X / 바깥 누르기 → 닫기. 켜기·끄기는 save.json에 저장.

### 05 로딩
```
(위 여백)
TaegeukSpinner [120x120]   도트 태극(음양) — 천천히 회전 (일월오봉도 그림 삭제)
(아래 여백)
ProgressBar [307x7]
LoadingText "불러오는 중…"
TipText (선택)
```
- 태극 도트 그림은 아직 없음 → 그림이 오기 전까지 자리 표시용으로.

### 06 인게임 (HUD) — 지금 구현 구성 그대로
```
ExpRow →     ExpBar (가로 꽉) | LevelText "Lv.1"
HUDRow →     PlayerCard (Portrait + HealthText + HealthBar) | (빈 공간) | StatusCard (WaveTimerText "웨이브 1/10 · 01:15", CoinRow) | PauseButton "II"
GrudgeGauge → 4칸 같은 너비: 맑음 | 짙음 | 한 | 폭주
BossBar ↓    BossNameText + BossHealthBar  (보스 나올 때만)
GameArea     터치 = 플로팅 조이스틱 (화면 아무 곳)
```
- II / 안드로이드 뒤로 가기 / 앱 나가기 → 08 일시정지 · 레벨업 → 07 · 쓰러짐·최종전 끝 → 09 결과.

### 07 레벨업 (임시 카드 3종)
```
TitleText "레벨업! 하나를 고르세요"
PowerUpCards → (가로로 3장 나란히, 같은 너비)
  PowerUpCard_1~3 [108x233]  세로로 긴 부적 모양
     위→아래: Icon [67x67] / Title / Desc / LevelText
     1: 공격력 +10% "모든 공격의 피해가 늘어난다"
     2: 공격 속도 +10% "더 자주 공격한다"
     3: 이동 속도 +10% "더 빨리 움직인다"
NoteText "신통력·증강은 개편 뒤 이 자리에 들어감"
```
- 카드 누르기 → 적용 후 게임 계속. LevelText("Lv.1 → 2")는 신통력 단계 자리 — 임시 카드에는 비워 두거나 숨긴다.

### 08 일시정지
```
PausePanel ↓ (가운데)
  TitleText "일시정지"
  ResumeButton "계속하기" / RetryButton "다시 하기" / ExitButton "로비로 (포기)"
  ExitNoteText "포기해도 이번 판에서 주운 엽전은 받습니다"
  Row_BGM "배경음" + Toggle / Row_SFX "효과음" + Toggle
```
- 계속하기 → 06 · 다시 하기 → 05 로딩 → 06 · 로비로 → 02-3 시작. (지금 구현과 같음)

### 09 결과
```
ResultTitleText "봉인 성공 / 실패"
ResultImage [233x140]
StageText "달밤의 폐장터 · 웨이브 10/10"
ResultStats ↓  처치 수 / 버틴 시간 / 원한(단계) / 획득 엽전     (항목 확인 필요)
(빈 공간)
Buttons →  RetryButton "다시 하기" | LobbyButton "로비로"
```

---

## 2. 화면 이동 한눈에

```
01 타이틀 ─누르기→ 02-3 시작
로비 5화면: 02-1 상점 ⇄ 02-2 영웅 ⇄ 02-3 시작 ⇄ 02-4 스토리 ⇄ 02-5 Coming Soon  (탭 / 좌우 밀기)
  ⚙ → 04 설정 팝업
  02-2 영웅 ─신내림→ 03 신내림 ─<→ 02-2
  02-3 시작 ─시작→ 05 로딩 → 06 인게임
06 인게임 ─레벨업→ 07 → 06
06 ─II/뒤로/앱 나가기→ 08 일시정지 ─계속→ 06 / ─다시→ 05 / ─로비로→ 02-3
06 ─끝→ 09 결과 ─다시→ 05 / ─로비로→ 02-3
```

## 3. 아직 안 정한 것 (구현 전에 정지원에게 확인)
1. 다이아: 얻는 법·쓰는 곳 (유료 재화면 수익 모델과 확률 공개 의무에 연결)
2. 배경색 정확한 값, 버전 표시 위치
3. 설정 항목, 스탯 5칸 이름, 결과 화면 항목
4. 프로필 누르면 영웅 화면으로 갈지
5. 로비 좌우 밀기와 스테이지 좌우 밀기 구분 방법
6. **UI 그림(버튼·틀) 번호:** PC UI 그림(한지 판·두루마리 등)은 한지 배경 금지로 많이 못 쓸 수 있다. 새 UI 그림을 정하기 전까지는 단색 패널·버튼으로 구현해 두고, 나중에 그림만 바꿔 끼울 수 있게 한다.
