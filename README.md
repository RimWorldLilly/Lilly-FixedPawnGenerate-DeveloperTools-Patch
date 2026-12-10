# Fixed Pawn Generate - Developer Tools Patch

RimWorld **1.7**용 호환 패치 모드입니다.

## 기능

1. 바닐라 개발자 메뉴의 `Spawning > Spawn world pawn...`은 기존처럼 월드 폰 생성 흐름을 사용하되, 월드 폰 및 PawnKindDef 목록을 출처 모드별로 보여줍니다.
2. 바닐라 개발자 도구 상단 아이콘 행에 **폰 생성 아이콘 버튼**을 추가합니다. 지도 화면에서 버튼을 누르면 생성 종류를 고를 수 있습니다.
3. 아이콘 메뉴에서 **Spawn world pawn** 또는 **Spawn fixed pawn (Fixed Pawn Generate)**을 선택할 수 있습니다.
4. Fixed Pawn Generate 항목은 해당 모드가 이미 로드한 `DefDatabase<FixedPawnDef>.AllDefs`를 사용하고, 각 Def의 `modContentPack` 기준으로 모드별 그룹을 표시합니다. XML의 `Abstract="true"` 상속 템플릿은 DefDatabase의 생성 가능한 항목에 포함되지 않으며 별도로 파싱하지 않습니다.
5. 고정 폰 목록에서는 원본 `FPG: Spawn fixed pawn`과 같은 `FixedPawnUtility.GenerateFixedPawnWithDef(def)` 및 `GenPlace.TryPlaceThing(..., ThingPlaceMode.Near)` 흐름으로 생성합니다. 따라서 Fixed Pawn Generate가 처리하는 나이, 외형, 장비, 능력, 특성, hediff, 컴포넌트, 사용자 지정 Worker 등의 Def 설정을 그대로 이용합니다.

### Lilly Developer Tools Position과의 호환

아이콘은 RimWorld 기본 `Verse.DebugWindowsOpener.DrawButtons()`가 사용하는 `WidgetRow`에 추가됩니다. [Lilly Developer Tools Position](https://github.com/RimWorldLilly/Lilly-Developer-Tools-Position)은 이 도구 모음이 들어 있는 `ImmediateWindow`의 위치와 입력 영역을 함께 이동시키므로, 해당 모드가 활성화되어 있으면 새 아이콘도 다른 개발자 도구 아이콘과 함께 이동합니다. 이 패치는 위치 모드의 DLL이나 내부 타입을 직접 참조하지 않으므로 위치 모드는 선택 사항입니다.

## 원본 코드 확인 사항

제공된 [Rimworld_FixedPawnGenerate](https://github.com/olkip9-XL/Rimworld_FixedPawnGenerate) 저장소의 `Source/Core/Misc/DebugActions.cs`에서 원본 고정 폰 생성 방식과 `FixedPawnUtility.GenerateFixedPawnWithDef` 호출을 확인했습니다. 패치는 원본 Def와 생성 함수를 재사용하며 Fixed Pawn Generate의 코드를 수정하지 않습니다.

`Spawn world pawn...`은 RimWorld 1.7 기본 코드 `Verse.DebugToolsSpawning.SpawnWorldPawn()`에 등록된 메뉴입니다. 따라서 바닐라 메뉴는 해당 메서드의 Harmony Prefix로 모드별 월드 폰 선택창으로 교체합니다. 개발자 도구 아이콘은 별도의 시작 메뉴를 열어 월드 폰 생성과 Fixed Pawn Generate 생성 경로를 함께 제공합니다.

상단 도구 모음 버튼은 바닐라 `Verse.DebugWindowsOpener.DrawButtons()`의 Harmony Postfix에서 `WidgetRow.ButtonIcon()`으로 추가합니다. 추가된 아이콘까지 포함하도록 `widgetRowFinalX`도 갱신하므로 창 너비가 버튼을 잘라내지 않습니다.

확인한 코드:

- [Fixed Pawn Generate — DebugActions.cs](https://github.com/olkip9-XL/Rimworld_FixedPawnGenerate/blob/main/Source/Core/Misc/DebugActions.cs)
- [Fixed Pawn Generate — FixedPawnDef.cs](https://github.com/olkip9-XL/Rimworld_FixedPawnGenerate/blob/main/Source/Core/Defs/FixedPawnDef.cs)
- [Fixed Pawn Generate — FixedPawnUtility.cs](https://github.com/olkip9-XL/Rimworld_FixedPawnGenerate/blob/main/Source/Core/Misc/FixedPawnUtility.cs)
- [RimWorld 1.7 — DebugToolsSpawning.cs](https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DebugToolsSpawning.cs)
- [RimWorld 1.7 — DebugWindowsOpener.cs](https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/DebugWindowsOpener.cs)
- [RimWorldModBase — README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

## 설치

1. 이 모드 폴더를 RimWorld의 `Mods` 폴더에 넣습니다.
2. Harmony 3.0과 Fixed Pawn Generate를 활성화합니다. 두 모드는 필수 의존성입니다.
3. 개발자 모드를 켜고 지도 화면으로 들어갑니다.
4. 개발자 도구 상단의 폰 아이콘을 누르고 생성 종류를 선택합니다.
5. 아이콘도 함께 이동시키려면 선택 사항인 **Lilly Developer Tools Position** 모드를 활성화합니다.

## 빌드

모드 루트의 `Build.bat`을 실행합니다. 프로젝트는 .NET 10 (`net10.0`)을 대상으로 하며 `LoadFolders.xml`에서 1.7 폴더를 로드하고 DLL은 `1.7/Assemblies/`에 출력합니다.

- 게임 DLL: RimWorld 1.7 게임 루트의 `Assembly-CSharp.dll`, `UnityStubs.dll`
- Harmony DLL: Steam Workshop `2009463077/1.7/Assemblies/0Harmony.dll`
- Fixed Pawn Generate DLL: Steam Workshop `3270351598/1.7/Assemblies/FixedPawnGenerate.dll`
- 아이콘: `1.7/Textures/UI/Buttons/SpawnWorldPawn.png`
- 번역: `1.7/Languages/`
- 개인 PC의 드라이브 문자나 절대 설치 경로는 프로젝트에 하드코딩하지 않습니다.

이 프로젝트는 Fixed Pawn Generate의 DLL을 컴파일 참조로 사용합니다. 빌드 전에 원본 모드의 Steam Workshop 1.7 어셈블리가 설치되어 있어야 합니다. 실제 컴파일 및 게임 내 실행 테스트가 수행되지 않은 경우 성공했다고 간주하지 않습니다.
