# AI 작업 지침

작업 전 이 저장소의 [README.md](README.md)를 먼저 읽고, 이어서 [RimWorldModBase README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)를 읽고 경로, 빌드, 버전 및 CHANGELOG 규칙을 따른다.

## 프로젝트 개요

- 모드: Fixed Pawn Generate - Developer Tools Patch
- PackageId: `Lilly.FixedPawnGenerateDeveloperToolsPatch`
- 대상: RimWorld 1.7
- 필수 의존성: Harmony (`brrainz.harmony`), Fixed Pawn Generate (`LotusLand.FixedPawnGenerate`)
- 선택적 호환 모드: Lilly Developer Tools Position (`Lilly.DeveloperToolsPosition`)
- 목적: 바닐라 `Spawn world pawn...`을 모드별 선택창으로 바꾸고, 같은 기능을 개발자 도구 상단 아이콘 행에서 바로 실행할 수 있도록 함

## 핵심 파일

| 파일 | 역할 |
|---|---|
| `Source/SpawnWorldPawnModGrouping.cs` | 월드 폰 및 PawnKindDef를 출처 모드별로 그룹화하고 폰을 다시 꾸며 지도에 배치 |
| `Source/DeveloperToolbarSpawnWorldPawnButton.cs` | 바닐라 개발자 도구 상단 아이콘 행에 버튼 추가 |
| `Source/Lilly.FixedPawnGenerateDeveloperToolsPatch.csproj` | net10.0 및 RimWorld/Harmony 참조 |
| `Build.bat` | 모드 루트 상대경로 기반 Release 빌드 |
| `About/About.xml` | 메타데이터와 필수 의존성 |
| `1.7/Textures/UI/Buttons/SpawnWorldPawn.png` | 새 개발자 도구 아이콘 |
| `1.7/Languages/` | 1.7용 아이콘 툴팁 번역 |

## 동작 구조

### 바닐라 Spawn world pawn 교체

- Harmony Prefix 대상: `Verse.DebugToolsSpawning.SpawnWorldPawn()`
- 원래 바닐라 메서드는 실행하지 않고 `SpawnWorldPawnModGrouping.Open()`을 호출한다.
- 먼저 `Find.WorldPawns.AllPawnsAlive`를 출처 모드별로 묶고, 선택한 폰의 종족과 일치하는 `PawnKindDef`를 다시 출처 모드별로 묶는다.
- 최종 선택 시 바닐라 흐름처럼 `PawnGenerator.RedressPawn`, `GenSpawn.Spawn`, `DebugTools.curTool = null`을 수행한다.

### 개발자 도구 상단 아이콘

- Harmony Postfix 대상: `Verse.DebugWindowsOpener.DrawButtons()`
- 바닐라 메서드가 `widgetRow.Init()` 및 기존 `ButtonIcon()` 호출을 완료한 뒤, private `widgetRow` 필드에 접근해 `WidgetRow.ButtonIcon()`을 한 번 추가한다.
- 추가된 버튼의 클릭은 `SpawnWorldPawnModGrouping.Open()`으로 연결된다.
- 새 버튼의 너비가 도구 모음 창에 반영되도록 private `widgetRowFinalX` 필드에 갱신된 `WidgetRow.FinalX`를 기록한다. 이 단계는 `DrawButtons()`가 원래 `widgetRowFinalX`를 할당한 뒤 실행되므로 필수다.
- 현재 지도(`Find.CurrentMap`)가 없을 때는 버튼을 표시하지 않는다. 월드 폰 생성 기능은 지도에 배치할 수 있는 플레이 상태에서만 제공한다.
- 아이콘 리소스 키는 `UI/Buttons/SpawnWorldPawn`이며 실제 파일은 `1.7/Textures/UI/Buttons/SpawnWorldPawn.png`다.

## Lilly Developer Tools Position과의 관계

`Lilly.DeveloperToolsPosition`은 `WindowStack.ImmediateWindow()`에서 개발자 도구 전용 Window ID `1593759361`의 Rect를 변경한다. 이 프로젝트는 그 모드의 DLL이나 내부 클래스를 참조하지 않는다. 새 아이콘을 바닐라 `DebugWindowsOpener.DrawButtons()`가 그리는 동일한 `WidgetRow`에 삽입하므로, 위치 모드가 창의 위치와 입력 영역을 이동시키면 새 버튼도 자동으로 함께 이동한다.

**Lilly Developer Tools Position은 선택적 호환 모드이며 필수 의존성이나 `loadAfter` 설정으로 지정하지 않는다.** 두 모드는 동일한 개발자 도구 창을 서로 독립적인 Harmony 패치 지점에서 수정하므로 로드 순서를 강제할 필요가 없다.

## 수정 시 주의사항

- RimWorld 1.7 전용으로 유지한다.
- 새 아이콘은 기존 바닐라 아이콘 행 안에 추가한다. 별도 고정 좌표나 새 ImmediateWindow를 만들지 않는다.
- `widgetRowFinalX` 갱신을 제거하면 첫 프레임 이후 창 너비에 새 버튼이 반영되지 않아 버튼이 잘릴 수 있다.
- 위치 모드의 패치 대상인 `WindowStack.ImmediateWindow()`를 수정하거나 해당 프로젝트에 기능 코드를 넣지 않는다. 기능 구현은 이 프로젝트에서 유지한다.
- `FPG: Spawn fixed pawn` 원본 기능을 변경하지 않는다. 패치 대상은 바닐라 `DebugToolsSpawning.SpawnWorldPawn()`이다.
- 프로젝트 경로, 버전, CHANGELOG, Build.bat 관련 공통 규칙은 RimWorldModBase README를 따른다.
- 실제 빌드 및 게임 내 테스트가 수행되지 않은 경우 검증되었다고 기록하지 않는다.

## 테스트 체크리스트

1. 개발자 모드 및 지도 화면에서 새 폰 아이콘이 기존 상단 도구 모음에 표시되는지 확인한다.
2. 아이콘 클릭 시 모드별 월드 폰 선택창이 열리는지 확인한다.
3. 모드 → 월드 폰 → PawnKindDef 모드 → PawnKindDef 순으로 선택할 수 있는지 확인한다.
4. 마지막 선택 뒤 지도 클릭으로 폰이 정상 배치되는지 확인한다.
5. `Lilly Developer Tools Position`을 함께 켜고 X/Y 위치를 변경했을 때 아이콘 및 클릭 영역이 기존 버튼과 함께 이동하는지 확인한다.
6. 해당 위치 모드를 비활성화해도 이 패치의 버튼이 정상 표시되고 작동하는지 확인한다.
7. 월드 화면이나 지도 없는 상태에서 버튼이 표시되지 않는지 확인한다.
8. 원본 `Spawning > Spawn world pawn...`도 같은 모드 그룹 선택창을 여는지 확인한다.
