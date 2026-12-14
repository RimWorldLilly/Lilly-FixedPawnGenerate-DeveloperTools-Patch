# Fixed Pawn Generate - Developer Tools Patch

RimWorld 1.7용 호환 패치 모드입니다.

## 기능

1. 바닐라 개발자 메뉴의 Spawn world pawn...과 개발자 도구 상단 아이콘 모두 월드 폰과 Fixed Pawn Generate 고정 폰을 모드별로 묶은 동일한 한 페이지 목록을 표시합니다.
2. 두 진입점 모두 월드 폰 그룹과 고정 폰 그룹을 함께 제공하며, 별도의 종류 선택 화면 없이 바로 항목을 선택할 수 있습니다.
3. 목록에는 클릭할 수 없는 모드 제목 행과 그 아래 폰 항목이 여러 열로 표시됩니다. 별도의 월드 폰/고정 폰 선택 화면이나 모드만 고르는 중간 화면은 없습니다. 각 모드 그룹을 유지하면서 열 높이를 균형 있게 분배하며, 화면 높이를 넘으면 세로 스크롤로 마지막 항목까지 접근할 수 있습니다.
4. 월드 폰 항목을 선택하면 기존 바닐라 흐름대로 PawnKindDef를 선택한 뒤 지도에 배치합니다.
5. 고정 폰 항목은 Fixed Pawn Generate가 이미 로드한 DefDatabase<FixedPawnDef>.AllDefs에서 가져옵니다. XML을 다시 읽지 않으며 Abstract=true 상속 템플릿은 목록에 나오지 않습니다.
6. 고정 폰은 원본 FixedPawnUtility.GenerateFixedPawnWithDef 및 GenPlace.TryPlaceThing 호출로 생성합니다.
7. `isUnique=true`인 고유폰 항목에는 현재 지도에 존재하는 해당 고유폰 수량을 함께 표시합니다. Fixed Pawn Generate 관리자가 각 폰에 기록한 `FixedPawnDef` 연결을 기준으로 세므로, 같은 종족이나 PawnKindDef를 사용하는 일반 폰은 포함하지 않습니다.

## 목록은 화면 너비에 맞춰 최소 열 너비를 유지하며 여러 열로 배치합니다. 각 모드 그룹은 한 열 안에 유지하고, 현재 가장 짧은 열에 다음 그룹을 배치해 빈 공간을 줄입니다. 스크롤 높이는 가장 높은 열을 기준으로 계산합니다.

## 목록 예시

    모드별 폰 생성 목록

    # 월드 폰 — Mod 1 [package.id]
      Pawn 1
      Pawn 2

    # 월드 폰 — Mod 2 [package.id]
      Pawn 3

    # 고정 폰 — Mod 1 [package.id]
      Fixed Pawn 1 ★ (지도: 1)
      Fixed Pawn 2 ★ (지도: 0)

고유폰 수량은 목록을 열 때 현재 지도를 기준으로 집계합니다. 다른 지도 및 월드 폰은 제외되며, 목록을 다시 열면 수량이 갱신됩니다.

## 호환성

아이콘은 RimWorld 기본 DebugWindowsOpener.DrawButtons()가 사용하는 WidgetRow에 추가됩니다. Lilly Developer Tools Position은 선택 사항이며 해당 모드의 DLL이나 내부 타입을 직접 참조하지 않습니다.

## 빌드

모드 루트의 Build.bat을 실행합니다. .NET 10 (net10.0)을 사용하며 DLL은 1.7/Assemblies/에 출력됩니다.

- RimWorld DLL: 게임 루트의 Assembly-CSharp.dll, UnityStubs.dll
- Harmony DLL: Workshop 2009463077/1.7/Assemblies/0Harmony.dll
- Fixed Pawn Generate DLL: Workshop 3270351598/1.7/Assemblies/FixedPawnGenerate.dll

게임 및 Workshop DLL 경로는 모드 루트 기준 상대경로로 계산합니다. 개인 드라이브 문자나 사용자 경로를 하드코딩하지 않습니다.
