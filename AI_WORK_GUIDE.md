# AI 작업 지침

작업 전 README.md와 RimWorldModBase README.MD를 먼저 읽고 공통 경로·빌드·버전·CHANGELOG 규칙을 따른다.

## 프로젝트 개요

- PackageId: Lilly.FixedPawnGenerateDeveloperToolsPatch
- 대상: RimWorld 1.7
- 필수 의존성: Harmony (brrainz.harmony), Fixed Pawn Generate (LotusLand.FixedPawnGenerate)
- 선택적 호환 모드: Lilly Developer Tools Position (Lilly.DeveloperToolsPosition)
- 목적: 개발자 도구 상단 아이콘과 바닐라 Spawn world pawn 디버그 메뉴 양쪽에서 월드 폰과 Fixed Pawn Generate 고정 폰을 동일한 모드별 한 페이지 목록으로 제공

## 핵심 파일

- Source/SpawnWorldPawnModGrouping.cs: 통합 모드별 목록, 월드 폰/PawnKindDef 선택, FixedPawnDef 생성/배치
- Source/DeveloperToolbarSpawnWorldPawnButton.cs: 개발자 도구 상단 아이콘 행 버튼
- Source/Lilly.FixedPawnGenerateDeveloperToolsPatch.csproj: RimWorld, Harmony, Fixed Pawn Generate 참조
- Build.bat: 모드 루트 상대경로 기반 Release 빌드 및 참조 검사
- About/About.xml: 필수 의존성 및 모드 버전

## 목록 구조

- 개발자 도구 아이콘은 SpawnWorldPawnModGrouping.Open()을 호출한다.
- 개발자 도구 아이콘과 바닐라 Spawn world pawn 디버그 메뉴가 동일한 Dialog_SpawnPawnMenu 목록 생성 경로를 사용한다.
- 두 진입점 모두 월드 폰 모드 그룹과 Fixed Pawn Generate 고정 폰 모드를 모두 추가한다.
- 모드 제목은 클릭할 수 없는 구분 제목으로 표시하고 제목 바로 아래에 폰 항목을 나열한다.
- 통합 목록은 커스텀 DoWindowContents에서 다중 열 균형 배치와 명시적 스크롤 영역을 사용한다. 바닐라 Dialog_OptionLister의 자동 열 분할/높이 계산에 의존하지 않는다.
- 모드 그룹 단위로 유지하고 가장 짧은 열에 다음 그룹을 배치한다. 최소 열 너비는 310px, 열 간격은 14px이다.
- viewRect의 세로 크기는 제목 높이와 가장 높은 열의 실제 높이를 기준으로 산출한다.
- Dialog_DebugOptionLister 상속 계약상 추상 DoListingItems(Rect, float)를 구현해야 한다. 실제 렌더링은 DoWindowContents에서 처리하므로 DoListingItems는 빈 구현으로 둔다.
- 검색 필터로 표시되는 항목을 계산한 다음 각 행의 실제 높이로 viewRect 높이를 산출해 마지막 항목이 잘리지 않도록 한다.
- 월드 폰 행을 선택하면 기존 바닐라 PawnKindDef 선택/배치 흐름을 이어간다.
- 고정 폰 행을 선택하면 원본 FixedPawnUtility.GenerateFixedPawnWithDef 및 GenPlace.TryPlaceThing을 호출한다.
- FixedPawnDef.isUnique가 true인 항목은 목록 생성 시 현재 지도 수량을 이름 옆에 표시한다.
- 수량은 Find.CurrentMap.mapPawns.AllPawns에서 Spawned 상태이고 pawn.Map이 현재 지도인 폰만 검사한다.
- 폰의 FixedPawnDef 식별은 FixedPawnUtility.Manager.GetDef(pawn) == def로 판정한다. 종족/PawnKindDef/name 비교로 추정하지 않는다.
- GameComponent_FixedPawn.GetPawn(def)는 해당 Def의 첫 폰 하나만 반환하므로 전체 수량 집계에 사용하지 않는다. 정확한 Def 연결을 가진 현재 지도 폰을 모두 센다.
- 수량은 목록을 열 때 계산한 스냅샷이며, 다시 열면 갱신된다.
- 바닐라 Spawn world pawn 메뉴도 월드 폰과 고정 폰 그룹을 같은 형식의 한 페이지 목록으로 표시한다. Fixed Pawn Generate는 이 패치의 필수 의존성이므로 해당 Def 목록을 함께 읽는다.

## Fixed Pawn Generate 통합

- Workshop ID: 3270351598, 1.7/Assemblies/FixedPawnGenerate.dll
- 타입: FixedPawnGenerate.FixedPawnDef, FixedPawnGenerate.FixedPawnUtility
- Def 검색: DefDatabase<FixedPawnDef>.AllDefs. XML을 별도로 파싱하거나 Abstract 부모 Def를 직접 열거하지 않는다.
- 모드 구분: Def.modContentPack
- 고유폰 판별: FixedPawnDef.isUnique
- 폰과 Def 연결 조회: FixedPawnUtility.Manager.GetDef(pawn)
- 지도 수량 집계: Find.CurrentMap.mapPawns.AllPawns에서 Spawned 및 Map 일치 + Manager.GetDef(pawn) == def
- 생성 호출: FixedPawnUtility.GenerateFixedPawnWithDef(def)
- 배치 호출: GenPlace.TryPlaceThing(pawn, UI.MouseCell(), Find.CurrentMap, ThingPlaceMode.Near)

## 주의 사항

- RimWorld 1.7 전용으로 유지한다.
- 도구 모음 버튼은 바닐라 DebugWindowsOpener.DrawButtons()의 WidgetRow에 추가하고 widgetRowFinalX를 갱신한다.
- Lilly Developer Tools Position은 선택적 호환 모드이며 필수 의존성 또는 loadAfter로 설정하지 않는다.
- 원본 Fixed Pawn Generate의 디버그 메뉴나 코드를 수정하지 않는다.
- 게임 DLL/Workshop DLL 참조는 모드 루트 기준 상대경로를 유지한다.
- 실제 빌드/게임 테스트를 하지 않았다면 성공했다고 보고하지 않는다.
