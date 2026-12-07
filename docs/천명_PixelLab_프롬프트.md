# 천명 — PixelLab 프롬프트 (Claude 임시 그림 + 로딩)

2026-12-05 · Claude Code 작성 (사용자 요청, 아트 프롬프트는 Cowork라는 규칙의 예외)

- **모든 그림을 32×32 캔버스로 만든다.** 프롬프트 하나에 스타일까지 다 들어 있으니 그대로 복사해 붙인다 (각 300자 안쪽).
- 배경 투명. 그림을 32×32 칸 **가운데에** 둔다.
- 만든 PNG를 `docs/pixellab_out/`에 이름(아래 「파일」)대로 두고 알려 주면, Claude가 게임 크기로 맞춰 시트에 넣는다 (.meta 칸 ID 유지 → 게임 연결 그대로).
  - 게임 크기가 32보다 작으면 줄이고, 64·120처럼 크면 정수 배로 키운다 (도트 그대로).
- **「white and gray only」가 들어간 그림은 꼭 흰색~회색으로만.** 게임 코드가 색을 곱해 칠한다.

---

## 1. 장비 · 재화 아이콘 (게임 20×20, `Art/Goods/Equip-Sheet.png`)

등급 색은 게임이 테두리·빛으로 따로 칠하므로 아이콘에 등급 색은 넣지 않는다.

| 파일 | 프롬프트 |
|---|---|
| Equip_Head | `32x32 pixel art item icon, Korean black horsehair gat hat with wide brim, centered, dark outline, Joseon folk shaman dark fantasy, transparent background, no anti-aliasing` |
| Equip_Robe | `32x32 pixel art item icon, Korean shaman robe with red and blue sleeves and white collar, front view, centered, dark outline, Joseon folk dark fantasy, transparent background, no anti-aliasing` |
| Equip_Charm | `32x32 pixel art item icon, yellow paper talisman with red brush calligraphy, slightly tilted, centered, dark outline, Korean shaman dark fantasy, transparent background, no anti-aliasing` |
| Equip_Shoes | `32x32 pixel art item icon, pair of Korean woven straw sandals, side view, centered, dark outline, Joseon folk style, transparent background, no anti-aliasing` |
| Equip_Norigae | `32x32 pixel art item icon, Korean norigae ornament, green jade knot with red silk tassel, centered, dark outline, Joseon folk style, transparent background, no anti-aliasing` |
| Equip_Yeongok | `32x32 pixel art currency icon, round translucent jade bead glowing pale cyan-green, small white shine, faint inner swirl, centered, dark outline, Korean shaman fantasy, transparent background, no anti-aliasing` |
| Equip_Ohsaek | `32x32 pixel art currency icon, folded silk cloth with five color stripes blue red yellow white black, centered, dark outline, Korean folk style, transparent background, no anti-aliasing` |
| Equip_Bundle | `32x32 pixel art reward icon, tied beige cloth bundle with knot on top and crimson pattern, centered, dark outline, Korean folk style, transparent background, no anti-aliasing` |

---

## 2. 타격 불꽃 (게임 17×17 × 10장, `Art/FX/HitSpark-Sheet.png`)

| 파일 | 프롬프트 |
|---|---|
| HitSpark_0 | `32x32 pixel art soul fire wisp, teardrop flame about 20px tall, brightest core, white and gray only, centered, transparent background, no anti-aliasing, game hit effect` |
| HitSpark_1 | `32x32 pixel art small soul fire wisp, teardrop flame about 12px tall, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_2 | `32x32 pixel art tiny glowing dot about 6px, white core gray edge, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_3 | `32x32 pixel art single 2x2 white pixel dot, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_4 | `32x32 pixel art four point star sparkle about 20px, thin cross glint, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_5 | `32x32 pixel art small four point star sparkle about 10px, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_6 | `32x32 pixel art thin impact ring 10px wide, 1px line, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_7 | `32x32 pixel art thin impact ring 18px wide, 1px line, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_8 | `32x32 pixel art thin impact ring 26px wide, 1px line, white and gray only, centered, transparent background, no anti-aliasing` |
| HitSpark_9 | `32x32 pixel art fading impact ring 32px wide, broken dashed 1px line, white and gray only, centered, transparent background, no anti-aliasing` |

---

## 3. 빛 · 그림자

| 파일 (게임 크기) | 프롬프트 |
|---|---|
| DropGlow (40×40) | `32x32 pixel art soft glow halo, 3 stepped concentric rings, white center to light gray edge, flattened oval lying on ground, white and gray only, transparent background, no anti-aliasing` |
| Shadow (48×16) | `32x32 pixel art flat oval ground shadow, wide and thin about 30x10px, solid dark gray, hard pixel edges, centered, transparent background, no anti-aliasing` |

---

## 4. 신통력 이펙트 (`Art/FX/Sintong/Sintong-Sheet.png`)

방향이 있는 것은 **오른쪽을 향하게**, 장판·고리는 **위에서 내려다본 원**.

### 4-1. 공통

| 파일 (게임 크기) | 프롬프트 |
|---|---|
| Charm (10×16) | `32x32 pixel art flying yellow paper talisman with red calligraphy, vertical, centered, dark outline, Korean shaman fantasy, transparent background, no anti-aliasing` |
| FireField (64×64) | `32x32 pixel art top-down circle of blue-white ghost fire on the ground, flames around the rim, Korean folk fantasy, transparent background, no anti-aliasing` |
| Bell (14×14) | `32x32 pixel art Korean shaman brass bell, gold with dark outline, centered, transparent background, no anti-aliasing` |
| Bird (16×12) | `32x32 pixel art small wooden spirit bird flying right, glowing cyan eye, Korean sotdae style, dark outline, transparent background, no anti-aliasing` |
| Feather (10×4) | `32x32 pixel art sharp white feather projectile pointing right, thin and small, centered, transparent background, no anti-aliasing` |
| Millstone (24×24) | `32x32 pixel art round gray stone millstone with center hole and wooden handle, top-down, dark outline, transparent background, no anti-aliasing` |
| Fan (16×16) | `32x32 pixel art open Korean folding fan, red and white, spinning, dark outline, centered, transparent background, no anti-aliasing` |
| Bolt (14×48) | `32x32 pixel art vertical jagged lightning bolt striking down, white core cyan edge, full height, transparent background, no anti-aliasing` |
| Rope (64×64) | `32x32 pixel art top-down ring of Korean straw rope with white paper strips and red peppers hanging, transparent background, no anti-aliasing` |
| Jegi (12×14) | `32x32 pixel art Korean jegi shuttlecock, coin base with colorful paper tassel on top, dark outline, transparent background, no anti-aliasing` |
| Rocket (18×6) | `32x32 pixel art Joseon fire arrow rocket flying right, small flame at tail, thin, centered, transparent background, no anti-aliasing` |
| Burst (32×32) | `32x32 pixel art explosion burst, crimson and gold, radial spikes, centered, transparent background, no anti-aliasing` |
| Warn (32×32) | `32x32 pixel art top-down red warning circle on ground with cross mark, thin lines, transparent background, no anti-aliasing` |

### 4-2. 캐릭터 전용

| 파일 (게임 크기) | 프롬프트 |
|---|---|
| Sword (8×26) | `32x32 pixel art straight Korean sword pointing down, steel blade with star dots, vertical, dark outline, transparent background, no anti-aliasing` |
| Blades (64×64) | `32x32 pixel art top-down circle of small spinning blades scattered on ground, steel and cyan, transparent background, no anti-aliasing` |
| Spin (64×64) | `32x32 pixel art top-down full ring of white-cyan crescent sword slash strokes, transparent background, no anti-aliasing` |
| Shock (64×64) | `32x32 pixel art top-down ground shockwave ring with dust and pebbles pushed outward, transparent background, no anti-aliasing` |
| Crack (64×64) | `32x32 pixel art top-down cracked ground, dark fissures spreading from center, transparent background, no anti-aliasing` |
| Knife (16×6) | `32x32 pixel art Korean shaman ritual knife with paper streamer flying right, thin, centered, transparent background, no anti-aliasing` |
| Arrow (20×5) | `32x32 pixel art wooden arrow with feather fletching flying right, thin, centered, transparent background, no anti-aliasing` |
| Spikes (64×64) | `32x32 pixel art top-down circle of sharp wooden stakes sticking out of ground, transparent background, no anti-aliasing` |
| Moon (64×64) | `32x32 pixel art thin glowing full moon ring, pale gold, bright edge, empty center, transparent background, no anti-aliasing` |
| SlashMark (16×16) | `32x32 pixel art single diagonal sword slash mark, white with cyan edge, centered, transparent background, no anti-aliasing` |
| Arc (64×64) | `32x32 pixel art wide crescent sword slash facing right, white-cyan sweeping stroke, transparent background, no anti-aliasing` |
| Petal (8×6) | `32x32 pixel art single small pink plum blossom petal, centered, transparent background, no anti-aliasing` |
| Wind (64×64) | `32x32 pixel art swirling wind vortex, curved white-cyan streaks spiraling, transparent background, no anti-aliasing` |

---

## 5. 로딩 화면 (Loading 씬)

| 파일 (게임 크기) | 프롬프트 |
|---|---|
| Loading_Taegeuk (120×120, 게임이 돌림) | `32x32 pixel art Korean taegeuk emblem, crimson top and deep blue bottom swirl, thin beige outer ring, perfectly centered for rotation, transparent background, no anti-aliasing` |
| Loading_BarFrame (307×7로 늘림) | `32x32 pixel art horizontal progress bar frame 32x9px in the middle, dark wood with crimson end caps, hollow inside, transparent background, no anti-aliasing` |
| Loading_BarFill (307×7로 늘림) | `32x32 pixel art horizontal bar fill 32x5px in the middle, crimson with lighter top row highlight, flat ends, transparent background, no anti-aliasing` |

- 진행 바는 양 끝을 고정하고 가운데를 늘리는 9-slice로 넣는다.
- 태극은 32 → 120이라 약 4배로 커진다 (도트가 굵게 보임). 더 섬세하게 하려면 64×64로 한 번 더 만들어도 된다.
