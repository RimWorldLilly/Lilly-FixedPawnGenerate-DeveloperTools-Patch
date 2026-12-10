# Fixed Pawn Generate - Developer Tools Patch

RimWorld **1.7**용 호환 패치 모드입니다.

## 기능

1. 바닐라 개발자 메뉴의 `Spawning > Spawn world pawn...`을 모드별 선택창으로 교체합니다.
2. 바닐라 개발자 도구 상단 아이콘 행에 **월드 폰 생성 아이콘 버튼**을 추가합니다. 지도 화면에서 버튼을 누르면 같은 모드별 선택창이 열립니다.
3. 먼저 월드 폰의 `PawnKindDef` 출처 모드별로 묶습니다. `PawnKindDef` 출처가 없는 개체는 종족 `ThingDef`의 출처를 사용합니다. 목록 이름에는 모드 이름, PackageId, 폰 수가 표시됩니다.
4. 모드 그룹 안에서 월드 폰을 선택한 뒤, 해당 종족에 맞는 `PawnKindDef`도 출처 모드별로 고를 수 있습니다.
5. 최종 폰 선택 및 지도 클릭 배치는 바닐라 기능의 `PawnGenerator.RedressPawn` / `GenSpawn.Spawn` 흐름을 유지합니다.

### Lilly Developer Tools Position과의 호환

아이콘은 RimWorld 기본 `Verse.DebugWindowsOpener.DrawButtons()`가 사용하는 `WidgetRow`에 추가됩니다. [Lilly Developer Tools Position](https://github.com/RimWorldLilly/Lilly-Developer-Tools-Position)은 이 도구 모음이 들어 있는 `ImmediateWindow`의 위치와 입력 영역을 함께 이동시키므로, 해당 모드가 활성화되어 있으면 새 아이콘도 다른 개발자 도구 아이콘과 함께 이동합니다. 이 패치는 위치 모드의 DLL이나 내부 타입을 직접 참조하지 않으므로 위치 모드는 선택 사항입니다.

## 원본 코드 확인 사항

제공된 `Rimworld_FixedPawnGenerate` 저장소의 현재 `main` 소스에서 `Source/Core/Misc/DebugActions.cs`를 확인했습니다. 해당 파일이 등록하는 액션은 `FPG: Log spawned pawns`, `FPG: Log world pawns`, `FPG: Spawn fixed pawn` 등이며, `Spawn world pawn...`이라는 액션은 없습니다.

`Spawn world pawn...`은 RimWorld 1.7 기본 코드 `Verse.DebugToolsSpawning.SpawnWorldPawn()`에 등록된 메뉴입니다. 따라서 이 패치는 해당 바닐라 메서드를 Harmony Prefix로 교체합니다. Fixed Pawn Generate 모드의 `FPG: Spawn fixed pawn` 기능 자체를 변경하지는 않습니다.

상단 도구 모음 버튼은 바닐라 `Verse.DebugWindowsOpener.DrawButtons()`의 Harmony Postfix에서 `WidgetRow.ButtonIcon()`으로 추가합니다. 추가된 아이콘까지 포함하도록 `widgetRowFinalX`도 갱신하므로 창 너비가 버튼을 잘라내지 않습니다.

확인한 코드:

- [Fixed Pawn Generate — DebugActions.cs](https://github.com/olkip9-XL/Rimworld_FixedPawnGenerate/blob/main/Source/Core/Misc/DebugActions.cs)
- [RimWorld 1.7 — DebugToolsSpawning.cs](https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DebugToolsSpawning.cs)
- [RimWorld 1.7 — DebugWindowsOpener.cs](https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DebugWindowsOpener.cs)
- [RimWorldModBase — README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

## 설치

1. 이 모드 폴더를 RimWorld의 `Mods` 폴더에 넣습니다.
2. Harmony 3.0과 Fixed Pawn Generate를 활성화합니다. 두 모드는 필수 의존성입니다.
3. 개발자 모드를 켜고 지도 화면으로 들어갑니다.
4. 기존 `Spawning > Spawn world pawn...` 메뉴 또는 개발자 도구 상단의 새 폰 아이콘 버튼을 사용합니다.
5. 아이콘도 함께 이동시키려면 선택 사항인 **Lilly Developer Tools Position** 모드를 활성화합니다.

## 빌드

모드 루트의 `Build.bat`을 실행합니다. 프로젝트는 .NET 10 (`net10.0`)을 대상으로 하며 `LoadFolders.xml`에서 1.7 폴더를 로드하고 DLL은 `1.7/Assemblies/`에 출력합니다.

- 게임 DLL: RimWorld 1.7 게임 루트의 `Assembly-CSharp.dll`, `UnityStubs.dll`
- Harmony DLL: Steam Workshop `2009463077/1.7/Assemblies/0Harmony.dll`
- 아이콘: `1.7/Textures/UI/Buttons/SpawnWorldPawn.png`
- 번역: `1.7/Languages/`
- 개인 PC의 드라이브 문자나 절대 설치 경로는 프로젝트에 하드코딩하지 않습니다.

현재 제작 환경에는 사용자의 RimWorld 게임 DLL이 연결되어 있지 않아 실제 컴파일 및 게임 내 실행 테스트는 수행하지 않았습니다.
