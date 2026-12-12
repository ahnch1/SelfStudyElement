# SelfStudy

C#, .NET 8. 기획: doc/

## 구조

- SelfStudy.Core (net8.0): 공용 엔진, UI 무관. AppInfo(이름 · 버전)
- SelfStudy.Gui (net8.0-windows, WinForms): 공용 화면 부품. AppBranding(창 제목 "이름 - SelfStudy v버전" · 아이콘), Theme(색 · 글꼴)
- SelfStudy.Windows (WinExe, selfstudy.exe): 셸. Program(처리되지 않은 오류 → exe 옆 logs\error.log), Shell/MainForm, Shell/AppPaths
  - exe 옆 setting\ (솔루션 루트 setting 폴더를 빌드 때 복사, build/AppFiles.targets)
- tests/SelfStudy.Core.Tests: xUnit

## 규칙

- *.Core 는 net8.0 (Windows 전용 API·System.Drawing 금지) → 다른 플랫폼에서 그대로 재사용
- *.Gui 는 net8.0-windows. UI 프레임워크가 바뀌어도 Gui 층만 교체
- 버전 · 패키지 버전은 Directory.Build.props 한 곳에서 관리
- 파일당 300줄 이하, UI와 로직 분리

## 빌드/검증

- dotnet build SelfStudy.sln (구성: Debug · Release · Build, 예: dotnet build -c Build → bin\Build\)
- dotnet test tests/SelfStudy.Core.Tests
- VS2022: SelfStudy.sln 열고 시작 프로젝트 SelfStudy.Windows
- VSCode: F5 (SelfStudy (Debug) / SelfStudy (Build)), 빌드 Ctrl+Shift+B

## 주의

- 사용자 대화는 한국어
