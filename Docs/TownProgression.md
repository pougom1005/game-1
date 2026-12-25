# 마을과 영구 성장

기존 `Assets/_Game/Scenes/Town.unity`에서 시작한다. 미궁 내부 레벨과 골드는 탐험에만 적용되고, 캐릭터 성장과 재화는 기존 `journey` 프로필에 저장된다. 실제 결제는 연결하지 않았다.

## 조작

- WASD로 이동하고 시설 근처에서 E로 연다. ESC로 창을 닫는다.
- 중앙 광장에서 직업 선택, 성장, 각성을 이용한다. 무기는 북서쪽 대장간이나 미궁 입구의 ‘무기 변경’에서 철검, 방패검, 대검 중 하나를 고른다. 기본은 철검이다.
- 북쪽 미궁 입구에서 미궁과 난이도를 선택한다. 탐험 중 R을 누르면 즉시 중도 귀환 결과가 열린다. 보상 선택이나 인벤토리가 열려 있으면 먼저 닫는다.
- 도서관에서 도감, 업적, 미궁별 기록을 확인한다. 길드 의뢰소에서는 일일·주간·월간 보상을 개별 또는 일괄 수령한다.
- 상점, 패스, 성장, 과제는 화면 우측 하단에 있다. P로 패스를 연다.
- V로 가방을 연다. 아이템을 짧게 누르면 정보 창이 열리고, 길게 눌러 끌면 이동하거나 교환한다. 선택한 아이템은 Delete로 버린다. 버리기 키는 마을 설정 창에서 Delete, Backspace, X, G 중에서 바꾼다. 아이템을 휴지통으로 끌어다 놓아도 확인 창을 거쳐 삭제된다. 정보 창은 × 버튼, 창 바깥 클릭, Esc로 닫는다.
- 좌클릭은 기본 공격, 우클릭은 장착한 무기의 고유 스킬이다. 마을에서도 쓸 수 있지만 동작과 이펙트만 나오고 피해는 주지 않는다.
- 미궁에서 전투 중이 아닐 때 M을 누르면 지도가 열린다. 이미 방문한 방(초록색)을 클릭하면 그 방으로 이동한다. L은 미니맵을 접는다.

## 마을 확장과 연결 동굴

| 항목 | 위치 | 설정 |
|---|---|---|
| 마을과 광장 크기, 길 폭 | Town 씬의 TownController | District Scale 1. 1이면 마을 원화 한 장을 화면 픽셀에 1:1로 맞춰 그대로 쓴다(41.8×23.5칸, 화면 폭의 약 3.5배). 2 이상으로 올리면 건물 사이를 벌려 다시 배치하며 이때만 Square Scale, Road Width, Lane Width를 쓴다. |
| 방 크기와 통로 | LabyrinthTest 씬의 LabyrinthManager | Combat 1.125(16×10칸), Elite 1.4(20×12칸), Boss 1.7(24×16칸), Utility 1.125, Passage Width 3, Passage 4×3, Entry Depth 2, Portal Fade 0.2 |
| 방 사이 통로 | LabyrinthManager의 Passage | (4, 4). 방 벽에서 접합면까지의 거리이며 두 방의 값을 더하면 통로 길이다. 열과 행마다 가장 큰 방에 맞춰 간격을 정한다. 최솟값은 (4, 3)이다. |
| 몬스터 체력 배율 | `Resources/Difficulty.asset`의 Health Multiplier | 일반 7.5, 엘리트 25, 중간·층·최종 보스 50. 층과 난이도 보정을 적용한 뒤 최대 체력에만 곱한다. |
| 몬스터 등급별 크기 | `Resources/Difficulty.asset`의 Size Multiplier | 순서대로 일반 1, 엘리트 2, 중간 보스 2.5, 보스 3, 최종 보스 3. 여기에 모든 몬스터 공통인 Body Scale 0.7(화면에 맞춘 몸집)을 곱한다. 공격 거리는 아래의 거리 배율을 따로 따른다. 일반 몬스터 그림의 평균 높이를 1로 본다. 그림, 충돌 반지름, 피해 숫자 위치, 공격 거리가 함께 바뀌고 이동·공격 속도는 그대로다. |
| 몬스터 변이 확률 | `Resources/Difficulty.asset`의 Variant Chance | 기본형 대신 변이가 나올 확률(0.3)이다. 종족이 가진 변이끼리는 비중대로 나온다. |
| 종족별 변이 | `ScriptableObjects/Races/*.asset` | Variant Type은 그 종족에 허용된 단 하나의 변이 종류(Race 또는 Element)다. Variants의 Weight는 등장 비중이며 0이면 나오지 않는다. Squad는 방 전체가 그 종족의 무리가 될 확률(고블린 0.4)이다. |
| 등장 종족 | `Resources/Themes/NonElemental.asset`의 Monsters | 모든 층이 기본 동굴 하나를 쓴다. 특정 종족을 더 자주 나오게 하려면 Monsters 목록에 여러 번 넣는다. |
| 방 구성과 정예 | `Resources/Difficulty.asset`의 Enemy Counts, Ranged Limit, Elite Attack/Experience/Gold | 일반·엘리트 방의 크기별 몬스터 수(88~92% 4~6, 93~96% 5~7, 97~100% 6~8, 101~104% 7~9마리), 한 방의 원거리 비율(0.34, 최소 1마리)과, 전용 정예 데이터가 없는 몬스터를 정예로 올릴 때의 공격력 배율과 보상이다. |
| 등급별 상자 외형 | `Resources/RunEconomy.asset`의 Chest Sprite, Elite Chest, Mini Boss Chest, Boss Chest | 나무, 은, 보라색 마법, 금 장식. 비워 두면 기본 상자를 쓴다. |
| 공격 거리 배율 | `Resources/CombatRules.asset`의 Reach Scale | 0.7. 화면에 맞춰 스킬, 무기, 몬스터 공격의 모든 거리에 곱한다. 각 에셋에는 기준 거리를 적는다(스킬 설명의 "3칸"도 기준 거리). |
| 몬스터 공격 범위와 선딜레이 | `Resources/Difficulty.asset`의 Attack Range Scale, Windup Speed Scale | 둘 다 1.2. 범위는 판정, 예고, 돌진 거리, 장판에 함께 곱하고, 선딜레이는 준비 시간(연속 공격 사이 포함)을 1.2로 나눈다. 공격 동작, 후딜, 재사용 대기시간은 그대로다. |
| 전사 무기 | `ScriptableObjects/Weapons/{IronSword,ShieldSword,Greatsword}.asset` | Attack Scale, Attack Speed Scale, Defense Scale은 철검 1/1/1, 방패검 0.75/1/1.2, 대검 1.5/0.65/1이다. 성장, 유물, 시너지, 축복을 합산한 값에 마지막으로 곱한다. 기본 공격은 Range와 Angle이 철검 2.4·120도, 방패검 2.04·100도, 대검 3.12·170도이고 동작 시간은 Windup, Swing, Recovery다. 범위와 동작 수치는 임시값이다. |
| 신속, 보호막 | `ScriptableObjects/Weapons/{Swiftness,Barrier}.asset` | 신속은 Attack Speed Bonus 0.3, 지속 6초, 재사용 12초. 보호막은 Damage Taken Scale 0.7, 지속 4초, 재사용 10초. |
| 회전베기 | `ScriptableObjects/Weapons/Whirlwind.asset` | 지속 3초, 재사용 8초, Tick Interval 0.5(같은 적이 다시 맞는 간격), Radius 2.9, Attack Coefficient 0.6(한 번에 공격력의 60%). 간격, 반경, 피해는 임시값이다. 회전 속도는 WeaponController의 Spin Speed다. 수치를 바꾸면 Description의 설명도 함께 고친다. |
| 동굴 지형 | `Resources/Themes/NonElemental.asset`의 Terrain | 굴곡 수, 거칠기, 곁굴, 장식 밀도와 종류, 강조색. 장식에는 충돌이 없으며 이동을 막는 바위와 기둥은 생성하지 않는다. Floor Tile, Wall Tile, Decoration에 스프라이트를 넣으면 코드로 그린 그래픽 대신 사용한다. |
| 몬스터 공격 | `ScriptableObjects/Enemies/*.asset`, `ScriptableObjects/Labyrinths/{Scout,Elite,MiniBoss,Boss}.asset`의 공격 동작 | Motion, Weapon, Projectile, 자세 그림, Attack Angle, Shot Width, Strike Seconds, Hit Point, Attack Cooldown. 사거리, 준비, 후딜은 기존 값을 쓴다. 예고 범위와 판정 범위는 같은 값이다. 방향은 준비 동작의 60%에서 고정된다. |
| 중간보스 고유 공격 | `MiniBoss.asset`의 Specials | 회전 베기(원형 2.4, 피해 1.2배, 대기 6초), 돌진 찌르기(직선 4.5 × 1.3, 피해 1.3배, 대기 5초). 수치는 임시값이다. |
| 유물 | `ScriptableObjects/Relics/*.asset`, 보상 풀은 `TestRelicPool.asset` | 새 유물은 에셋을 만들고 보상 풀과 Town 씬의 TownController Relics에 등록한다. 스페셜 등급은 Event, RelicExchange, ImpMerchant 경로에서만 획득할 수 있다. |
| 펫 | `ScriptableObjects/Pets/*.asset`, 등록은 `ScriptableObjects/TestGrowth.asset`의 Pets | 속성마다 한 마리, 10종. Unlock Price가 0이면 처음부터 데려갈 수 있다. 공격력 계수(0.5), 간격(1초), 사거리(6), 상태이상 확률(1)은 임시값이다. |
| 환경 장판 | `Resources/Difficulty.asset`의 Environment Hazards | 꺼져 있으면 생성하지 않는다. 코드와 데이터는 보존했다. |

## 단계별 변경과 Inspector 설정

경로는 `Assets/_Game` 기준이다. 현재 마을 씬과 전사는 별도 수동 연결 없이 사용할 수 있다.

| 단계 | 주요 파일 | 적용 내용과 설정 |
|---|---|---|
| 1. 기존 구성 | `Scenes/Town.unity`, `Prefabs/Player.prefab`, `Scripts/Progression/Campaign.cs` | 기존 플레이어, 방 생성, 전투와 장비 시스템을 이어 쓴다. 마을에는 F키 시설 7개가 있다. |
| 2. 저장과 재화 | `JourneyRecords.cs`, `LocalProgressStore.cs`, `Campaign.cs` | 기존 버전과 백업을 유지하고 빈 필드를 보완한다. 캐릭터·무기·스킨·패스 ID와 기존 패시브 ID를 재사용한다. ID 변경 시 별도 저장 이전이 필요하다. |
| 3. 공통 UI | `TownController.cs`, `TownView.cs`, `ProgressView.cs` | 시설마다 TownFacility의 Radius와 Interaction Offset으로 접근 범위를 설정한다. On Map을 끈 항목은 광장 하위 메뉴로 유지한다. |
| 4. 미궁 정산 | `DungeonDifficultyData.cs`, `LabyrinthManager.cs`, `RoomController.cs`, `ExpeditionRewards.cs` | `Resources/Difficulty.asset`의 Ranks, Floor Payout, Kill Payout, Payout Growth, Awakening Payout을 사용한다. 처치 순서는 일반, 엘리트, 중간 보스, 층 보스, 최종 보스다. |
| 5. 장비와 의상 | `WeaponData.cs`, `WeaponController.cs`, `SkillController.cs`, `LabyrinthPanel.cs`, `LabyrinthHudView.cs` | 무기마다 Unique Ability에 고유 스킬이 하나씩 연결되어 있다. ClassData의 Exclusive Weapons 첫 번째가 기본 무기이며, 저장된 무기 ID가 목록에 없으면 그 무기로 바꾸고 바로 저장한다. 새 무기에는 별도의 CommonSkillData를 만들어 연결하고 아이콘, 설명, 효과, Is Cooldown Defined와 양수 Cooldown Seconds를 설정한다. 고유 스킬은 공용 SkillPool에 등록하지 않는다. 재사용 대기시간은 무기마다 따로 흐른다. 의상 목록은 ClassData의 Skins를 사용한다. |
| 6. 도서관 | `TownLibrary.cs`, `ObjectiveData.cs`, `RunEconomy.cs` | TownController의 Skills, Relics, Monsters, Synergies가 도감 원본이다. 업적은 TestGrowth의 Objectives에 고유 ID와 Achievement 주기, 목표, 요구량, 다이아를 입력한다. 미확정 업적을 추가하지 않았다. |
| 7. 길드 | `GuildProgress.cs`, `GrowthData.cs`, `ProgressView.cs` | `ScriptableObjects/TestGrowth.asset`의 Guild는 일일, 주간, 월간 순이다. 각 Targets는 로그인, 일반, 엘리트, 보스, 정복 순이고 Rewards는 20점 간격 5단계다. 보스는 중간·층·최종을 모두 포함한다. |
| 8. 모의 상점 | `MockPurchaseService.cs`, `ProgressView.cs` | TestGrowth의 Diamond Prices와 Moon Prices는 독립 상품이다. 전사만 등록돼 있다. 새 직업은 실제 ClassData와 유효한 전용 무기, 성장표를 연결하고 Unlock Price를 2,000으로 설정한다. 모의 구매는 에디터와 개발 빌드에서만 가능하다. |
| 9. 패스 | `PassData.cs`, `PassProgress.cs`, `ScriptableObjects/TestPass.asset` | Targets와 Experience는 일반, 엘리트, 보스, 상자, 스킬, 유물, 정복 순이다. Levels의 Free와 Premium을 편집하고 컨텍스트 메뉴 ‘패스 보상 합계 검사’를 실행한다. 세부 지급표가 비어 있는 동안 검사가 불일치하는 것이 예상 결과다. |
| 10. 영구 성장 | `CharacterStats.cs`, `RelicData.cs`, `RelicInstance.cs`, `DamageCalculator.cs`, `TestGrowth.asset` | Levels는 29회 비용이다. 구간별 총액에 맞춰 기존 비용 곡선을 비례 조정한 임시값이다. 확정 후 Provisional Costs를 해제한다. 패시브 Ranks의 Total Bonus는 해당 등급까지의 누적치로 0.04는 4%다. |
| 11. 검증 | `Tests/Editor/TownChecks.cs`, `JourneyChecks.cs`, `ExpansionChecks.cs`, `EconomyChecks.cs` | 별도 프로젝트 복사본에서 배치 모드로 실행한다. 테스트는 임시 저장 프로필을 쓰고 실제 사용자 저장 파일을 열지 않는다. |

## 정산과 미확정 사항

- 층 클리어는 해당 층 5번째 스테이지 수호자 또는 출구에서 한 번만 집계한다. 처치 보상은 초기 편성의 적마다 한 번만 집계한다. 사망과 귀환을 포함해 종료 시 층 보상과 처치 보상을 합산한 뒤 난이도 배율을 적용한다. 기존 정산의 `Math.Round` 방식으로 마지막에 한 번 반올림한다.
- 길드 기간은 기기 UTC 기준 한국 시간 오전 6시에 바뀐다. 주간은 월요일, 월간은 1일이다. 접속하지 않은 동안 지난 기간의 완료 보상은 다음 접속 때 정산한다. 서버 시각 검증은 없다.
- 패스는 50레벨 × 1,000 XP다. 무료 목표는 다이아 500, 마석 10,000, 각성석 100,000과 레어 선택권 1장이다. 프리미엄 추가 목표는 다이아 2,000, 마석 50,000, 각성석 300,000과 전용 스킨 1개다. 기존 50레벨 선택권과 스킨은 유지하며 미배정 재화는 지급하지 않는다. 3개월은 출시 목표 간격이며 만료 기한이 아니다.
- 피해는 `DamageCalculator` 한 곳에서 `(기본 피해 + 공격력 보너스) × 스킬 × 근접 × 원거리 × 평타 × 바람 × 유물 태그 × 치명타 × 방어력 × (1 + 빛 + 저주) × 그 밖의 받는 피해` 순서로 계산한다. 같은 종류끼리만 더하고 종류끼리는 곱한다. 정수 변환은 `Resources/CombatRules`의 Rounding으로 마지막에 한 번 하며, 플레이어가 받는 피해는 기본적으로 소수점을 유지한다.

## 전투 표시와 획득 흐름

- **층별 테마**: 층을 시작할 때마다 `ThemeHall`이 석조 선택 방을 만들고, 문을 고른 뒤에만 던전을 생성한다. 층마다 나오는 문은 `Resources/Themes/FloorThemes.asset`의 Floors에서 정한다(층마다 최대 3개, 비어 있으면 기본 동굴). 새 테마는 Create → Dark Fantasy → Cave theme로 `Resources/Themes`에 만들어 해당 층에 넣는다. Monsters에는 기본 몬스터만, Mini Bosses와 Bosses에는 3·5스테이지 보스를 넣고, Door Color와 Symbol로 문을 구분한다. 보스를 비워 두면 미궁 데이터의 보스가 나온다. 5-5의 최종 보스는 항상 Difficulty의 Final Boss다. 테마 몬스터 비율은 Difficulty의 Theme Chance(0.7), 변이 비율은 Variant Chance(0.3)다. 주요 몬스터가 정해진 테마에서는 비율을 지키기 위해 고블린 무리 방이 나오지 않는다.
- **이어하기**: 선택 방이나 스테이지에 들어선 순간을 `RunCheckpoint`가 진행 기록의 `run`에 저장한다. 층, 스테이지, 시드, 층별 테마, 선택 방 여부, 아이템, 골드, 미궁 레벨, 체력, 정산 기록이 들어간다. 스테이지 도중에 끄면 그 스테이지의 처음부터 이어진다. 사망, 귀환, 정복으로 끝나거나 새로 시작하면 지운다.
- **조작키**: F는 모든 상호작용, E는 인벤토리 열기·닫기다. 요소 시험 씬의 상태 적용 키는 E와 겹치지 않게 V로 옮겼다.
- **차단벽**: 문의 그림과 충돌체는 `RoomDoor.Set`에서 같은 값으로 켜고 끈다. 그림의 Order in Layer는 2이며 암벽 그림(-3)보다 항상 커야 한다.
- **스킬 그림**: 던전에 나오는 그림은 `Art/SkillFx/`(PPU 14)에 있고, 아이콘은 `Art/`의 원본을 쓴다. PPU 14에 거리 배율 0.7을 곱하면 그림 한 칸이 화면 2픽셀이 된다.
- **몬스터 그림**: `EnemyData`의 Icon, Sprite, Windup Pose, Strike Pose와 Body Radius(충돌 반지름)를 함께 맞춘다. 최종 보스는 `Labyrinths/FinalBoss.asset`이며 수치는 보스와 같다. 현재 그림은 프로젝트용으로 새로 그린 도트이고 걷기 프레임은 없다.
- **몬스터 등급**: `EnemyData`의 Grade가 By Rank이면 Rank를 따르고, 방 종류가 중간 보스·보스·최종 보스이면 생성할 때 그 등급을 쓴다. 그림이 일반 몬스터보다 크게 그려졌다면 Base Scale에 (일반 평균 높이 1.31 ÷ 그림 높이)를 넣는다. 크기는 매번 원본 값에서 계산하므로 누적되지 않는다. 각성 보스의 바닥 패턴은 지점을 노리는 공격이라 크기의 영향을 받지 않는다.
- **몬스터 변이**: 등장 순서는 종족 → 허용된 변이 종류 → 기본형 또는 변이 → 등급이다. 새 변이는 `ScriptableObjects/Monsters`에 EnemyData를 만들고 종족 데이터의 Variants에 넣으면 코드 수정 없이 등장한다. 새 종족은 종족 데이터를 만들어 Difficulty의 Races에 넣고, 기본 몬스터를 기본 동굴의 Monsters에 넣는다. 속성은 Attack Tags의 Element Tags 하나로만 정하며, 종족에 허용되지 않은 종류는 등록해도 나오지 않고 콘솔에 경고가 뜬다. 독은 Nature 속성을 쓴다. 몬스터가 거는 상태이상은 Status, 장판은 Specials의 Pool, 빙결 같은 추가 효과는 Inflict에서 정한다. 도감에 보이려면 Town 씬의 Monsters 목록에도 넣는다.
- **고블린 직업**: 데이터는 `ScriptableObjects/Goblins/*.asset`이다. 직업마다 정예 데이터가 따로 있으므로 능력치나 패턴을 고칠 때 둘 다 고친다. 이동 방식은 Tactic, 기본 공격을 고를 비중은 Basic Weight, 패턴은 Specials에서 정한다. Specials의 Count는 연타 수, Spread와 Fan은 갈래 수와 각도, Step은 돌진·순간이동·방어, Cue는 사용 조건이다. 방패는 Guard Arc, 광폭화는 Rage Below로 조정한다. 정예 체력은 일반과 같은 기본값에 배율 5가 한 번만 곱해진다.
- **공격 예고**: 모든 등급이 `EnemyAttackView`의 같은 빨간색을 쓴다. 준비 중에는 반투명, 타격 직전에는 선명하며 판정이 끝나면 사라진다.
- **공격 소유자**: `DamageInfo.Attacker`가 소유자다. `Health.TakeDamage`는 자신이 소유한 공격과 같은 진영의 공격을 거부한다. 상태이상과 연쇄 피해는 처음 공격한 쪽을 물려받는다.
- **레벨업과 상자 보상**: 빈 장착 칸이 있으면 보상 창에서 고른 즉시 장착하고, 장착 칸이 모두 찼으면 빈 보관 칸에 넣는다. 두 경우 모두 소지품은 열지 않는다. 장착 15칸과 보관 10칸이 모두 찼을 때만 소지품이 열리고 보상이 왼쪽 ‘획득 대기’ 목록에 놓인다. 레벨업은 고른 스킬 하나, 상자는 유물 전체가 한 번에 나온다. 줄을 누르면 상세 창이 열린다. 줄을 기존 아이템 위에 놓으면 확인 후 교체하고, 빈 칸에 놓으면 바로 넣으며, 휴지통에 놓으면 확인 후 그 보상만 포기한다. 다른 곳에 놓으면 그대로 남고, Esc는 보상 창으로 돌아간다. 수령 버튼은 빈 칸이 있으면 바로 넣고, 없으면 바꿀 칸을 누르게 한다. 상자는 유물마다 빈 칸을 새로 확인한다. 처리는 `RewardController`의 Take, GiveUp에서만 하고, 화면은 `InventoryRewards`가 맡는다.
- **투사체 스킬의 거리와 관통**: `CommonSkillData`의 Travel Range, Pierce Count, Pierce Multipliers로 정한다. Pierce Count는 첫 적중 뒤에 더 맞힐 수 있는 수(-1은 제한 없음)이고, Pierce Multipliers는 두 번째 적부터의 피해 배율이다. 관통화살은 확정된 두 번째 적(1.5배)까지만 맞히도록 1로 두었으며, 상한과 세 번째 이후 배율은 미정이다. 한 투사체와 함께 발사한 묶음은 같은 적에게 피해를 두 번 주지 않지만, 충돌은 투사체마다 따로 판정해 이미 맞은 적에게도 막힌다.
- **같은 스킬의 연속 발동**: 같은 스킬을 여러 개 장착하면 `SkillController`의 Repeat Delay(0.1초) 간격으로 하나씩 발동한다. 쿨타임은 각자 발동한 순간부터 세며, 다른 스킬끼리는 기다리지 않는다.
- **지속 범위와 낙하 스킬**: `CommonSkillData`의 Follow Owner는 지속 범위가 시전자를 따라다니게 하고, Auto Aim을 켜면 지속하는 동안 Radius 안의 가장 가까운 적을 겨눈다(화염 브래스). 대상이 쓰러지거나 벗어나면 다시 찾고, 겨눌 적이 없으면 그 타격은 피해 없이 지나간다. Impact Delay는 Area의 피해를 늦추며 위치는 발동할 때 고정된다(메테오). 끝난 이펙트는 `SkillInstance`가 보관했다가 다시 쓰고, 장착을 해제하면 지운다. Owner State 스킬은 다시 쓰지 않는다.
- **스킬의 상태이상 확률**: 태그의 속성 상태이상은 타격과 적마다 따로 판정하며, 확률은 상태이상 데이터의 Chance × 스킬의 Status Chance다. 불 스킬과 물 스킬 6종은 0.2, 이전 속성 스킬은 1이다. 피해, 지속시간, 중첩은 상태이상 데이터와 시너지만 정한다.
- **시너지 단계**: `ScriptableObjects/Synergies`의 에셋 14개가 0~5단계 값을 모두 갖는다. N단계는 태그 2N개다. 속성은 0단계부터, 공격 유형은 1단계부터 효과가 있다. 표의 배율은 증가량으로 적는다(500%는 4). 불·물·얼음·번개·자연의 단계는 상태이상의 피해가 아니라 최대 중첩만 올린다. 가방에는 1단계 이상인 시너지만 보이고, 누르면 오른쪽 아래에 현재 단계의 효과가 나온다. 0단계 효과는 보이지 않아도 적용된다. 태그 없이 단계를 올리는 효과는 유물 에셋의 Synergy Tiers(고른 시너지)나 All Synergy Tiers(모든 시너지)로 올린다. 전설 유물 ‘혼돈의 룬’(`HeartOfRelics.asset`)이 모든 시너지를 1단계 올린다. 레어 유물 ‘○○의 룬’ 14종(`Rune*.asset`)은 각자 한 시너지를 1단계 올린다. 태그 수는 그대로 두고 장착 중에만 단계를 더하며 5단계를 넘지 않는다.
- **상태이상 피해**: 중첩당 피해는 `ScriptableObjects/StatusEffects`의 고정값(다섯 가지 모두 100)이고 단계 배율은 없다. 최대 중첩은 `Resources/CombatRules`의 Stack Caps(0~5단계: 50, 200, 400, 600, 800, 1000)를 다섯 상태이상이 함께 쓴다. 상태이상 에셋의 Shared Cap을 끄면 그 에셋의 Max Stacks를 쓴다. 화상과 중독은 First Tick 뒤부터 Interval마다 중첩의 Consume Rate만큼 태운 중첩으로 피해를 준다. 수압은 첫 중첩 5초 뒤, 빙결은 풀릴 때, 감전은 일반 공격에 맞을 때 모든 중첩을 소모해 터진다. 감전 연쇄는 폭발과 따로 Chain Amount(고정)와 Chain Share(폭발 피해의 비율)로 정한다. 빛, 바람, 무속성 같은 일반 보너스는 각 에셋의 Bonuses에서 고른 것만 받으며 기본은 저주와 유물이다. 단계는 처음 걸린 순간의 값으로 고정되고, Synergy Controller의 Live Statuses를 켜면 실시간으로 바뀐다. 몬스터와 장판이 거는 값은 `Resources/ElementEffects`의 Foe Effects에 따로 있다. 10·30·60초 평균 DPS는 메뉴 `Tools > Dark Fantasy > Measure Status DPS`로 잰다.
- **펫**: 마을의 펫 버튼이나 미궁 입구에서 한 마리를 고르며, 고른 펫은 진행 기록(`petId`)에 저장된다. `SkillController.Pet`이 플레이어에 `PetController`를 처음 쓸 때 붙인다. 핵심 컴포넌트가 씬에서 붙으므로 Player 프리팹에는 넣지 않는다. 펫의 태그는 장비처럼 시너지에 더해지고, 펫의 피해는 플레이어를 소유자로 하여 같은 피해 공식을 거친다. 일반 공격이나 스킬로 치지 않으므로 감전을 터뜨리지 않고, 무속성 시너지(평타 피해)와 일반 공격·스킬 적중 유물의 영향을 받지 않는다.
- **피해 숫자와 상태이상 아이콘**: 숫자의 색, 크기, 시간, 간격은 `Resources/DamageNumbers`, 아이콘과 색은 각 상태이상 에셋의 Icon과 Color에서 바꾼다. 숫자는 `DamageNumberPool`이 재사용하고, 아이콘 줄(`Prefabs/StatusIconBar`)은 `EnemyBase`의 HealthAnchor 아래에 있어 머리를 따라다닌다. 플레이어의 피해 표시는 그대로다.
- **보스 규칙**: 등급이 Boss인 몬스터(중간·보스·최종)는 일반 공격이나 몸싸움에 밀려나지 않고(`EnemyData.Unmovable`, 몸 무게는 `EnemyController.BossMass`), 빙결로 멈추지 않는다. 중첩과 폭발 피해는 받으며, 빙결 에셋의 Affects Boss를 끄면 피해도 받지 않는다.
- **봉인된 늑대(시련의 미궁 1-5)**: 기본 스탯과 공격(돌진, 2연 할퀴기, 점프 내려찍기, 사슬의 균열)은 `Monsters/Fenrir.asset`의 스탯 칸과 Specials에서, 체력 70·50·30% 조건과 파편·털색·눈빛·암전은 `Monsters/FenrirPhases.asset`에서 조정한다. Specials의 Exact를 켠 공격은 몸집 배율과 관계없이 적힌 칸 수를 그대로 쓴다. 그림은 `Art/Monsters/SealedWolf/`에 있고(대기 4장, 이동 6장, 공격과 포효 15장) `Monsters/SealedWolfMotion.asset`이 공격 이름마다 쓸 장면을 정한다. 몸 그림마다 같은 크기의 털·눈·사슬 그림이 있으며 FenrirPhases의 Layers에서 Body로 짝을 짓는다. 암전 중에는 눈 그림만 어둠 위에 그려 보스의 위치를 알린다.
- **슬라임 킹(점액 동굴 1-5)**: 공격 5종(몸통 박치기, 점액 세례, 점액 폭발, 왕의 도약, 점액비)은 `Monsters/SlimeKing.asset`의 Specials에서, 체력 70%의 분열과 40%의 분노, 연출은 `Monsters/SlimeKingPhases.asset`에서 조정한다. 부하는 같은 스테이지의 일반 슬라임과 능력치가 같고, 보상과 남은 수에 들어가지 않으며, 왕이 쓰러지면 함께 사라진다. 장판의 색은 공격마다 Pool Color로 바꾼다.
- **고블린 주술사(고블린 부락 1-3)와 고블린 로드(1-5)**: 공격 5종은 `Monsters/GoblinShaman.asset`, `Monsters/GoblinLord.asset`의 Specials에서, 부하 소집과 분노는 `GoblinShamanPhases.asset`, `GoblinLordPhases.asset`에서 조정한다. 둘 다 `GoblinBoss`를 쓰며 Sacrifice가 0보다 크면 분노가 ‘피의 의식’이 되어 살아 있는 부하를 제물로 바치고 회복한다. 여러 지점에 던지는 공격은 첫 소집 뒤부터 쓴다.
- **몬스터 프레임 애니메이션**: `EnemyData`의 Frames에 `EnemyMotionData`를 넣으면 대기, 이동, 공격별 그림으로 움직인다. 공격은 Specials의 Title과 같은 이름의 Clip을 쓰고, 준비·타격·마무리가 실제 공격 시간에 맞춰 넘어간다. 비워 둔 몬스터는 기존 방식 그대로다.
- **플레이어가 보는 방향**: 몸은 이동하는 쪽을 보고, 공격할 때와 끝난 뒤 0.25초만 공격한 쪽(마우스)을 본다. `PlayerAim.Direction`은 마우스 조준, `PlayerAim.Facing`은 몸의 방향이다. 옆이나 뒤를 노리는 암살자는 Facing을 따른다.
- **전사 모션**: `ScriptableObjects/Classes/WarriorMotion.asset`(HeroMotionData)에 이동 6장, 대시 1장, 공격 3동작(준비·타격·마무리, 각각 정지 1장과 이동 6장)이 있고 `HeroMotion`이 그림만 바꾼다. 걸음은 실제로 움직인 거리(Stride)로, 공격은 `WeaponController`의 진행도로 넘어가므로 이동·공격 속도와 저절로 맞는다. 그림은 43×42칸 도안을 두 배로 저장한 86×84픽셀(PPU 52)이며 키는 약 27칸(화면 54픽셀)이다. 참격은 `AttackPreview`가 같은 칸 크기의 초승달로 그린다. `Art/Hero/`의 폴더 하나가 외형 하나다(Warrior 기본, Ash 잿빛 전사, Bronze 청동 수호자, Amethyst 자수정 기사, Gold 황금 파수꾼, Night 밤의 방랑자). 스킨은 저마다 SkinData의 Sprite와 Motion(`WarriorMotion*.asset`)을 가지며, Motion이 있으면 등급 색을 덧칠하지 않는다. 다른 그림의 스킨은 SkinData의 Motion을 채우기 전까지 한 장으로 움직인다. 모든 그림은 서 있는 그림과 발밑 위치가 같아야 한다.
- **몬스터 그림**: `Art/Monsters/`(몸)와 `Art/Arms/`(무기·투사체)에 있다. 화면에서 픽셀 한 칸이 전사와 같도록 PPU를 26×VisualScale(Body Scale 포함)로 맞춘다. 그림 한 칸이 화면 2픽셀이다. 배율이 1보다 큰 몬스터의 무기는 이름 끝에 배율이 붙은 전용 그림(예: `GobSwordx220`)을 쓴다. `Difficulty.asset`의 등급 배율, Body Scale이나 몬스터의 Base Scale을 바꾸면 그림의 PPU도 같이 바꿔야 한다.
- **화면 해상도**: 세계는 세로 360픽셀(16:9에서 640×360)로 그린 뒤 창 크기로 확대한다. 원화 1픽셀이 화면 1픽셀이 되도록 카메라 Size는 약 3.46(보이는 범위 약 12.3×6.9칸, 1칸 52픽셀)으로 고정하며, 값은 `Scripts/Core/PixelScreen.cs` 한 곳에 있다. 축소와 점 확대도 이 파일이 맡고(URP 설정 에셋은 그대로), 글자가 있는 화면 UI는 창 해상도 그대로 그린다. 세로가 360의 배수인 창(1080p는 3배)에서 픽셀 크기가 고르다.
- **전용 보스 추가**: `BossPhases`를 상속해 쓸 공격과 체력 패턴을 정하고, `EnemyController.ApplyData`에서 데이터가 있을 때 붙인다. 이 컴포넌트가 있으면 기본 공격 없이 Specials만 쓴다.
- **파동, 물줄기, 폭발**: Wave Speed가 0보다 크면 Area가 중심에서 그 속도로 퍼지며 닿은 적을 한 번씩 때린다(물의 파동). Beam Width가 0보다 크면 범위가 부채꼴 대신 Radius 길이의 줄기가 된다(물대포). Blast Radius가 0보다 크면 투사체가 적에게 부딪힌 자리에서 터져 Blast Damage를 따로 준다(물폭탄). 벽이나 사거리 끝에서는 터지지 않고 사라진다. 물의 파동 속도(7), 물대포 길이(8)와 폭(1), 물폭탄 속도(8)는 미정이라 임시값이다.
- **무기 고유 스킬**: 세 스킬은 Execution이 Owner State다. 휘두르기 없이 바로 시작하고, `SkillEffect`가 지속시간 동안 시전자에게 효과를 걸었다가 시간 종료, 무기 교체, 사망 때 되돌린다. 다시 쓰면 겹치지 않고 지속시간만 새로 시작한다. 신속의 30%는 유물과 시너지의 공격 속도 증가와 더해진다. 보호막은 방어력과 다른 피해 감소를 계산한 최종 피해에 한 번 곱하며, 상태이상과 환경 피해에도 적용된다. 회전하는 동안에는 기본 공격 대신 회전 판정만 나간다. 이펙트는 `Prefabs/WeaponSkill.prefab`의 WeaponSkillVisual이 그린다.
- **상자 개별 수령**: 상자 창에서 유물마다 수령하거나 전부 수령한다. 하나를 받아도 창은 열려 있고, 모두 받거나 포기하면 상자가 끝난다. 상태는 `RewardOffer`의 Sold(처리됨)와 Waived(그중 포기)에 있어 창을 닫아도 남는다. 리롤은 처리하지 않은 자리만 바꾸며, 받거나 버린 유물은 그 상자에 다시 나오지 않는다.
- **슬롯 수**: `EquipmentRules`에서 장착 15칸, 보관 10칸으로 정한다. 가방은 한 줄에 5칸씩 그린다.
- **유물 상세 창**: 슬롯을 누르면 오른쪽에 열린다. 수치 줄은 `RelicEffect` 값에서 만든다. `StatKind`를 추가하면 `InventoryList`의 StatName에도 이름을 넣는다.
- **최대 체력 유물**: 장착하면 늘어난 만큼 현재 체력도 오르고, 해제하면 현재 체력이 최대 체력을 넘지 않게 줄어든다. 같은 유물을 보관함에 넣었다 빼도 추가로 회복되지 않는다.
- **임프 상인 구출**: 엘리트 방을 클리어하면 5% 확률로 우리에 갇힌 임프 상인이 나타난다. E로 풀어 주면 스페셜 유물을 최대 6개까지 1,000골드에 판다. 이미 가진 유물은 빼고 등록된 스페셜 유물만 팔며 리롤은 없다. 확률과 수, 그림은 `Resources/RunEconomy.asset`의 Imp Chance, Imp Stock, Imp Sprite, Imp Cage에서 정한다.
- **상점과 이벤트의 획득·교체**: 빈 장착 칸이 있으면 바로 장착하고, 없으면 빈 보관 칸에 넣는다. 25칸이 모두 찼으면 소지품이 자동으로 열리고 기존 아이템과 바꾼다. 취소하면 획득하지 않는다. 이벤트 보상은 `InventoryDebugPanel.Acquire(item, source, done)`으로 연결한다.

## 몬스터 소환 연출

- 생성기(`EnemySpawner`)가 몬스터를 만들면 `EnemyController.Summon`이 소환 상태를 시작한다. 소환 중에는 AI, 물리(이동과 충돌), 피격, 상태이상이 모두 멈추고 끝나는 순간 함께 풀린다.
- 소환 중인 몬스터도 생존 목록에 바로 들어가므로 남은 몬스터 수에 포함되고, 모두 처치해야 방이 열린다. 게임이 멈추면 소환도 멈춘다.
- 소환진이 나타나 밝아지고, 연기가 오르고, 몬스터가 서서히 나타나고, 소환진과 연기가 사라진 뒤 행동이 시작된다. 이 과정 전체가 등급별 소환 시간 안에 끝난다.
- 소환 시간(일반 0.5초, 정예 1초, 중간보스 1.5초, 보스와 최종보스 2초), 소환진 크기와 색, 빛, 연기, 기둥, 충격파는 `Resources/Summon.asset`에서 조정한다.
- 속성 몬스터는 안쪽 문양이 속성 색을 띤다. 일반 등급은 바깥 원도 속성 색이고, 정예 이상은 바깥 원이 등급 색을 유지한다.
- `SummonPool`이 연출을 재사용한다. 미궁에서는 `LabyrinthManager`에 하나만 둔다.

## Unity 검증 결과

Unity 6000.7.1f1에서 프로젝트 복사본과 임시 저장 프로필을 사용해 `DarkFantasy.Tests.TownChecks.Start`와 `DarkFantasy.Tests.WorldChecks.Start`를 배치 모드로 실행했다. 마지막 로그는 각각 `TOWN TEST PASS`, `WORLD TEST PASS`였다. WorldChecks는 `-worldPart 0`부터 `30`까지 나누어 동시에 실행할 수 있다.

| 영역 | 자동 검증으로 확인한 내용 |
| --- | --- |
| 마을과 UI | 캐릭터 그림 64×64픽셀, Point 필터, 피해 없는 공격과 무기 스킬, 충돌체 153개가 있는 맵에서 출입·귀환 경로, 길드 충돌과 앞뒤 정렬, 시설 7곳의 근접 안내와 F 입력, HUD 버튼 5개 |
| 카메라 | 이동 입력 후 추적, 16대9·4대3·21대9·9대16 화면에서 마을 경계 |
| 미궁과 정산 | 미궁 진입, 재등장 적 중복 집계 방지, 중도 귀환 110, 사망 300, 시련 5층 완료 17,856, 각성 5배 적용 13,250, 난이도 5종 정산과 기록 |
| 무기·도감·스킨 | 대장간 진입, 도감 5개 탭, 스킬과 유물 획득, 도감 보상 상한 이후 집계, 스킨 4개 등급과 패스 전용 잠금 |
| 길드·상점·패스 | 한국 시간 오전 6시 기간 전환, 수령 중복 방지, 모의 상품, 패스 과제 7종, 보스 3종 집계, 미배정 재화 보류, 프리미엄 소급 수령 |
| 성장과 저장 | 5레벨 단위 비용 구간과 30레벨, 패시브 6종과 피해 계산, 구버전 기본값, 저장 후 재로드 |
| 기존 회귀 검사 | 능력치 조합 200개, 그래프 1,000개, 동굴 200개, 저장 복구와 경제 분포 검사 통과 |

| 확대 지형 (WorldChecks) | 동굴 1,980개의 연결·폐쇄·시드 재현, 200개 스테이지의 전체 도달, 키보드만으로 한 스테이지의 모든 방 이동, 문 잠금과 개방, 대시 266회의 벽 통과 여부, 몬스터 28마리의 접근, 상자 위치 135곳 |
| 가방과 레벨업 (WorldChecks) | 마우스 클릭·끌기, ESC·V·버리기 키, 장착 15칸과 보관 10칸 배치, 레벨업 선택지 |
| 상자 개별 수령과 대기 목록 (WorldChecks) | 유물별 수령과 연속 클릭, 다시 열기, 남은 자리만 리롤, 전부 수령, 가득 찬 가방에서 1~6개 동시 표시와 스크롤, 상세 창, 교체·취소·포기, 끄는 중 키 입력, 일시정지와 재개 |
| 유물 상세 창과 이동 (WorldChecks) | 유물 24종의 상세 창 내용과 닫기, 슬롯·휴지통·상세 창이 겹치지 않는 배치, 무작위 이동 25회의 복제·유실 없음 |
| 보상 끌어 놓기 (WorldChecks) | 레벨업과 상자 4종에서 빈 칸이 있으면 가방 없이 장착 또는 보관, 25칸이 가득 찼을 때만 가방 열기와 획득 대기, 유물마다 빈 칸 재확인, 교체 확인과 취소, 보관, 포기, 잘못된 위치와 끄는 중 키 입력, 버린 보상의 재획득 차단, 중복 유물 거부, 연속 레벨업, 시너지와 최대 체력 즉시 반영, 일시정지 유지와 재개 |
| 전투와 지도 (WorldChecks) | 등급별 체력 배율과 공격력·방어력·이동 속도 유지, 상자 4종, 고유 스킬 시전과 재사용 대기, 무기 교체, 지도 이동의 허용·거부 조건과 도착 위치, 평균 통로 길이 7.9유닛(최대 14) |
| 몬스터 공격 (WorldChecks) | 몬스터 13종의 접촉 피해 없음, 타격 시점 1회 판정, 공격 중 이동 없음, 쿨타임, 범위 밖과 등 뒤 회피, 사망과 빙결 시 취소, 중간보스 공격 3종, 각성 보스 패턴 3종 |
| 장애물 (WorldChecks) | 생성 지형 1,980개와 실제 방 134곳에 암벽과 문 외의 이동 차단 물체 없음 |
| 신규 유물 (WorldChecks) | 20종의 ID, 등급, 아이콘, 획득 경로, 등급 확률, 장착·보관·해제 효과, 기존 유물과의 중첩, 클릭 정보 |
| 보스 포털 (WorldChecks) | 중간·층·최종 보스에서 상자 없음, 미수령, 가방 가득 참 상태의 진행 |
| 차단벽 (WorldChecks) | 전투방 57곳, 상하좌우 105개를 카메라로 그려 표시 여부와 충돌 범위 일치, 전투 후 개방 |
| 몬스터 그림과 예고 (WorldChecks) | 13종의 그림·자세·충돌 크기, 예고 색과 제거 시점, 큰 몬스터의 길찾기 24회 |
| 몬스터 등급별 크기 (WorldChecks) | 13종의 배율(1·2·2.5·3·3), 5회 재적용과 공격 후에도 크기 유지, 원본 데이터와 속도 유지, 생성 53마리의 등급·벽·겹침, 큰 몬스터 추적 20회 |
| 몬스터 변이 (WorldChecks) | 종족 8종의 허용 변이와 참조, 잘못 등록한 변이의 차단, 종족 8종 × 2만 회 확률, 실제 방 88곳의 체력·크기·공격력 1회 적용과 보상, 신규 31종의 전체 패턴과 붉은 예고, 일반·정예 공격 186종의 대시 회피, 상태이상·장판·연쇄 번개, 접촉 피해 없음 |
| 몬스터 소환 (WorldChecks) | 5등급의 연출 순서와 시간, 소환 중 이동·공격·충돌·피격 없음, 6마리 동시 소환과 연출 재사용, 속성 색, 일시정지와 레벨업 창, 소환 중 방 잠금 유지, 중간보스·보스·최종보스 방과 체력바 |
| 고블린 직업 (WorldChecks) | 직업 6종과 정예의 그림·패턴·참조, 편성 4,000회의 원거리 제한과 직업 섞임, 생성 개체의 체력 배율 1회 적용, 모든 패턴의 예고·쿨타임·같은 편 피해 없음, 공격 40종의 대시 회피, 거리 유지·측면 이동·정면 방어·광폭화, 동굴 난전 12회 |
| 자기 피해 (WorldChecks) | 13종을 둘씩 겹쳐 공격시켜 자신과 동료의 체력이 줄지 않음, 최종 보스 실전에서 모든 피해의 출처가 플레이어임 |
| 자동 교체 (WorldChecks) | 상점·이벤트 경로의 자동 열기, 확정과 취소, 일시정지와 재개, 시너지 미리보기와 결과 일치 29회 |

일부 진행 상태와 이벤트는 테스트 코드에서 주입했다. 25개 스테이지 전 구간 수동 플레이, 실제 R·ESC 키 조작, 모든 장식물의 가림과 이동 중 픽셀 떨림에 대한 육안 검사는 수행하지 않았다. 미확정 업적 보상, 실제 결제도 검증 대상에서 제외했다.
