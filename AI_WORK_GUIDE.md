# AI 작업 지침

작업 전 이 저장소의 [README.md](README.md)를 먼저 읽고, 이어서 [RimWorldModBase README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)를 읽고 경로, 빌드, 버전 및 CHANGELOG 규칙을 따른다.

## 프로젝트 개요

- 모드: Fixed Pawn Generate - Developer Tools Patch
- PackageId: `Lilly.FixedPawnGenerateDeveloperToolsPatch`
- 대상: RimWorld 1.7
- 필수 의존성: Harmony (`brrainz.harmony`), Fixed Pawn Generate (`LotusLand.FixedPawnGenerate`)
- 선택적 호환 모드: Lilly Developer Tools Position (`Lilly.DeveloperToolsPosition`)
- 목적: 개발자 도구 상단 아이콘에서 일반 월드 폰 생성과 Fixed Pawn Generate 고정 폰 생성을 함께 제공

## 핵심 파일

| 파일 | 역할 |
|---|---|
| `Source/SpawnWorldPawnModGrouping.cs` | 시작 메뉴, 월드 폰/PawnKindDef 모드 그룹, FixedPawnDef 모드 그룹 및 생성 |
| `Source/DeveloperToolbarSpawnWorldPawnButton.cs` | 바닐라 개발자 도구 상단 아이콘 행에 버튼 추가 |
| `Source/Lilly.FixedPawnGenerateDeveloperToolsPatch.csproj` | net10.0 및 RimWorld/Harmony/Fixed Pawn Generate 참조 |
| `Build.bat` | 모드 루트 상대경로 기반 Release 빌드 및 참조 DLL 검사 |
| `About/About.xml` | 메타데이터와 필수 의존성 |
| `1.7/Textures/UI/Buttons/SpawnWorldPawn.png` | 새 개발자 도구 아이콘 |
| `1.7/Languages/` | 영어/한국어 아이콘 메뉴 번역 |

## 동작 구조

### 개발자 도구 상단 아이콘

- Harmony Postfix 대상: `Verse.DebugWindowsOpener.DrawButtons()`
- 바닐라 `WidgetRow`에 아이콘 버튼을 추가한다.
- 버튼 클릭 시 시작 메뉴를 열어 `Spawn world pawn`과 `Spawn fixed pawn` 중 하나를 선택하게 한다.
- `widgetRowFinalX`를 갱신해 아이콘 행의 너비 계산을 보정한다.
- 현재 지도(`Find.CurrentMap`)가 없을 때는 버튼을 표시하지 않는다.
- 아이콘 리소스 키는 `UI/Buttons/SpawnWorldPawn`이며 파일은 `1.7/Textures/UI/Buttons/SpawnWorldPawn.png`다.

### 일반 월드 폰 생성

- Harmony Prefix 대상: `Verse.DebugToolsSpawning.SpawnWorldPawn()`
- 원래 바닐라 메뉴는 `SpawnWorldPawnModGrouping.OpenWorldPawns()`로 교체한다.
- `Find.WorldPawns.AllPawnsAlive`를 폰 출처 모드별로 묶고, 선택 폰의 종족과 일치하는 `PawnKindDef`를 다시 출처 모드별로 묶는다.
- 최종 선택 시 바닐라 흐름처럼 `PawnGenerator.RedressPawn`, `GenSpawn.Spawn`, `DebugTools.curTool = null`을 수행한다.

### Fixed Pawn Generate 고정 폰 생성

- 원본 어셈블리: Workshop ID `3270351598`, 파일 `1.7/Assemblies/FixedPawnGenerate.dll`
- 원본 타입: `FixedPawnGenerate.FixedPawnDef`, `FixedPawnGenerate.FixedPawnUtility`
- `DefDatabase<FixedPawnDef>.AllDefs`에서 Fixed Pawn Generate가 이미 로드한 고정 폰 Def를 가져온다. XML을 다시 읽거나 상속 구조를 직접 파싱하지 않는다.
- Def의 `modContentPack`으로 모드별 그룹을 구성한다. `Abstract="true"` 템플릿은 실제 DefDatabase 항목으로 표시되지 않는다.
- 폰 선택은 `DebugMenuOptionMode.Tool`로 제공한다.
- 생성/배치 호출은 원본 `DebugActions.SpawnFixedPawn()`와 동일하게 `FixedPawnUtility.GenerateFixedPawnWithDef(def)` 이후 `GenPlace.TryPlaceThing(pawn, UI.MouseCell(), Find.CurrentMap, ThingPlaceMode.Near)`를 호출한다. 원본 메서드가 외형, 나이, 인벤토리, 장비, hediff, 능력, 특성, 사용자 정의 Worker 등 Def 값을 적용한다.

## Lilly Developer Tools Position과의 관계

`Lilly.DeveloperToolsPosition`은 `WindowStack.ImmediateWindow()`에서 개발자 도구 전용 Window ID `1593759361`의 Rect를 변경한다. 이 프로젝트는 그 모드의 DLL이나 내부 클래스를 참조하지 않는다. 새 아이콘을 바닐라 `DebugWindowsOpener.DrawButtons()`가 그리는 동일한 `WidgetRow`에 삽입하므로, 위치 모드가 창의 위치와 입력 영역을 이동시키면 새 버튼도 자동으로 함께 이동한다.

**Lilly Developer Tools Position은 선택적 호환 모드이며 필수 의존성이나 `loadAfter` 설정으로 지정하지 않는다.**

## 수정 시 주의사항

- RimWorld 1.7 전용으로 유지한다.
- 새 아이콘은 기존 바닐라 아이콘 행 안에 추가한다. 별도 고정 좌표나 새 ImmediateWindow를 만들지 않는다.
- `widgetRowFinalX` 갱신을 제거하지 않는다.
- Fixed Pawn Generate 기능 코드를 복제하지 말고, 호환 참조를 통해 공개 Def/Utility API를 호출한다.
- 원본 고정 폰 생성 API를 바꾸지 않는다. Def를 새로 만들거나 XML에서 수동 파싱하지 않는다.
- `FixedPawnGenerate.dll` 경로는 Workshop ID `3270351598` 기준 상대경로로 유지한다.
- `FPG: Spawn fixed pawn` 원본 디버그 액션은 변경하지 않는다.
- 프로젝트 경로, 버전, CHANGELOG, Build.bat 관련 공통 규칙은 RimWorldModBase README를 따른다.
- 실제 빌드 및 게임 내 테스트가 수행되지 않은 경우 검증되었다고 기록하지 않는다.

## 테스트 체크리스트

1. 개발자 모드 및 지도 화면에서 새 폰 아이콘이 기존 상단 도구 모음에 표시되는지 확인한다.
2. 아이콘 클릭 시 월드 폰 생성과 고정 폰 생성 두 항목이 표시되는지 확인한다.
3. 월드 폰 생성에서 모드 → 폰 → PawnKindDef 모드 → PawnKindDef 순으로 선택하고 지도에 배치할 수 있는지 확인한다.
4. 고정 폰 생성에서 모드 → FixedPawnDef 순으로 선택하고 지도에 배치할 수 있는지 확인한다.
5. 제공된 `PrecurePawnBase`처럼 Abstract 템플릿은 표시되지 않고, 이를 상속한 구체 Def만 나오는지 확인한다.
6. Unique Def는 이름 뒤에 별표가 표시되는지 확인한다.
7. `Lilly Developer Tools Position`을 함께 켜고 X/Y 위치를 변경했을 때 아이콘 및 클릭 영역도 이동하는지 확인한다.
8. 해당 위치 모드를 비활성화해도 이 패치의 버튼이 정상 표시되고 작동하는지 확인한다.
9. 원본 `Spawning > Spawn world pawn...` 메뉴가 같은 모드 그룹 월드 폰 선택창을 여는지 확인한다.
