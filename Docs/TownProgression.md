# 마을과 영구 성장

기존 `Assets/_Game/Scenes/Town.unity`에서 시작한다. 미궁 내부 레벨과 골드는 탐험에만 적용되고, 캐릭터 성장과 재화는 기존 `journey` 프로필에 저장된다. 실제 결제는 연결하지 않았다.

## 조작

- WASD로 이동하고 시설 근처에서 E로 연다. ESC로 창을 닫는다.
- 중앙 광장에서 직업 선택, 성장, 각성을 이용한다. 무기는 북서쪽 대장간에서 선택한다.
- 북쪽 미궁 입구에서 미궁과 난이도를 선택한다. 탐험 중 R을 누르면 즉시 중도 귀환 결과가 열린다. 보상 선택이나 인벤토리가 열려 있으면 먼저 닫는다.
- 도서관에서 도감, 업적, 미궁별 기록을 확인한다. 길드 의뢰소에서는 일일·주간·월간 보상을 개별 또는 일괄 수령한다.
- 상점, 패스, 성장, 과제는 화면 우측 하단에 있다. P로 패스를 연다.
- V로 가방을 연다. 아이템을 짧게 누르면 정보 창이 열리고, 길게 눌러 끌면 이동하거나 교환한다. 선택한 아이템은 Delete로 버린다. 버리기 키는 마을 설정 창에서 Delete, Backspace, X, G 중에서 바꾼다. 아이템을 가방 아래쪽 휴지통으로 끌어다 놓아도 확인 창을 거쳐 삭제된다.
- 좌클릭은 기본 공격, 우클릭은 장착한 무기의 고유 스킬이다. 마을에서도 쓸 수 있지만 동작과 이펙트만 나오고 피해는 주지 않는다.
- 미궁에서 전투 중이 아닐 때 M을 누르면 지도가 열린다. 이미 방문한 방(초록색)을 클릭하면 그 방으로 이동한다. L은 미니맵을 접는다.

## 마을 확장과 연결 동굴

| 항목 | 위치 | 설정 |
|---|---|---|
| 마을과 광장 크기, 길 폭 | Town 씬의 TownController | District Scale 2, Square Scale 2.5, Road Width 4.4, Lane Width 2.8. 건물 원화의 해상도와 캐릭터 크기는 그대로 두고 위치와 지면만 실행 시 다시 배치한다. |
| 방 크기와 통로 | LabyrinthTest 씬의 LabyrinthManager | Combat 2, Elite 2.5, Boss 3, Utility 2, Passage Width 4, Entry Depth 3, Portal Fade 0.2 |
| 방 사이 통로 | LabyrinthManager의 Passage | (4, 4). 방 벽에서 접합면까지의 거리이며 두 방의 값을 더하면 통로 길이다. 열과 행마다 가장 큰 방에 맞춰 간격을 정한다. 최솟값은 (4, 3)이다. |
| 몬스터 체력 배율 | `Resources/Difficulty.asset`의 Health Multiplier | 일반 3, 엘리트 5, 중간·층·최종 보스 10. 층과 난이도 보정을 적용한 뒤 최대 체력에만 곱한다. |
| 등급별 상자 외형 | `Resources/RunEconomy.asset`의 Chest Sprite, Elite Chest, Mini Boss Chest, Boss Chest | 나무, 은, 보라색 마법, 금 장식. 비워 두면 기본 상자를 쓴다. |
| 무기 고유 스킬 | `ScriptableObjects/Weapons/GreatswordRend.asset` | 흑철 파동참. 피해 20 + 공격력 × 2, 반경 3.6, 160도, 재사용 8초. 수치는 임시값이다. |
| 테마 지형 | `Resources/Themes/*.asset`의 Terrain | 굴곡 수, 거칠기, 곁굴, 장식 밀도와 종류, 강조색. 장식에는 충돌이 없으며 이동을 막는 바위와 기둥은 생성하지 않는다. Floor Tile, Wall Tile, Decoration에 스프라이트를 넣으면 코드로 그린 그래픽 대신 사용한다. |
| 몬스터 공격 | `ScriptableObjects/Enemies/*.asset`, `ScriptableObjects/Labyrinths/{Scout,Elite,MiniBoss,Boss}.asset`의 공격 동작 | Motion, Weapon, Projectile, 자세 그림, Attack Angle, Shot Width, Strike Seconds, Hit Point, Attack Cooldown. 사거리, 준비, 후딜은 기존 값을 쓴다. 예고 범위와 판정 범위는 같은 값이다. 방향은 준비 동작의 60%에서 고정된다. |
| 중간보스 고유 공격 | `MiniBoss.asset`의 Specials | 회전 베기(원형 2.4, 피해 1.2배, 대기 6초), 돌진 찌르기(직선 4.5 × 1.3, 피해 1.3배, 대기 5초). 수치는 임시값이다. |
| 유물 | `ScriptableObjects/Relics/*.asset`, 보상 풀은 `TestRelicPool.asset` | 새 유물은 에셋을 만들고 보상 풀과 Town 씬의 TownController Relics에 등록한다. 스페셜 등급은 Event, RelicExchange, ImpMerchant 경로에서만 획득할 수 있다. |
| 환경 장판 | `Resources/Difficulty.asset`의 Environment Hazards | 꺼져 있으면 생성하지 않는다. 코드와 데이터는 보존했다. |

## 단계별 변경과 Inspector 설정

경로는 `Assets/_Game` 기준이다. 현재 마을 씬과 전사는 별도 수동 연결 없이 사용할 수 있다.

| 단계 | 주요 파일 | 적용 내용과 설정 |
|---|---|---|
| 1. 기존 구성 | `Scenes/Town.unity`, `Prefabs/Player.prefab`, `Scripts/Progression/Campaign.cs` | 기존 플레이어, 방 생성, 전투와 장비 시스템을 이어 쓴다. 마을에는 E키 시설 7개가 있다. |
| 2. 저장과 재화 | `JourneyRecords.cs`, `LocalProgressStore.cs`, `Campaign.cs` | 기존 버전과 백업을 유지하고 빈 필드를 보완한다. 캐릭터·무기·스킨·패스 ID와 기존 패시브 ID를 재사용한다. ID 변경 시 별도 저장 이전이 필요하다. |
| 3. 공통 UI | `TownController.cs`, `TownView.cs`, `ProgressView.cs` | 시설마다 TownFacility의 Radius와 Interaction Offset으로 접근 범위를 설정한다. On Map을 끈 항목은 광장 하위 메뉴로 유지한다. |
| 4. 미궁 정산 | `DungeonDifficultyData.cs`, `LabyrinthManager.cs`, `RoomController.cs`, `ExpeditionRewards.cs` | `Resources/Difficulty.asset`의 Ranks, Floor Payout, Kill Payout, Payout Growth, Awakening Payout을 사용한다. 처치 순서는 일반, 엘리트, 중간 보스, 층 보스, 최종 보스다. |
| 5. 장비와 의상 | `WeaponData.cs`, `WeaponController.cs`, `SkillController.cs`, `LabyrinthPanel.cs`, `LabyrinthHudView.cs` | `ScriptableObjects/Weapons/BlackIronGreatsword.asset`의 Unique Ability에 `GreatswordRend.asset`이 연결되어 있다. 새 무기에는 별도의 CommonSkillData를 만들어 연결하고 아이콘, 설명, 효과, Is Cooldown Defined와 양수 Cooldown Seconds를 설정한다. 고유 스킬은 공용 SkillPool에 등록하지 않는다. 재사용 대기시간은 무기마다 따로 흐른다. 의상 목록은 ClassData의 Skins를 사용한다. |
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
- 기존 전투 설정에서는 기본 공격과 근거리 등 같은 계산 단계의 피해 증가분을 더하고 전체 피해는 별도 배율로 곱한다. 예를 들어 최대 단계의 근거리 기본 공격은 다른 보정이 없으면 `(1 + 0.25 + 0.30) × 1.25 = 1.9375`배다. 시너지의 Multiply Damage Bonuses 설정은 유지했다. 별도의 최종 합연산·곱연산 정책은 미확정이다.

## Unity 검증 결과

Unity 6000.7.1f1에서 프로젝트 복사본과 임시 저장 프로필을 사용해 `DarkFantasy.Tests.TownChecks.Start`와 `DarkFantasy.Tests.WorldChecks.Start`를 배치 모드로 실행했다. 마지막 로그는 각각 `TOWN TEST PASS`, `WORLD TEST PASS`였다. WorldChecks는 `-worldPart 0`부터 `9`까지 나누어 동시에 실행할 수 있다.

| 영역 | 자동 검증으로 확인한 내용 |
| --- | --- |
| 마을과 UI | 캐릭터 표시 크기 약 1.14 × 1.21 유닛, Point 필터, 피해 없는 공격과 무기 스킬, 충돌체 153개가 있는 맵에서 출입·귀환 경로, 길드 충돌과 앞뒤 정렬, 시설 7곳의 근접 안내와 E 입력, HUD 버튼 5개 |
| 카메라 | 이동 입력 후 추적, 16대9·4대3·21대9·9대16 화면에서 경계와 표시 면적 약 27% |
| 미궁과 정산 | 미궁 진입, 재등장 적 중복 집계 방지, 중도 귀환 110, 사망 300, 시련 5층 완료 17,856, 각성 5배 적용 13,250, 난이도 5종 정산과 기록 |
| 무기·도감·스킨 | 대장간 진입, 도감 5개 탭, 스킬과 유물 획득, 도감 보상 상한 이후 집계, 스킨 4개 등급과 패스 전용 잠금 |
| 길드·상점·패스 | 한국 시간 오전 6시 기간 전환, 수령 중복 방지, 모의 상품, 패스 과제 7종, 보스 3종 집계, 미배정 재화 보류, 프리미엄 소급 수령 |
| 성장과 저장 | 5레벨 단위 비용 구간과 30레벨, 패시브 6종과 피해 계산, 구버전 기본값, 저장 후 재로드 |
| 기존 회귀 검사 | 능력치 조합 200개, 그래프 1,000개, 동굴 200개, 태그 154개, 저장 복구와 경제 분포 검사 통과 |

| 확대 지형 (WorldChecks) | 동굴 1,980개의 연결·폐쇄·시드 재현, 200개 스테이지의 전체 도달, 키보드만으로 한 스테이지의 모든 방 이동, 문 잠금과 개방, 대시 266회의 벽 통과 여부, 몬스터 28마리의 접근, 상자 위치 135곳 |
| 가방과 레벨업 (WorldChecks) | 마우스 클릭·끌기, ESC·V·버리기 키, 25칸 배치, 레벨업 선택지 4종 |
| 전투와 지도 (WorldChecks) | 등급별 체력 배율과 공격력·방어력·이동 속도 유지, 상자 4종, 고유 스킬 시전과 재사용 대기, 무기 교체, 지도 이동의 허용·거부 조건과 도착 위치, 평균 통로 길이 18.3 → 9.2유닛 |
| 몬스터 공격 (WorldChecks) | 몬스터 12종의 접촉 피해 없음, 타격 시점 1회 판정, 공격 중 이동 없음, 쿨타임, 범위 밖과 등 뒤 회피, 사망과 빙결 시 취소, 중간보스 공격 3종, 각성 보스 패턴 3종 |
| 장애물 (WorldChecks) | 생성 지형 1,980개와 실제 방 134곳에 암벽과 문 외의 이동 차단 물체 없음 |
| 신규 유물 (WorldChecks) | 20종의 ID, 등급, 아이콘, 획득 경로, 등급 확률, 장착·보관·해제 효과, 기존 유물과의 중첩, 클릭 정보 |
| 보스 포털 (WorldChecks) | 중간·층·최종 보스에서 상자 없음, 미수령, 가방 가득 참 상태의 진행 |

일부 진행 상태와 이벤트는 테스트 코드에서 주입했다. 25개 스테이지 전 구간 수동 플레이, 실제 R·ESC 키 조작, 모든 장식물의 가림과 이동 중 픽셀 떨림에 대한 육안 검사는 수행하지 않았다. 미확정 업적 보상, 실제 결제도 검증 대상에서 제외했다.
