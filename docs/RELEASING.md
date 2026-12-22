# 배포와 문서 마무리

> 2026-11-11 로컬 정리: 최신 1.8.2 산출물과 검증 자료를 보존하고 이전 버전 artifacts를 삭제했다. 아래 과거 버전의 로컬 경로는 당시 검증 이력이다. 공개 릴리스는 변경하지 않았다.

## 1.10.0 공개 배포 (2026-12-22)

[wText 1.10.0](https://github.com/parkhw328/wook-text/releases/tag/v1.10.0)을 최신 정식 릴리스로 공개했다. [태그 v1.10.0](https://github.com/parkhw328/wook-text/tree/v1.10.0)과 앱·Core의 빌드 커밋은 [`09f77b0e46eccdbc496330438bf4d7cf4864d775`](https://github.com/parkhw328/wook-text/commit/09f77b0e46eccdbc496330438bf4d7cf4864d775)이다. 공개 후 다운로드 링크와 검증 기록을 갱신한 문서 커밋은 배포 파일에 포함되지 않는다.

- Windows에서 아래 검사를 통과한 소스를 커밋하고 깨끗한 작업 트리에서 Linux .NET SDK 10.0.401로 Windows x64 자체 포함 빌드를 생성했다. 잠금 파일과 로컬 캐시를 사용하고 이 빌드의 NuGet 감사 조회는 껐다. NSIS 3.13으로 설치 파일을 만들고 ZIP 전체 CRC와 SHA-256, PE 버전 1.10.0.0, WebView2 원본 257개, PDFium과 로더, 내장 설명서, 변경 이력, 라이선스와 PDF 작업 프로세스 진입점을 확인했다.
- Windows 11 VM에서 최종 EXE와 ZIP의 SHA-256을 다시 확인했다. 검토판 위에 최종 EXE를 설치하고 별도 폴더에 ZIP을 풀어 각 802개 파일을 게시 폴더와 대조했다. 두 앱의 정보 버전에서 빌드 커밋을 확인했다. 설치 경로에서 WPF 전체 검사를 다시 통과했고 한 줄 JSON 460,001자를 55,002줄로 정렬해 편집기에 반영하는 데 38 ms가 걸렸다. 이 게시 폴더로 만든 별도 NSIS 격리 설치본에서도 1.9.2 업그레이드·WPF·재설치·제거 검사를 반복했다. 이때 JSON 정렬과 버퍼 교체는 40 ms, 재설치는 1.16초가 걸렸다. 설치본과 무설치본을 직접 실행했다.
- 편집기 원문 전체·선택 영역·Markdown 미리보기를 각각 PDF로 저장하고 미리보기에서 [Microsoft Print to PDF로 인쇄](images/print-dialog.png)했다. A4 크기, 원문의 문법 기호, 선택한 한 줄, 렌더링된 표와 한글, 마지막 줄을 대조했다. 저장한 PDF는 설치본에서 다시 열었다. 무설치본에서는 Ctrl+Shift+F·Ctrl+Z·Ctrl+Alt+F로 중복 키와 숫자 표기 보존을 확인했다. VM에는 정식 버전을 설치한 상태로 남겼다.
- GitHub에서 초안의 세 첨부 파일과 설명을 확인하고 공개했다. 최신 릴리스의 파일 세 개를 다시 내려받아 크기와 SHA-256을 로컬 원본 및 GitHub의 해시와 비교했다. GitHub Actions는 실행하지 않았다.

| 다운로드 | 바이트 | SHA-256 |
| --- | ---: | --- |
| [wText-1.10.0-win-x64-setup.exe](https://github.com/parkhw328/wook-text/releases/download/v1.10.0/wText-1.10.0-win-x64-setup.exe) | 436,949,126 | `ffb3d0ba2e5fea3af3de37dd7860c086c8977fb04e4bbffab13df79dd5015f20` |
| [SHA256SUMS.txt](https://github.com/parkhw328/wook-text/releases/download/v1.10.0/SHA256SUMS.txt) | 197 | `3835f3fba04a3794adf320e90aa0394777e0c07418cc015671507c9b207a32aa` |
| [wText-1.10.0-win-x64-portable.zip](https://github.com/parkhw328/wook-text/releases/download/v1.10.0/wText-1.10.0-win-x64-portable.zip) | 438,451,248 | `f4b4c77b59e0489277bac00ab52854e8204dc3b11260e06fb04831a1f055d32a` |

로컬 배포 파일은 `artifacts/distribution/wText-1.10.0/`에 둔다. 검증 자료는 `artifacts/verification/1.10.0/` 아래 `windows/out/`의 빌드·격리 설치·최종 설치 로그(`build2.log`, `doSmoke2.log`, `final2.log`)와 `release/`의 소스·패키지 목록, 공개 파일 검증 기록에 보관한다.

## 1.10.0 Windows 검증 (2026-12-22)

사용자가 준비한 Windows VM에 설치하고 문제가 없으면 커밋·푸시·새 버전 공개까지 진행하도록 요청했다. 아래 로컬 검토판의 미공개 결정을 변경했다. GitHub Actions는 중단 상태로 두고 로컬에서 검증했다.

- 한국어 Windows 11 Pro x64에서 .NET SDK 10.0.401, 기존 잠금 파일과 로컬 패키지, Node.js 26.10.0, Prettier 3.9.6, WebView2 156.0.4314.58을 사용했다. `scripts/build.ps1`의 Release 빌드 경고·오류 0개, Core **365/365**, 설치 목록 **3/3**, WPF 전체 검사를 통과했다. Linux에서 실패했던 6개도 Windows에서 통과했다.
- WPF의 한 줄 JSON 460,001자(객체 5,000개)를 55,002줄로 정렬하고 편집 버퍼를 교체하는 데 첫 빌드에서는 35 ms, 격리 설치본에서 226 ms, 표시 수정 후 재빌드에서 39 ms가 걸렸다. 각 1회 측정으로 화면 표시 시간과 붙여넣기는 제외한다. 편집·Esc 취소, 선택 정렬, 한 번의 실행 취소, 200만 줄 검색과 100 MiB 파일 열기·저장·복원을 확인했다.
- 사용자별 설정에 테스트 데이터를 남기지 않도록 분리했다. 설치한 앱에서 Ctrl+Shift+P로 출력 대상을 바꾸고 Microsoft Print to PDF로 인쇄했다. 직접 저장한 A4 PDF와 비교해 한글·표·마지막 줄을 확인했다. 선택한 한 줄만 따로 저장했고 WPF에서 여러 쪽 PDF의 재열기와 저장 충돌 거부도 검사했다.
- WPF 검사에서 가로 스크롤 반영 시점, 줄 이동 후 검색창 닫기, 설정 검사 대상과 직사각형 복사 기댓값을 바로잡았다. `scripts/update-screenshots.ps1`로 [기능 안내](FEATURES.md)에 사용할 Windows 화면 28개를 갱신했다. WebView2 본문은 브라우저에서 직접 캡처했다.
- 일반 설치본을 새로 설치해 실행했다. 별도 이름의 설치본은 Windows에서 `scripts/package.ps1 -SmokeInstaller`로 생성한 뒤 `scripts/test-installer.ps1 -PreviousSmokeInstaller artifacts\installer\wText-1.9.2-win-x64-setup-smoke.exe`로 검사했다. 이전 버전은 1.9.2 게시 폴더에서 만든 격리 설치본이다. 업그레이드·설치 폴더의 WPF 실행·바로가기 선택 유지·잠긴 DLL과 실행 중 앱 보호·잔여물 복구·제거와 사용자 파일 보존을 확인했다. 재설치 1회는 1.16초가 걸렸으며 변경 없는 `msedge.dll`을 다시 쓰지 않았다.
- 첫 설치 검증 후 미리보기 형식 선택란에 내부 객체 이름이 표시되는 문제를 발견했다. 공통 선택란 템플릿에 항목 표시 규칙을 연결하고 닫힌 상태의 ‘자동’ 표시 검사를 추가했다. Windows 빌드와 전체 검사를 다시 통과하고 Markdown·HTML 화면을 갱신했다.
- VM에 물리 프린터를 연결하지 않았다. 실제 종이 출력·프린터별 설정, 다양한 DPI와 한글 IME 조합 입력, Windows 10은 별도 검증 대상이다.

## 1.10.0 초기 로컬 검토 기록 (2026-12-22)

편집기 원문·선택한 원문·문서 미리보기를 인쇄하거나 PDF로 저장한다. 한 줄 JSON 정렬을 개선하고 선택한 JSON만 정렬하는 명령을 추가했다. [사용법](FEATURES.md#인쇄와-pdf-저장-1100)과 [개발·검증 방법](DEVELOPMENT.md#인쇄pdf-저장과-json-정렬-검증-1100)을 함께 갱신했다. 초기 검토 시점의 공개 버전은 [1.9.2](https://github.com/parkhw328/wook-text/releases/tag/v1.9.2)였다.

### 빌드 및 검사

- `32727bcade7536bd69067c9644a29ac10018b4eb` 위 **미커밋 작업 트리**를 Linux에서 .NET SDK 10.0.401로 빌드했다. 정보 버전은 기준 커밋을 포함한다. 잠금 파일과 로컬 캐시를 사용했고 이 빌드에서는 NuGet 감사 조회를 껐다. Git 커밋·푸시·태그·GitHub 릴리스·CI 실행은 하지 않았다.
- Core는 **365개 중 359개 통과**했다. 변경 전 343개 중 337개가 통과했고, 작업 폴더 경로·숨김·정렬과 설정/세션 파일 잠금 관련 기존 6개 실패가 동일하다. 추가한 22개는 모두 통과했다. 정렬·들여쓰기·미리보기·PDF·F1 묶음 104개, 비UI 정렬 예제 12종, 설치 목록 검사 3개도 통과했다. 앱 및 WPF 검사 프로젝트의 Windows 대상 Release 빌드는 경고·오류 0개다.
- 520,001자의 한 줄 JSON 배열을 일반 텍스트로 예열 후 각 5회 정렬했다. 최종 중앙값은 구버전 Prettier 경로 **316.49 ms**, .NET 경로 **3.00 ms**다. 먼저 수행한 비교까지 포함한 중앙값 범위는 각각 300.24~326.69 ms와 3.00~12.71 ms다. Linux Node.js 26.15.1과 고정 Prettier 3.9.6을 사용했다. Windows 배포본의 Node.js는 26.10.0이다. 이 수치는 정렬 함수만 측정한 값이다. AvalonEdit 버퍼의 교체·실행 취소도 별도로 확인했다.
- Linux Chromium 151에서 실제 출력용 HTML과 콘텐츠 보안 정책으로 A4 PDF 9개를 만들었다. 원문·Markdown·HTML·SVG·JSON·XML·CSV·긴 코드·여러 쪽 문서를 저장 경로로 내보내 PDFium으로 다시 열었다. 한글과 태그의 문자 표시, 500자 연속 문자열, 5쪽 문서 끝을 확인했다.

### 로컬 패키지

초기 검토판 두 파일과 `SHA256SUMS.txt`는 `artifacts/verification/1.10.0/rc/distribution/`에 따로 보관했다. Windows x64 자체 포함 게시와 NSIS 3.13을 사용했다.

| 파일 | 바이트 | SHA-256 |
| --- | ---: | --- |
| `wText-1.10.0-win-x64-setup.exe` | 436,948,989 | `cf264980f6189e4d2557db2130a21ed55406ce72661ec3197eeda8065f420f97` |
| `wText-1.10.0-win-x64-portable.zip` | 438,451,116 | `b0d2adc9871c984118f1a239706cc570c34e54349d22c5dad654ea8cde6157fa` |

앱·설치 파일 버전 1.10.0.0과 SHA-256, ZIP CRC·전체 802개 파일의 게시 폴더 일치, WebView2 원본 257개, PDFium·WebView2Loader, 라이선스·변경 이력·내장 F1 설명서, PDF 작업 프로세스 진입점을 확인했다. 검증 자료는 `artifacts/verification/1.10.0/`의 `test-summary.json`, `benchmark-final.log`, `render-check.log`, `windows-build.log`, `publish.log`, `metadata-check.log`, `package-linux.log`, `package-verification.json`, `source-manifest.json`과 `document-check.json`에 보관한다.

### 초기 검토 시점의 미실행 항목

Linux에서 WPF와 Windows WebView2를 실행할 수 없어 실제 입력·한글 IME·DPI·정렬 체감 성능, 인쇄 창·프린터·직접 PDF 저장, 설치·업그레이드·제거는 검증하지 않았다. Windows에서 `scripts/build.ps1`과 격리 설치 검사를 실행하고 `print-source.png`·`print-preview.png`의 본문과 조작부를 확인한 뒤 문서에 반영한다. 기존 Windows 이미지는 그대로 두었다. 공개 요청이 있으면 확정 커밋에서 다시 패키징하고 공개 파일을 검증한다.

## 1.9.2 공개 배포 상태 (2026-12-02)

사용자가 들여쓰기 가이드 개선의 커밋·푸시·릴리스를 명시적으로 요청했다. 아래 미공개 유지 결정을 변경하고 [wText 1.9.2](https://github.com/parkhw328/wook-text/releases/tag/v1.9.2)를 최신 정식 릴리스로 공개했다. 소스·공개 다운로드는 **1.9.2**이며 실제 Windows 실행 미검증과 CI 중단은 유지한다. 공개 요청을 Windows 가독성·동작 확인으로 확대하지 않는다.

- 변경: 기본 회색 들여쓰기 가이드와 현재 블록의 밝고 굵은 주황색 지속 강조를 추가했다. 공백/탭·빈 줄을 반영하고 보기 메뉴·설정에서 전환·저장한다. 본문·선택·실행 취소는 유지하며 제한된 화면 주변만 조회한다. 대용량 모드·PDF와 자동 줄바꿈의 이어진 화면 행에는 표시하지 않는다.
- 소스·바이너리 빌드 커밋과 태그 대상: `9a84ae8bbebcc5a58c9a81d2a3ae0eaf56cf55c2` (`Add indentation guides and active block highlighting`). 확정 커밋에서 다시 게시·패키징했고 앱·Core assembly 정보 버전에 같은 커밋을 확인했다. 공개 확인 후 README·기능/배포·요구사항 기록은 별도 문서 커밋으로 갱신한다.
- 검증: 앞서 검사한 코드·테스트·내장 설명서·도구 등 **215개 입력 파일**이 확정 소스와 일치한다. Linux Core **343개 중 337개 통과, 기존 환경 의존 실패 6개 동일**, 신규 **23개 전부 통과** 결과를 연결한다. 공개 커밋의 앱·WPF 검사 프로젝트 Windows 대상 Release 컴파일도 **경고·오류 0개**다. 실제 WPF 실행이나 체감 성능 검증을 뜻하지 않는다.
- 패키지: `artifacts/distribution/wText-1.9.2/` 및 공개 릴리스에 설치 EXE **436,939,505 bytes**, 무설치 ZIP **438,441,712 bytes**, `SHA256SUMS.txt`를 제공한다. Linux 교차 게시·NSIS 3.13 생성이다. ZIP CRC·802개 파일·WebView2 257개 원본 파일·PDFium/WebView2Loader·라이선스·CHANGELOG·내장 설명서와 앱/설치 버전 **1.9.2.0**을 확인했다.
- 업로드 검증: 공개 첨부 3개를 다시 내려받아 크기·SHA-256·체크섬 파일 원문을 로컬 배포본과 대조했고 GitHub asset digest도 전부 일치했다. EXE SHA-256은 `e147839e8fd5cdaea474bcc3ac2a93e774dc6aebf0a5faeedb707b589994dc27`, ZIP은 `2d6669c1d52886917bb43f8839f5f462958755f24e8be7e5ac78b714282aff1f`이다. README 소개·EXE·ZIP·체크섬 링크를 1.9.2로 갱신했다.
- 근거: `artifacts/verification/1.9.2/release/`의 `validation-reuse.json`, Core TRX·기존 실패 대조 요약, `windows-build.log`, `publish.log`, `metadata-check.log`, `package-linux.log`, `source-manifest.json`, `package-verification.json`, `published-release.json`, `upload-verification.json`. 아래 검토본의 크기·해시·미커밋 기록과 구분한다.
- 남은 Windows 검증: 실제 가독성·키보드/마우스·한글/IME·DPI·선택/검색 강조·스크롤/탭 전환, 전체 WPF 실행과 새 화면, 설치/업그레이드/제거. `indentation-guides.png`·`indentation-guides-small.png`는 생성 검사만 준비했고 실제 화면은 미촬영이다. 기존 이미지를 새 검증으로 표시하지 않으며 CI는 실행하거나 재개하지 않았다.

## 1.9.2 공개 전 로컬 검토 기록 (2026-12-02)

검은 화면에서 JSON 등의 들여쓰기 위치를 쉽게 구분하도록 소스·로컬 검토 버전 **1.9.2**를 준비했다. 기본 회색 가이드와 현재 들여쓰기 블록의 밝고 굵은 주황색 지속 강조, 보기 메뉴·설정의 표시 전환/저장을 추가했다. 이 검토 당시 공개 다운로드는 **1.9.1**이었으며 커밋·푸시·공개 릴리스·CI 재개 지시는 없었다. 아래 크기·해시·미커밋 기록은 공개 전 검토본의 이력이다.

- 구현: 공백·탭 너비와 빈 줄의 들여쓰기를 반영한다. 현재 블록은 화면 주변의 들여쓰기 기반 추정이며 문법/괄호 검사가 아니다. 제한된 선행 공백 조회와 기존 글자 레이아웃을 사용하고 본문·선택·실행 취소는 유지한다. 자동 줄바꿈의 이어진 화면 행·대용량 문서·PDF에는 표시하지 않는다.
- Core: **343개 중 337개 통과, 실패 6개**. 신규 가이드/설명서 검사 **23개 전부 통과**. 실패 이름은 1.9.1의 Windows 자연 정렬·경로·숨김 속성·파일 잠금 환경 의존 실패와 정확히 일치한다. `artifacts/verification/1.9.2/core-tests.trx`·`test-summary.json`에 결과와 대조를 보존한다.
- Windows 대상: 앱·WPF 검사 프로젝트 Release 교차 컴파일 **경고·오류 0개**. `IndentationGuideChecks`는 실제 선 좌표·현재 블록/빈 줄·글꼴/확대·비례 글꼴의 빈 줄 정렬·공백 표시·CR/LF/CRLF·자동 줄바꿈·가로 스크롤·메뉴/설정·본문/선택/실행 취소와 리소스 정리를 검사하도록 준비했다. `LargeFileChecks`에 편집 중 대용량 전환·설정 변경·작은 문서로 다시 읽을 때 가이드 제한/복원을 포함한다. 이 검사는 Linux에서 실행하지 않았다.
- 문서/화면: README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙/요구사항·CHANGELOG를 갱신했다. `indentation-guides.png`·`indentation-guides-small.png`의 Windows 화면 생성 검사만 준비했으며 실제 화면은 미촬영이다. 기존 Windows 이미지를 새 가이드의 검증 화면으로 표시하지 않는다.
- 패키지: `artifacts/distribution/wText-1.9.2/`에 설치 EXE **436,939,943 bytes**, 무설치 ZIP **438,442,133 bytes**, `SHA256SUMS.txt` 생성 완료. ZIP CRC·802개 파일의 publish 일치, 고정 WebView2 257개 원본 파일·PDFium/WebView2Loader·라이선스·CHANGELOG·내장 설명서와 앱/설치 버전 **1.9.2.0**을 확인했다. EXE SHA-256은 `746d4b1270cd47c31f15fb205cc7a278421f57864e65f8b905c471b703a336cc`, ZIP은 `4124bc799a26dcf0d85a540461e17e74c1045dc644644e5536863e8135051437`이다. Linux 교차 게시·NSIS 컴파일이며 Windows 설치 성공을 뜻하지 않는다.
- 근거: `artifacts/verification/1.9.2/`의 Core TRX·기존 실패 대조 요약, `windows-build.log`, `publish.log`, `metadata-check.log`, `package-linux.log`, `package-verification.json`, `source-manifest.json`, `document-check.json`. 문서 상대 링크·제목 62개와 추적/신규 파일 공백을 확인했다. 패키지 생성 뒤 검증 결과만 덧붙인 문서와 빌드 입력을 구분해 기록한다.
- 소스: 기반 HEAD `c0fe8de8c591e6af71a7e8ec54951ffe1b6a4378`의 **미커밋 작업 트리**. assembly 정보 버전의 커밋은 기반 HEAD를 뜻하며 수정 소스 자체의 확정 커밋이 아니다. 실제 빌드 입력은 버전별 `source-manifest.json`으로 기록한다.
- 남은 Windows 검증: 새 가이드의 실제 가독성·한글/IME·DPI·줄바꿈·선택/검색 강조와의 겹침·키보드/마우스/탭 전환, 기본/최소 창 화면, 설치/업그레이드/제거. Windows에서 `scripts/build.ps1`, `scripts/update-screenshots.ps1`, 격리 설치 검사를 수행해야 한다. CI 중단은 유지한다.

## 1.9.1 공개 배포 상태 (2026-12-02)

사용자가 검색 지연 수정의 커밋·푸시·새 버전 릴리스를 명시적으로 요청했다. 아래 미공개 유지 결정을 변경하고 [wText 1.9.1](https://github.com/parkhw328/wook-text/releases/tag/v1.9.1)을 최신 정식 릴리스로 공개했다. 소스·공개 다운로드는 **1.9.1**이다. 공개 요청은 사용자 환경에서의 성능 개선 확인을 뜻하지 않으며 실제 Windows 실행 미검증과 CI 중단을 유지한다.

- 변경: 한 줄 JSON·대량 로그의 검색을 150ms 유휴 후 불변 스냅샷·취소 가능한 백그라운드 청크 처리로 전환했다. 문자 버퍼와 완료 결과를 재사용하며 본문을 다시 조판하지 않는 화면 범위 배경 강조를 적용한다. 10,000개 초과 시 전체 강조·정확한 개수·일괄 편집을 안내와 함께 제한하고 이전/다음·개별 바꾸기는 유지한다.
- 소스·바이너리 빌드 커밋과 태그 대상: `9f74e326af3165de0aa9f3598284aea0143b1f3b` (`Improve search responsiveness for large JSON and logs`). 확정 커밋에서 다시 게시·패키징했고 앱·Core assembly 정보 버전에 같은 커밋을 확인했다. 공개 확인 후 README·기능/배포·요구사항 기록은 별도 문서 커밋으로 갱신한다.
- 검증: 검토 때 검사한 코드·테스트·내장 설명서·도구 등 **210개 입력 파일**이 확정 소스와 일치한다. Linux Core **320개 중 314개 통과, 기존 환경 의존 실패 6개 동일**, 신규 **28개 전부 통과** 및 앱·WPF 검사 프로젝트 Windows 대상 Release 컴파일 **경고·오류 0개** 결과를 연결한다. 520만 자 한 줄 JSON·200만 줄 로그의 비UI 측정은 아래 검토 기록과 같으며 Windows 체감 성능을 뜻하지 않는다. 공개 빌드·패키지·버전/커밋/내장 설명서는 다시 확인했다.
- 패키지: `artifacts/distribution/wText-1.9.1/` 및 공개 릴리스에 설치 EXE **436,933,868 bytes**, 무설치 ZIP **438,436,372 bytes**, `SHA256SUMS.txt`를 제공한다. Linux 교차 게시·NSIS 3.13 생성이며 Windows 설치 성공을 뜻하지 않는다. ZIP CRC·802개 파일·WebView2 257개 원본 파일·PDFium/WebView2Loader·라이선스·CHANGELOG·내장 설명서와 버전 **1.9.1.0**을 확인했다.
- 업로드 검증: 공개 첨부 3개를 다시 내려받아 크기·SHA-256·체크섬 파일 원문을 로컬 배포본과 대조했고 GitHub asset digest도 전부 일치했다. EXE SHA-256은 `b9c65533b8976fb457abca191200b3d1aa1ca753e712bf71e7f0b61bf3282cb5`, ZIP은 `9670aaf5269ac24e842cab9936eaf95d7d671578afb29bc60119bcbb37039271`이다. 최신 정식 공개 상태를 확인하고 README의 소개·EXE·ZIP·체크섬 링크를 1.9.1로 갱신했다.
- 근거: `artifacts/verification/1.9.1/release/`의 `validation-reuse.json`, Core TRX·기존 실패 대조 요약, `publish.log`, `metadata-check.log`, `package-linux.log`, `source-manifest.json`, `package-verification.json`, `published-release.json`, `upload-verification.json`. 검토 당시 재현·Windows 컴파일·formatter 로그는 상위 `1.9.1/`에 보존하며 공개 소스 확인 기록으로 연결한다. 아래 미커밋 검토본의 패키지 크기·해시와 구분한다.
- 남은 검증: 실제 사용자 파일의 Windows 붙여넣기·검색/스크롤 체감·메모리, 전체 WPF 실행·클립보드·IME·DPI·새 강조의 구문 색상/선택/개행/자동 줄바꿈·설치/업그레이드/제거. `search-large-json.png`·`search-million-line-log.png`는 생성 검사만 준비했고 실제 화면은 미촬영이며 기존 이미지를 새 검증으로 표시하지 않는다. CI는 재개하거나 실행하지 않았다.

## 1.9.1 공개 전 로컬 검토 기록 (2026-12-02)

한 줄 JSON을 붙여넣은 뒤 찾기를 사용할 때 심하게 버벅이고 수백만 줄 로그도 같다는 신고에 대응했다. 당시 소스·로컬 검토 버전은 **1.9.1**, 공개 다운로드는 **1.9.0**이었다. 아래 크기·해시·미커밋 소스 기록은 공개 전 검토본의 이력이며 이 단계에서는 커밋·푸시·공개 릴리스 요청이 없었다. CI 중단은 유지했다.

- 수정: 150ms 유휴 후 스냅샷의 백그라운드 청크 검색, 작업별 문자 배열 재사용으로 로그 전체 스캔의 반복 문자열 할당 제거, 완료 결과 재사용, 긴 줄을 분할·재조판하지 않는 화면 범위 배경 강조와 가로 결과 이동. 10,000개 초과 시 전체 강조·정확한 개수·일괄 편집을 안내와 함께 중지하고 이전/다음·개별 바꾸기는 유지한다. 검색 중·오래된 결과로 일부 항목만 바꾸지 않으며 일반 문서의 자동 복구 정책은 유지한다.
- 재현: 실제 고정 AvalonEdit 6.3.1.120의 비UI `TextDocument`에서 한 줄 JSON **5,200,014자**를 구성했다. 따옴표 검색의 기존 경로는 **1,200,002개** 결과, **37,577,944 bytes** 할당(16.34ms)이었고 변경 경로는 **10,000개**에서 집계를 제한하고 **131,624 bytes** 할당(2.84ms)이었다. 20회 다음 찾기의 같은 마지막 위치를 확인했고 200만 줄·43,999,992자 로그 끝 탐색도 통과했다. 로그 검색의 추가 할당은 기존 **176,076,392 bytes**, 버퍼 풀 재사용 후 **192 bytes**였으며 예약된 문자 버퍼(최대 256 KiB)나 전체 문서 메모리를 포함하지 않는다. 단일 Linux 프로세스 측정으로 Windows 붙여넣기·조판·렌더링 체감이나 보장 성능을 뜻하지 않는다. 드문 검색어 전체 스캔은 여전히 본문 길이에 비례한다.
- Core: **320개 중 314개 통과, 실패 6개**. 1.9.0 TRX의 Windows 경로·숨김 속성·파일 잠금 관련 실패 6개와 정확히 같다. 새 검색/캐시 대상/설명서 회귀 검사 **28개 전부 통과**. 전체 결과는 `artifacts/verification/1.9.1/core-tests.trx`와 `test-summary.json`에 보존한다.
- Windows 대상: 앱·WPF 검사 프로젝트 Release 컴파일 **경고·오류 0개**를 확인했다. `SearchPerformanceChecks`는 실제 클립보드 한 줄 JSON·VisualLine 재사용·입력 처리·빠른 조건 변경·가로 이동·일괄 편집 보호·편집/탭/닫기 취소 및 실제 200만 줄 로그 검색 중 heartbeat를 검사하도록 추가했다. 실제 Windows 실행은 Linux 환경에서 미실행이며 `scripts/build.ps1`에서 확인해야 한다.
- 문서/화면: README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙/요구사항·CHANGELOG를 갱신했다. 새 화면 `search-large-json.png`·`search-million-line-log.png`는 Windows 생성 검사만 준비했고 미촬영이다. 기존 이미지를 이번 검증으로 표시하지 않는다.
- 패키지: `artifacts/distribution/wText-1.9.1/`에 설치 EXE **436,934,123 bytes**, 무설치 ZIP **438,436,619 bytes**, `SHA256SUMS.txt`를 생성했다. ZIP CRC·802개 파일의 publish 일치, 고정 WebView2 257개 파일·PDFium/WebView2Loader 원본·라이선스·CHANGELOG·내장 설명서, 앱/설치 버전 **1.9.1.0**과 SHA-256을 확인했다. EXE SHA-256은 `b95c6fa2ca2d0d8afe43c883670f6bf21fac8c1b1f4df09bb84c02970e88186a`, ZIP은 `261dfb96c7d1e24b14d017fb3fdfe1cde8b24d8f8bdd5f847ec98b4a2576b30b`다. Linux 교차 게시·NSIS 컴파일은 Windows 설치/실행 성공을 뜻하지 않는다.
- 소스/근거: 기반 HEAD `f64edc32aac54a46a92fe2047f84752cb84e0952`의 **미커밋 작업 트리**에서 빌드했다. assembly 정보 버전의 커밋은 이 기반 HEAD이며 수정 코드를 해당 커밋 자체로 오인하지 않는다. 실제 입력 해시는 `artifacts/verification/1.9.1/source-manifest.json`, 재현 소스/결과는 `search-repro/`·`search-repro-pooled.json`, 전체 검사·빌드·게시·패키징·메타데이터·무결성 로그는 같은 검증 폴더에 보존한다. 변경 C# whitespace formatter, 상대 링크 58개·새 제목 링크와 추적/새 파일 공백 검사도 통과했다. 커밋·푸시·GitHub 첨부 업로드는 수행하지 않았다.

남은 Windows 검증: 사용자 한 줄 JSON·실제 수백만 줄 로그에서 타이핑/붙여넣기/검색/가로·세로 이동 체감과 메모리, 전체 WPF 검사·새 강조의 구문 색상/선택/개행/자동 줄바꿈·한글 IME·DPI·새 화면, 설치·업그레이드·제거. 기존 파일 열기 256 MiB·200만 줄·한 줄 100,000자 등의 한도는 유지하며 무제한 크기를 지원한다고 표시하지 않는다.

## 1.9.0 공개 배포 상태 (2026-12-01)

사용자가 비교 본문 복사와 문서 탭 메뉴 변경을 확인하고 커밋·푸시·릴리스 배포를 명시적으로 요청했다. 아래 미공개 유지 결정을 변경하고 [wText 1.9.0](https://github.com/parkhw328/wook-text/releases/tag/v1.9.0)을 최신 정식 릴리스로 공개했다. 소스·공개 다운로드는 **1.9.0**이다. 사용자 확인은 자동 Windows WPF·새 화면·설치 검증 완료를 뜻하지 않으며 CI 중단은 계속 유지한다.

- 변경: 비교 결과의 줄 번호·변경 기호를 선택 불가 영역으로 분리하고 원문 본문 복사를 제공한다. 문서 탭 우클릭에서 열기·저장·다시 불러오기·파일 위치/경로 복사와 여러 탭 닫기를 제공하며 취소·저장 실패 시 중단한다.
- 소스·바이너리 빌드 커밋과 태그 대상: `56da5a4cee7194d75bed9a410136beed184d6209` (`Fix comparison copying and add document tab actions`). 확정 커밋에서 다시 게시·패키징했고 앱·Core assembly 정보 버전에 같은 커밋을 확인했다. README·기능/배포 기록은 공개 확인 후 별도 문서 커밋으로 갱신한다.
- 검증: 검토 때 검사한 코드·테스트·내장 설명서·도구 등 205개 입력 파일이 확정 소스와 일치한다. Linux Core **292개 중 286개 통과, 기존 환경 의존 실패 6개 동일**, 신규 비교/설명서 검사 **12개 전부 통과**와 앱·WPF 검사 프로젝트의 Windows 대상 Release 컴파일 **경고·오류 0개** 결과를 유지한다. 공개 빌드·패키지와 버전/커밋/내장 설명서는 다시 확인했다. 실제 Windows WPF·클립보드·IME·DPI·탐색기·새 화면·설치/업그레이드/제거 실행은 미검증이다.
- 패키지: `artifacts/distribution/wText-1.9.0/` 및 공개 릴리스에 설치 EXE **436,929,350 bytes**, 무설치 ZIP **438,432,270 bytes**, `SHA256SUMS.txt`를 제공한다. Linux 교차 게시와 NSIS 3.13 생성이며 Windows 설치 성공을 뜻하지 않는다. ZIP CRC·802개 파일·WebView2 257개 원본 파일·PDFium/WebView2Loader·라이선스·CHANGELOG·내장 설명서와 버전 **1.9.0.0**을 확인했다.
- 업로드 검증: 공개 첨부 3개를 다시 내려받아 크기·SHA-256과 체크섬 파일 원문을 로컬 배포본과 대조했다. GitHub asset digest도 전부 일치했다. EXE SHA-256은 `a4c130e43467236dc40112e5b2426d291e7a1cb4cd86576c691681037005d015`, ZIP은 `788119e67abefc8a9519ae032dddf01553cadb1402c7e4d64cd0ac6dc4ea5eb4`다. 최신 정식 공개 상태를 확인하고 README의 EXE·ZIP·체크섬 링크를 1.9.0으로 갱신했다.
- 근거: `artifacts/verification/1.9.0/release/`의 `validation-reuse.json`, Core TRX·요약/기존 실패 대조, `publish.log`, `metadata-check.log`, `package-linux.log`, `source-manifest.json`, `package-verification.json`, `published-release.json`, `upload-verification.json`. 검토 당시 Windows 컴파일·formatter 로그는 상위 `1.9.0/`에 보존하며 공개 소스 확인 기록으로 연결한다. 공개 전 검토본의 크기·미커밋 소스 이력은 아래와 구분한다.

## 1.9.0 공개 전 로컬 검토 기록 (2026-12-01)

비교 결과의 본문 복사와 문서 탭 우클릭 요청을 반영한 소스·로컬 패키지를 **1.9.0**으로 준비했다. 당시 공개 다운로드는 **1.8.2**를 유지했으며 이 검토 단계에서 커밋·푸시·공개 릴리스·CI 실행은 하지 않았다. 아래 크기·해시와 미커밋 소스 기록은 공개 전 검토본의 이력이며 최종 공개 패키지 기록과 구분한다.

- 비교: 줄 번호·변경 기호를 선택 불가 여백으로 분리하고 일반 선택 복사는 원문 위치를 사용한다. 좌우 정렬용 가상 행을 제외하고 실제 부호·숫자·빈 줄·탭·CRLF/LF/CR을 유지한다. 직사각형 선택과 텍스트/HTML 클립보드, 결과 우클릭 복사·모두 선택을 지원한다.
- 탭: 새 문서·열기·저장·다른 이름으로 저장·다시 불러오기, 파일 위치 열기·전체 경로/파일명 복사, 현재/다른/오른쪽/모든 탭 닫기. 우클릭한 문서를 대상으로 기존 저장 확인을 공유하며 여러 탭 닫기는 취소·저장 실패 시 중단한다. 경로 없는 문서의 파일 작업을 비활성화하고 삭제된 파일은 기존 상위 폴더로 안내한다. 메뉴를 탭별로 만들어 닫힌 대용량 버퍼가 공유 스타일을 통해 유지되지 않게 했다.
- Linux Core: **292개 중 286개 통과, 기존 환경 의존 실패 6개 동일**. 신규 비교 선택 매핑 **10개**와 F1 검색 **2개 전부 통과**. 이전 `1.8.2/core-tests.trx`와 실패 이름 6개를 대조했으며 Windows 경로·자연 정렬·숨김 속성·파일 잠금 관련 항목이다. 저장·인코딩·대용량·PDF 기존 검사도 포함한다.
- Windows 대상: 앱·WPF 검사 프로젝트 Release 컴파일 **경고·오류 0개**. 실제 라우팅 이벤트·양쪽/부분/직사각형 클립보드·원문 보존·글꼴 변경, 탭 대상/새 문서 포커스/저장/다시 불러오기/경로 복사/여러 탭 닫기 중 취소·저장 충돌과 PDF 메뉴 검사를 추가했다. Linux에서는 WPF 검사를 실행하지 않았다. Explorer 요청 인수 검사도 실제 탐색기 프로세스 실행과 구분한다.
- 문서/화면: README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙/요구사항·CHANGELOG와 버전을 갱신했다. `document-tab-menu.png`, `comparison-copy.png` 생성 검사와 갱신 목록을 추가했으며 새 실제 Windows 화면은 미촬영이다. 기존 Windows 이미지를 새 검증 자료로 사용하지 않는다.
- 패키지: `artifacts/distribution/wText-1.9.0/`에 `wText-1.9.0-win-x64-setup.exe` **436,930,047 bytes**, `wText-1.9.0-win-x64-portable.zip` **438,432,920 bytes**, `SHA256SUMS.txt`. Windows x64 자체 런타임 포함 게시, 공식 고정 ZIP 체크섬을 확인한 NSIS 3.13의 동일 버전 POSIX 컴파일러로 생성했다. Windows `package.ps1`과 동일한 `PublishTrimmed=false`, `DebugType=None`, `DebugSymbols=false`를 적용했다.
- 무결성: ZIP CRC·802개 파일의 publish 일치, WebView2 고정 런타임 257개 파일·PDFium/WebView2Loader 원본·라이선스/CHANGELOG·내장 설명서·앱/설치 버전 **1.9.0.0**·EXE/ZIP SHA-256을 확인했다. 설치 소유 목록은 현재 802개·누적 804개다. Linux 패키지 생성은 Windows 설치/실행 성공을 뜻하지 않는다.
- 빌드 소스: 기반 HEAD `d2d5b9b0e57bbcff7d7d6024a788e81356930082`의 **미커밋 작업 트리**. 기존 로컬 정리·DRM 조사 문서 변경도 보존했다. 전체 소스 해시와 검증 로그는 `artifacts/verification/1.9.0/`의 `source-manifest.json`, `core-tests.trx`, `test-summary.json`, `failure-comparison.json`, `windows-build.log`, `format.log`, `build-commands.json`, `publish.log`, `package-linux.log`, `metadata-check.log`, `package-verification.json`, `document-check.json`에 있다. 변경 C# whitespace formatter, 문서 상대 링크 55개·새 제목 링크, 추적/새 파일 공백 검사를 확인했다.

남은 Windows 검증: 실제 드래그/키보드 선택·역방향/직사각형 선택·외부 프로그램 붙여넣기, 확대·DPI·스크롤 정렬과 변경 강조, 문서 탭 마우스/키보드 메뉴·PDF/대용량 혼합 닫기·저장 취소·세션 복원, Windows 탐색기 파일 선택·UNC/없는 폴더 안내, 두 새 화면 촬영, 설치·업그레이드·제거. 기존 `scripts/build.ps1` → 화면 확인/`scripts/update-screenshots.ps1` → 설치 검증 절차로 확인한다. CI 재개와 공개 배포는 별도 요청을 따른다.

## 1.8.2 공개 배포 상태 (2026-11-03)

사용자가 대용량 스크롤 문제가 어느 정도 해소됐다고 확인하고 Ctrl+G 등의 편의 기능 추가와 커밋·푸시·새 릴리스를 요청했다. [wText 1.8.2](https://github.com/parkhw328/wook-text/releases/tag/v1.8.2)를 최신 정식 릴리스로 공개했으며 소스·공개 다운로드는 **1.8.2**다. 줄·열 이동과 미공개 1.8.0~1.8.1의 대용량 로딩·메모리/스크롤 보정을 함께 배포했다. 사용자 확인은 자동 Windows 검증 완료로 확대하지 않으며 CI 중단은 계속 유지한다.

- 줄 이동: Ctrl+G/편집 메뉴에서 줄 또는 줄:열 입력, 현재 위치/전체 줄 수, 형식·범위 안내, Enter 이동과 Esc·취소·X의 위치 보존을 제공한다. 대상 줄만 조회하고 본문·실행 취소·미저장 상태를 보존한다. 검색/대기 휠 작업을 취소하며 PDF에서는 비활성화한다.
- Linux Core: **280개 중 274개 통과, 기존 환경 의존 실패 6개 동일**. 줄 이동 형식·경계·빈 문서·끝 위치·정수 범위·과대 붙여넣기·200만 줄 단일 조회와 F1 검색 **26개 신규 검사 전부 통과**. 이전 대용량 읽기/저장·검색·세션·스크롤 검사도 포함한다.
- Windows 대상: 앱과 WPF 회귀 프로젝트 Release 컴파일 **경고·오류 0개**. Ctrl+G 바인딩·실제 메뉴 명령·찾기 입력 중 호출·오류/취소·개행/자동 줄바꿈·실행 취소 보존·100 MiB 끝 이동·PDF 비활성화를 검사하도록 작성했다. Linux에서 실제 WPF·IME·DPI·입력·화면·설치 실행은 수행하지 않았다.
- 문서/화면: README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙/요구사항·CHANGELOG를 갱신했다. `go-to-line.png`와 기존 `large-file.png`의 Windows 생성 검사를 준비했으며 새 실제 화면은 미촬영이다.
- 소스·바이너리 빌드 커밋과 태그 대상: `3d802cf89dbc44c622657e5218a6a3599ba17c80` (`Add large-file support and Ctrl+G navigation`). 앱·Core assembly의 정보 버전에도 같은 커밋을 확인했다. 공개 확인 후 README·배포/요구사항 기록만 별도 문서 커밋으로 갱신한다.
- 패키지: `artifacts/distribution/wText-1.8.2/` 및 공개 릴리스에 설치 EXE **436,924,501 bytes**, 무설치 ZIP **438,427,766 bytes**, `SHA256SUMS.txt`를 제공한다. ZIP CRC·802개 파일의 publish 일치·고정 WebView2 257개 파일/PDFium·WebView2Loader 원본·내장 설명서/CHANGELOG·라이선스·EXE/설치 버전 **1.8.2.0**·SHA-256을 확인했다. Linux 교차 게시·NSIS 생성이며 Windows 설치 성공을 뜻하지 않는다.
- 업로드 검증: 공개 첨부 3개를 다시 내려받아 크기·SHA-256과 체크섬 파일 원문을 로컬 배포본과 대조했다. GitHub 제공 asset digest도 전부 일치했다. 최신 정식 공개 상태를 확인하고 README의 EXE·ZIP·체크섬 링크를 1.8.2로 갱신했다.
- 근거: `artifacts/verification/1.8.2/`의 Core TRX·test-summary.json·failure-comparison.json, Windows 빌드/게시/패키징 로그, metadata-check.log·source-manifest.json·package-verification.json·published-release.json·upload-verification.json. 이전 실패 비교는 1.8.1 TRX를 사용한다. 새 C# 파일 whitespace formatter, 상대 링크 53개·신규 제목 링크와 diff 공백 검사도 통과했다. 미공개 검토본의 이력은 아래에 보존한다.

## 1.8.1 로컬 검토용 준비 (2026-11-03, 미공개)

대용량 파일을 아래로 스크롤할 때 끊긴다는 추가 신고에 대응한 소스·검토 버전은 **1.8.1**이다. 앞선 1.8.0 로딩·메모리 보호를 포함한다. 공개 다운로드는 **1.7.2**이며 커밋·푸시·공개 릴리스와 CI 재개는 수행하지 않았다.

- 구현: 대용량에서 URL·이메일 자동 링크 검사를 중지한다. 휠 입력은 16ms 간격으로 한 목표 위치에 적용하며 고해상도 delta·Windows 줄/페이지 설정·끝에서 반전을 유지한다. 키보드·클릭·커서/본문 변경·다른 위치 이동·탭 숨김/닫기·설정 변경은 대기 이동을 취소한다. Ctrl+휠과 일반 문서의 기존 동작을 유지한다.
- 동작 변경: 대용량 스크롤바를 끌 때 본문은 놓은 위치에서 갱신한다. 안내 툴팁·F1·기능 안내에 기록했고 작은 파일로 다시 읽으면 자동 링크와 연속 스크롤을 복원한다. 자동 가상화·보이는 줄 재사용은 고정 AvalonEdit의 기존 구현을 사용한다. 원문·선택·커서·실행 취소를 바꾸는 별도 뷰를 만들지 않는다.
- Linux Core: **254개 중 248개 통과, 6개 실패**. 새 휠 누적·방향·경계·시스템 설정·취소·축소 검사 **10개 전부 통과**. 실패 이름은 1.8.0의 Windows 경로·숨김 속성·파일 잠금 관련 6개와 정확히 일치한다. 이전 100 MiB 읽기/저장·검색·세션 검사도 함께 실행했다.
- Windows 대상: 앱·WPF 검사 프로젝트 Release 컴파일 **경고·오류 0개**. `LargeFileScrollChecks`는 100 MiB URL/이메일 로그의 80개 휠 입력 합산과 위치 변경 횟수, 실제 템플릿의 지연 스크롤, 취소/최종 위치, 원문·선택·커서·실행 취소/재실행과 일반 문서 복원을 검사하도록 작성했다. **WPF 검사는 Linux에서 실행하지 않았다.** 실제 프레임 시간·체감 속도 개선률은 측정하지 않았다.
- 문서/화면: 버전·CHANGELOG·README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙·요구사항을 갱신했다. Windows 화면은 미촬영이며 기존 이미지를 새 검증 자료로 표시하지 않는다. 기존 `large-file.png` 검사에 변경한 스크롤 정책을 포함한다.
- 패키지: `artifacts/distribution/wText-1.8.1/`에 자체 런타임 포함 설치 EXE **436,922,002 bytes**·무설치 ZIP **438,425,229 bytes**·`SHA256SUMS.txt` 생성 완료. ZIP CRC·802개 publish 파일의 해시·고정 WebView2 257개 파일/PDFium·WebView2Loader 원본·내장 설명서/CHANGELOG/라이선스·EXE/설치 버전 **1.8.1.0**·배포 SHA-256을 확인했다. Linux 교차 게시와 NSIS 생성이며 Windows 설치 성공을 뜻하지 않는다.
- 근거: `artifacts/verification/1.8.1/`의 Core TRX·test-summary.json·failure-comparison.json, Windows 빌드·게시·패키징 로그, source-manifest.json·package-verification.json·change-scope.json. 기반 HEAD는 `9b7896b872f75523817a7298ed5e732991c9dff7`이며 바이너리는 미커밋 작업 트리에서 생성했다. 새 C# 파일 whitespace formatter, 문서 상대 링크 52개·신규 제목 링크와 diff 공백 검사도 통과했다. 자동 링크와 휠/스크롤바 경로의 근거는 [개발 안내](DEVELOPMENT.md#대용량-스크롤-181-준비)에 연결했다.

남은 Windows 검증: 사용자 100MB 로그와 긴 줄/혼합 한글에서 휠·고해상도 휠·터치패드·Ctrl+휠·드래그 선택·빠른 방향 전환·탭 전환/닫기·DPI별 응답성, WPF 회귀 실행과 실제 화면, 설치/업그레이드/제거. 이전 비UI 로딩 측정은 스크롤 성능 검증으로 사용하지 않는다.

## 1.8.0 로컬 검토용 준비 (2026-11-03, 미공개)

약 100MB 로그 로딩 중 자원 과다 사용·종료 신고에 대응한 소스와 검토 패키지는 **1.8.0**이다. 공개 다운로드는 **1.7.2**를 유지한다. 이번 작업은 커밋·푸시·공개 릴리스 전 작업 트리이며 CI를 실행하거나 재개하지 않았다.

- 구현: 작은 버퍼로 엄격하게 디코딩·검사·해시를 계산하고 작업 스레드에서 AvalonEdit 문서/행을 구성한다. 창 내 파일 읽기는 직렬화한다. 저장에는 불변 스냅샷 reader를 사용하며 원본 교체·외부 변경 차단을 유지한다. 파일 256 MiB, 본문 134,217,728자·2,000,000줄·한 줄 100,000자와 열기 중 창 합계 268,435,456자·4,000,000줄 한도를 적용한다.
- 대용량 모드: 파일 16 MiB / 본문 8,388,608자 / 100,000줄 중 하나에 도달하면 미리보기·미니맵·구문 강조·자동 줄바꿈·공백 표시·자동 분석·정렬·전체 검색 강조/일괄 편집을 제한한다. 일반 편집·저장·개별 바꾸기·취소 가능한 이전/다음 검색은 유지한다. 설정 변경·다시 불러오기·세션 복원·편집 중 증가에도 적용한다.
- 보관/갱신: 큰 본문은 자동 복구와 주기적 디스크 검사에서 제외하고 화면에 안내한다. 창 종료에는 저장/버리기/취소를 확인하며 경로·표시 위치만 세션 형식 3에 보관한다. 원본이 없으면 안내하고 빈 파일로 복원하지 않는다. 작은 미저장 문서는 기존대로 보관한다. 저장하지 않은 인코딩 변경을 버릴 때 디스크 인코딩으로 다시 열도록 구분해 기록한다. 강제 종료 시 대용량 미저장 변경은 복구되지 않는다.
- Linux Core: **244개 중 238개 통과, 6개 실패**. 기존 1.7.2 TRX의 Windows 경로·숨김 속성·파일 잠금 실패 이름과 정확히 일치한다. 새 **28개 검사 전부 통과**: 약 100 MiB 로그 스트리밍 읽기/저장 해시, 인코딩·CRLF·서로게이트 경계, 취소·크기/행/긴 줄 제한, 청크 검색·순환·조밀한 결과, 세션 형식과 설명서 검색. 파일 저장·인코딩 기존 검사도 통과했다.
- 비UI 실측: Linux에서 실제 `EditorFileLoader.cs`와 고정 AvalonEdit 6.3.1.120의 `TextDocument`를 사용했다. **105,676,800 bytes(100.8 MiB), 819,201줄**, 문서 구성 약 **845 ms**, 강제 GC 후 관리 메모리 **307,885,672 bytes(293.6 MiB)**, 로딩/저장을 포함한 측정 프로세스 최고 working set **562,839,552 bytes(536.8 MiB)**. 저장 전후 SHA-256이 일치했다. 단일 자체 생성 ASCII 로그 측정이며 Windows 렌더링·글꼴·탭·미리보기 프로세스는 포함하지 않는다. 보장 성능이나 사용자 파일의 종료 재현/해결 완료로 해석하지 않는다. Linux 측정용 직접 assembly 참조에는 WindowsBase 버전 충돌 빌드 경고가 있었고 실행 결과와 함께 보관했다.
- Windows 대상: 앱과 WPF 검사 프로젝트의 Release 컴파일 **경고·오류 0개**. 실제 Windows 실행은 수행하지 않았다. `LargeFileChecks`는 100 MiB 로딩 중 UI heartbeat, 기능 제한/설정 변경, 검색, 저장·취소·버리기, 재실행·원본 없음·인코딩 변경 폐기와 `large-file.png`를 준비했다. 실제 Windows peak working set과 입력 응답성은 이 검사 및 사용자 로그로 확인해야 한다.
- 문서/화면: README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙·요구사항·CHANGELOG를 갱신했다. 새 Windows 화면은 미촬영이며 기존 이미지를 새 검증 자료로 사용하지 않는다. Windows 실행 후 `scripts/update-screenshots.ps1`로 실제 화면을 반영한다.
- 패키지: `artifacts/distribution/wText-1.8.0/`에 설치 EXE **436,920,328 bytes**·무설치 ZIP **438,423,732 bytes**·`SHA256SUMS.txt` 생성 완료. ZIP CRC와 802개 publish 파일의 해시, 고정 WebView2 257개 파일/PDFium·WebView2Loader 원본, 내장 설명서·CHANGELOG·라이선스, EXE/설치 파일 버전 **1.8.0.0** 및 배포본 SHA-256을 확인했다. Linux 교차 게시·NSIS 컴파일을 Windows 설치 성공으로 해석하지 않는다.
- 근거: `artifacts/verification/1.8.0/`의 Core TRX·test-summary.json·failure-comparison.json, Windows 컴파일/게시/패키징 로그, buffer-check.json 및 측정 소스, source-manifest.json과 package-verification.json. 기반 HEAD는 `9b7896b872f75523817a7298ed5e732991c9dff7`이며 수정한 소스별 SHA-256을 함께 기록한다. 바이너리는 미커밋 작업 트리에서 만들었고 원격 업로드는 수행하지 않았다.

남은 Windows 검증: 실제 사용자 100MB 로그 열기·편집·찾기·저장·다중 탭·재실행의 메모리 및 응답성, WPF 회귀 전체 실행, 한글 IME·화면, 설치/업그레이드/제거. 전체 파일은 여전히 메모리의 편집 버퍼로 유지하므로 무제한 크기나 페이지 단위 가상 편집을 제공하지 않는다. 사용자 파일/덤프 없이 기존 종료의 원인을 확정하지 않는다.

## 1.7.2 공개 배포 상태 (2026-11-02)

사용자가 “일단 현재는 된거같아”라고 현재 동작을 확인하고 커밋·푸시·릴리스를 요청했다. [wText 1.7.2](https://github.com/parkhw328/wook-text/releases/tag/v1.7.2)를 최신 정식 릴리스로 공개했다. 소스와 공개 다운로드는 **1.7.2**이며 1.7.0~1.7.1의 PDF·문서 미리보기 개발 내용도 함께 처음 공개했다. 기존 CI 중단을 유지한다.

- 기능: PDF 읽기·검색·주석·페이지 조작·최상위 글자/이미지 개체 편집과 기본 글꼴 선택, 간결한 도구 메뉴, Markdown·HTML·SVG·CSV/TSV·JSON·XML 미리보기. PDF 처리 프로세스 분리, 복원/미리보기 종료 대응, Programs 잔여물 복구와 재설치 시 변경 없는 파일의 쓰기 생략을 포함한다.
- 소스·바이너리 빌드 커밋과 태그 대상: `b0d3f981e5d8df926e2945382228ed1ed3281ac4`. 사용자 검토본과 기능 소스가 같음을 확인하고 최종 변경 이력을 포함한 커밋에서 다시 빌드·패키징했다. 바이너리의 정보 버전에도 이 커밋을 확인했다. README 다운로드·공개 기록은 게시 확인 후 별도 문서 커밋으로 갱신했다.
- 검증: 공개 커밋의 Linux Core **216개 중 210개 통과, 기존 환경 의존 실패 6개 동일**. PDF·미리보기·설명서 **65개**, 설치 소유 목록 **3개 전부 통과**. 앱과 WPF 검사 프로젝트 Release 컴파일 경고·오류 0개. whitespace 검사 종료 코드 0(작업 공간 로딩 경고는 로그에 기록). 사용자 확인은 자동 Windows 검증 완료로 확대하지 않는다.
- 패키지: `artifacts/distribution/wText-1.7.2/` 및 공개 릴리스의 설치 EXE **436,911,300 bytes**, 무설치 ZIP **438,414,890 bytes**, `SHA256SUMS.txt`. ZIP CRC·802개 파일의 publish 일치, 고정 WebView2 257개 파일/PDFium DLL 원본 일치, 버전·내장 설명서·변경 이력·라이선스·SHA-256을 확인했다. 누적 설치 소유 목록 804개로 이전 PDB 2개도 정리한다.
- 업로드 검증: GitHub에 올린 첨부 파일 3개를 다시 내려받아 SHA-256과 체크섬 파일 원문을 로컬 배포본과 대조했다. GitHub가 제공한 첨부 파일 digest도 일치한다. 공개 상태·첨부 파일 목록·태그 대상을 확인하고 README의 EXE/ZIP/체크섬 링크와 기능 안내를 갱신했다.
- 근거: `artifacts/verification/1.7.2/release/`의 `source-manifest.json`, `review-source-comparison.json`, 테스트 TRX와 빌드/게시/패키징 로그, `metadata-check/`, `package-verification.json`, `upload-verification.json`, `published-release.json`. 아래 검토 단계의 패키지 크기와 구분한다.
- 남은 검증: 자동 Windows WPF·IME·설치/재설치/제거·성능 측정과 새 실제 화면. 새 스크린샷은 미촬영이며 이전 이미지를 이번 버전의 검증 화면으로 표시하지 않는다. PDF의 OCR·문단 재배치·암호 입력·그룹 내부 편집 등 기존 지원 한계도 유지한다.

## 1.7.2 공개 전 로컬 검토 기록 (2026-11-02)

사용자가 이전 PDF 작업을 복원할 때 로딩 중 종료, 미리보기 활성화 시 종료, Programs 제거 잔여물 때문에 재설치 실패, 재설치 지연을 신고했다. 이 검토 당시 소스·검토 패키지는 **1.7.2**, 공개 다운로드는 **1.6.2**였으며 커밋·푸시·공개 릴리스 전이었다. 이후 사용자 확인에 따른 공개는 위 기록을 따른다. CI는 재개하지 않았다.

- 확인한 코드 경로: PDFium을 앱 프로세스에서 호출하던 구조, 미리보기 컨트롤을 오류 처리 밖에서 생성하고 ProcessFailed 오류 표시 중 Stop을 호출하던 경로, 제거 시 wText.exe만 없으면 다른 DLL 삭제 실패에도 식별자/등록을 제거하던 처리, 재설치 때 전체 런타임을 풀고 덮어쓰던 설정을 확인했다. 사용자 PC의 문제 PDF·종료 로그는 없으므로 실제 종료 원인을 확정하거나 해당 PC에서 해결을 재현한 것으로 표시하지 않는다.
- 수정: PDF 작업을 요청당 별도 프로세스로 격리하고 60초 제한·취소·자식 종료 확인을 적용했다. PDF 세션은 버퍼/탭부터 복원하고 실패는 해당 탭에서 안내·재시도한다. 미리보기는 표준 WPF WebView2로 바꾸고 생성·자원 처리·정리 오류를 처리하며 새로 고침으로 브라우저를 복구한다. 관리 코드 종료 기록을 추가했다.
- 설치: 실행 중 앱/유지관리 mutex와 전체 소유 파일의 잠금을 변경 전에 검사한다. 일부 삭제 실패 시 등록/식별자/제거 프로그램 유지, 이전 버전 소유 목록으로 알려진 파일만 정리, 기본 Programs의 알려진 잔여물 복구, 사용자 추가 파일과 작은 소유 확인 파일을 보존한 폴더의 재설치를 지원한다. 파일별 압축과 수정 시각 기준 건너뛰기를 적용했으며 실제 설치 시간은 미측정이다.
- Linux Core: **216개 중 210개 통과, 6개 실패**. 이전 1.7.1 TRX와 실패 이름 6개가 정확히 일치한다(Windows 경로·숨김 속성·파일 잠금). PDF·미리보기·설명서 관련 **65개 전부 통과**이며 이 중 새 작업 프로세스 검사 6개는 실제 네이티브 PDF 읽기/렌더링/검색/편집, 비정상 종료·잘못된 응답·손상 PDF·시간 초과·취소를 확인했다. 설치 소유 목록 Node 검사 **3개 통과**.
- Windows 대상: 잠금 복원 및 앱·WPF 검사·작업 프로세스 테스트 호스트의 Release 컴파일 **경고·오류 0개**. WPF 검사에 손상 PDF 혼합 세션의 내용 보존·다른 문서 편집/보관, 미리보기 프로세스 종료 후 창/원문 유지·새로 고침 복구를 추가했다. 설치 검사에는 잠긴 DLL, 실행 mutex, Programs 잔여물, 사용자 파일 보존/재설치, 변경 없는 대형 DLL의 쓰기 이벤트 부재와 소요 시간 기록을 추가했다. 이 Windows 검사는 아직 실행하지 않았다.
- 문서: README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙·요구사항·CHANGELOG를 갱신했다. 새 Windows 화면은 미촬영이다. 표준 WebView2의 HWND 화면은 WPF RenderTargetBitmap만으로 캡처할 수 없으므로 Windows 실제 화면 캡처가 필요하다.
- 패키지: `artifacts/distribution/wText-1.7.2/`의 설치 EXE **436,911,154 bytes**·무설치 ZIP **438,414,758 bytes**·SHA256SUMS. ZIP의 **802개 파일**이 publish와 일치하고 CRC·SHA-256을 확인했다. 누적 설치 소유 목록은 804개로 이전 1.6.x의 PDB 2개도 정리한다. 앱/설치 파일 버전 1.7.2.0, 내장 설명서·라이선스·고정 런타임 원본 일치를 확인했다. PDF 분기용 Program.Main 진입점과 앱의 직접 PdfEngine 참조 부재도 확인했다.
- 근거: `artifacts/verification/1.7.2/`의 테스트 TRX·빌드/패키징 로그·metadata-check·source-manifest.json·package-verification.json. Linux 교차 게시·NSIS 컴파일을 실제 설치 실행과 구분한다. 빌드 소스는 커밋 전 작업 트리다.

남은 Windows 검증: 사용자 PDF의 이전 세션을 유지한 업그레이드·시작, 실제 미리보기 켜기/동의/브라우저 종료 복구, 표준 WebView2의 메뉴·탭·포커스·화면, 설치/재설치/제거와 잠긴 파일·잔여물 복구 및 소요 시간, 실제 새 화면. 기존 PDF 지원 한계와 CI 중단은 유지한다.

## 1.7.1 로컬 검토용 준비 (2026-11-02, 미공개)

사용자가 PDF 글꼴 무시·상단 도구 정리·다양한 작성 형식 미리보기를 요청하고 ‘수정한 글자만 기본 글꼴’, ‘JavaScript 없이 레이아웃 미리보기’를 선택했다. 당시 소스·검토 패키지는 **1.7.1**이었으며 이후 수정은 위 1.7.2 기록을 따른다. 공개 다운로드는 **1.6.2**다. 커밋·푸시·공개 릴리스·CI 재개는 수행하지 않았다.

- 구현: PDF의 수정한 텍스트 개체에만 기본 글꼴 적용·설정 유지, 주석/편집/페이지 메뉴와 필요할 때만 나타나는 검색/개체 도구. Markdown·HTML·SVG·CSV/TSV·JSON·XML 미리보기, 자동/수동 선택·원문 실시간 반영·형식 복원.
- 런타임: WebView2 SDK 1.0.4314.35, Fixed Runtime 156.0.4314.58 x64의 원본 CAB 전체를 앱에 포함했다. 별도 설치가 필요 없으며 압축 전 약 675 MiB가 추가된다. 원문 JavaScript·원격 리소스는 차단하고 문서 폴더 안의 CSS·이미지·글꼴만 반환한다. 런타임 약관·SmartScreen 고지·최초 사용 동의, 포함 구성요소 고지 열기를 추가했다.
- Linux Core: **210개 중 204개 통과, 6개 실패**. 앞선 1.7.0 작업에서 변경 전 HEAD에서도 확인한 Windows 경로·숨김 속성·잠금 관련 동일한 6개 실패다. PDF·미리보기·설명서 관련 **59개 검사 전부 통과**. 로그와 TRX를 보관한다.
- Windows 대상: 앱·WPF 검사 프로젝트의 잠금 복원 및 Release 컴파일 **경고·오류 0개**. 실제 Windows 실행 결과가 아니다.
- 정적 렌더링: Linux Chromium 153.0.8010.12에서 Markdown 표·HTML의 로컬 CSS grid/이미지·스크립트 비활성화·외부 이미지/프레임 차단·CSV·JSON 접기·XML·SVG의 6개 예제를 확인했다. 해당 결과와 PNG는 `linux-browser-check.json`, `linux-preview-*.png`에 보관한다. 이는 Windows WebView2/WPF 화면 검증을 대신하지 않는다.
- 문서: README·FEATURES·내장 USER-GUIDE·DEVELOPMENT·규칙·요구사항·CHANGELOG·라이선스 안내를 갱신했다. 새 Windows 화면은 만들지 못했으므로 기존 문서 이미지를 새 버전 화면으로 표시하지 않는다.
- 패키지 위치: `artifacts/distribution/wText-1.7.1/`의 설치 EXE·무설치 ZIP·SHA256SUMS. 설치 EXE **435,878,164 bytes**, ZIP **438,403,309 bytes**. ZIP의 **802개 파일**이 publish 결과와 일치하고 CRC·SHA-256을 확인했다. WebView2 원본 추출본의 **257개 파일(706,209,931 bytes)**이 모두 포함되고 PDFium DLL·WebView2Loader가 고정 NuGet 원본과 일치한다. 라이선스·CHANGELOG·내장 설명서도 원문과 대조했다.
- 소스 해시·로그·패키지 검증은 `artifacts/verification/1.7.1/`의 `source-manifest.json`·`package-verification.json`과 로그에 보관한다. 빌드 소스는 커밋 전 작업 트리이며 GitHub 첨부 파일은 만들지 않았다.

남은 Windows 검증: 최소/기본 창의 메뉴·키보드·PDF 선택/수정·IME·저장, WebView2 초기 동의·Windows 10 ACL·탭/포커스·복사·스크롤·로컬 리소스/오류·브라우저 종료 복구, PowerShell CAB 준비, 설치/업그레이드/제거 및 실제 스크린샷. 아래 1.7.0의 PDF 지원 한계도 유지한다.

## 1.7.0 로컬 검토용 준비 (2026-11-02, 미공개)

사용자가 PDF 읽기·검색·주석·페이지 조작·기존 글자/이미지 편집과 Markdown 미리보기 구현을 요청했다. 당시 준비 소스 버전은 **1.7.0**이었다. 이후 변경은 위 1.7.1 기록을 따른다. 공개 다운로드는 **1.6.2**를 유지한다. 공개 릴리스, 커밋·푸시, CI 재개는 수행하지 않았다. 이 작업은 초기 지원 범위를 구현한 검토용 상태이며 Windows 실사용 검증 완료를 뜻하지 않는다.

- 구현: PDFium 157.0.8100 기반 전용 PDF 탭, 텍스트 선택·복사·전체 검색, 형광펜·메모·사각형·한 줄 텍스트, 페이지 회전·삭제·이동·병합, 최상위 글자/이미지 개체 수정·삭제. 저장 충돌 차단·실행 취소·외부 변경 감지·PDF/텍스트 혼합 세션. Markdig 1.5.1 기반 나란히 Markdown 미리보기와 Ctrl+Shift+M.
- 지원 한계: PDF의 그룹 내부 개체·자동 문단 재배치·OCR·암호 입력은 미지원. 서명 PDF는 읽기 전용. 긴 글자 교체 시 겹침 가능, 대체 글꼴과 객체 쌓임 순서 변경 가능. 병합은 페이지 단위이며 소스 책갈피/문서 수준 양식은 병합하지 않는다. 자세한 한도와 조작은 F1 설명서와 기능 안내에 기록했다.
- Linux Core: **188개 중 182개 통과, 6개 실패**. 변경 전 HEAD를 별도 임시 디렉터리에 풀어 **165개 중 159개 통과, 동일한 6개 실패**를 재현했다. 실패는 Windows 경로·숨김 속성·파일 잠금과 관련된 기존 환경 차이다. 새 PDF/Markdown 검사 21개와 설명서 검색 검사 2개는 모두 통과했다. PDF 엔진의 실제 Linux 네이티브 실행 결과이며 단순 모의 호출이 아니다.
- Windows 대상: 앱·WPF 검사 프로젝트 Release 컴파일을 확인했다. 실제 WPF·클립보드·IME·고해상도·설치 실행은 Linux 환경에서 미실행이다. `PdfPreviewChecks`는 PDF 열기→검색·복사→회전·실행 취소→저장→혼합 세션 복원, Markdown 미리보기·원문 유지와 화면 생성을 준비했다.
- 화면: 새 실제 화면은 미촬영. Windows 검사 후 `pdf-reader.png`, `pdf-reader-minimum.png`, `markdown-preview.png`를 검토해 반영해야 한다. 기존 Windows 이미지를 새 기능의 검증 근거로 쓰지 않는다.
- 문서·라이선스: README의 준비 버전 안내와 기존 다운로드, FEATURES·USER-GUIDE·DEVELOPMENT·규칙·요구사항·CHANGELOG를 동기화했다. Windows 엔진과 Markdig, PDFium 배포본의 모든 구성요소 라이선스를 앱 도움말·패키지에 포함한다.
- 로컬 패키지 위치: `artifacts/distribution/wText-1.7.0/`의 설치 EXE·무설치 ZIP·`SHA256SUMS.txt`. Linux에서 교차 게시와 NSIS 컴파일을 수행하며 Windows 설치 성공으로 해석하지 않는다. ZIP의 535개 파일과 publish 내용이 일치하고 CRC, 고정 NuGet 패키지의 PDFium DLL 원본 일치, 내장 설명서·고지·버전·체크섬을 검증했다. 설치 EXE 125,153,741 bytes, 무설치 ZIP 126,637,193 bytes. 결과는 `package-verification.json`에 기록했다.
- 빌드 소스: 커밋되지 않은 작업 트리다. 기반 HEAD와 소스 파일 해시는 `artifacts/verification/1.7.0/source-manifest.json`, 테스트·빌드·패키징 로그는 같은 폴더에 보관한다. GitHub 릴리스나 첨부 파일은 만들지 않았다.

남은 Windows 검증: PDF 마우스 선택 방향·회전/CropBox·IME 글자 교체·메모 클릭·이미지 교체·대형 문서 응답성, 원본 변경/삭제·저장 실패·닫기/재실행, Markdown 표/로컬 이미지/스크롤/링크·최소 창, 설치·업그레이드·제거. 공개 전에 실제 화면과 검증 결과를 이 기록에 추가한다.

## 1.6.2 공개 배포 상태 (2026-10-30)

사용자 요청에 따라 짧은 문서 미니맵 수정의 커밋·푸시·공개 릴리스를 완료했다. 소스와 공개 다운로드는 **1.6.2**이며 [wText 1.6.2](https://github.com/parkhw328/wook-text/releases/tag/v1.6.2)을 최신 정식 릴리스로 게시했다.

- 행당 최대 2px, 위쪽 배치, 실제 문서 높이 내 화면/커서 표시, 그리기와 클릭 좌표 통일, 빈 문서 위치 표시 생략.
- Core 미니맵 좌표 회귀 검사 13개 통과. Windows 대상 앱·WPF 검사 프로젝트 Release 빌드 확인. Windows 실제 화면·입력·설치 실행은 Linux 환경에서 미실행이다. 기존 CI 중단 유지.
- `minimap-short.png` 생성 검사를 추가했으며 기존 화면을 새 검증으로 표시하지 않는다. F1 설명서·기능 안내·요구사항·변경 이력을 갱신했다.
- 로컬 패키지: `artifacts/distribution/wText-1.6.2/`에 설치 EXE·무설치 ZIP·SHA256SUMS.txt를 생성했다. ZIP CRC와 515개 publish 파일 일치, 내장 설명서·변경 이력과 로컬 체크섬을 확인했다. 검증 로그는 `artifacts/verification/1.6.2/`에 보관했다. Linux 교차 게시·NSIS 생성과 Windows 실행 검증을 구분한다. 소스·바이너리 빌드 커밋 및 태그는 `b28e514677850d7f8f5cbbc9acbd6131d631a7b7`이다. 공개 확인 후 README·배포 기록만 별도 문서 커밋으로 갱신했다.
- 설치 EXE(121,220,768 bytes)·ZIP(122,688,238 bytes)·체크섬 파일을 GitHub에서 다시 내려받아 로컬 배포본과 SHA-256 및 체크섬 원문 일치를 확인했다. `artifacts/verification/1.6.2/upload-verification.json`에 결과를 보관했다.

## 1.6.1 공개 배포 상태 (2026-10-23)

사용자 요청에 따라 블록 선택 변환 단축키 Ctrl+Alt+B를 추가하고 커밋·푸시·공개 릴리스를 완료했다. 소스와 공개 다운로드는 **1.6.1**이며 [wText 1.6.1](https://github.com/parkhw328/wook-text/releases/tag/v1.6.1)을 최신 정식 릴리스로 게시했다. F1 설명서·기능 안내·요구사항·변경 이력을 갱신했다.

- 기존 Ctrl+B·블록 복사 Ctrl+Shift+C·Alt+드래그·Alt+Shift+방향키를 유지한다. 본문에만 새 단축키를 연결했다.
- 검증: 설명서 검색과 WPF 단축키→블록 변환→복사 경로·원문/실행 취소 보존 검사를 갱신했다. Linux Core 테스트 152개 중 146개 통과(설명서 14개 전부 통과); 실패 6개는 기존 환경 의존 실패와 일치한다. 앱·WPF 검사 프로젝트 Windows 대상 Release 빌드 경고·오류 0개. WPF 검사는 실제 실행과 구분한다.
- Windows 실제 단축키·화면 캡처·설치/업그레이드/제거는 환경상 미실행이다. 기존 CI 중단을 유지하며 릴리스 설명에 이 한계를 표시한다. 이번에는 메뉴의 단축키 표시만 바뀌며 기존 화면을 새 검증 자료로 표시하지 않는다.
- 소스·바이너리 빌드 커밋 및 태그: `a92419f636eef11627099dcba3635498d40ca142`. 공개 확인 후 README·배포 기록만 별도 문서 커밋으로 갱신했다.
- 설치 EXE·무설치 ZIP·SHA256SUMS.txt를 `artifacts/distribution/wText-1.6.1/`와 GitHub에 제공한다. EXE 121,220,705 bytes, ZIP 122,687,046 bytes. ZIP CRC와 515개 publish 파일 일치, 내장 설명서 원문·CHANGELOG·바이너리 소스 커밋을 확인했다.
- 업로드 파일 3개를 다시 내려받아 체크섬 파일 원문과 EXE·ZIP SHA-256이 로컬 배포본과 일치함을 확인했다. 로그는 `artifacts/verification/1.6.1/`에 보관했다.

## 1.6.0 공개 배포 상태 (2026-10-23)

사용자 요청에 따라 F1 기능 설명서 추가와 점검 후 커밋·푸시·공개 릴리스를 완료했다. 소스와 공개 다운로드는 **1.6.0**이며 [wText 1.6.0](https://github.com/parkhw328/wook-text/releases/tag/v1.6.0)을 최신 정식 릴리스로 게시했다. 기존 CI 중단은 유지했다.

- 기능: 미니맵·표시 설정, 직사각형 블록 클립보드, 줄 복제·이동·삭제, 도움말 메뉴와 F1의 내장 설명서. 설명서는 16개 주제와 제목·본문 검색, Ctrl+F·Esc, 창 재사용을 제공한다. 새 외부 의존성 없음.
- Linux Core 테스트: 151개 중 145개 통과. 새 설명서 리소스·기능별 검색·복수 검색어 검사 13개 전부 통과. 6개 실패는 기존 Windows 자연 정렬 DLL·경로·숨김 속성·파일 잠금 항목이며 변경 전 `3ae03ed` 소스를 별도 디렉터리에서 실행해 같은 6개 실패를 재현했다.
- 앱 및 WPF 검사 프로젝트: .NET SDK 10.0.401, Windows x64 Release 빌드 경고·오류 0개. 새 C# 파일 whitespace formatter 확인. 블록/줄 편집·미니맵·도움말 WPF 회귀 검사는 작성·컴파일했으나 Linux에서 실행하지 않았다.
- 문서: README, CHANGELOG, 기능 안내, 요구사항, 개발 안내, 내장 `USER-GUIDE.md`와 규칙을 동기화. 이전의 미니맵 미지원 문구를 수정했다.
- 화면: 실제 1.6.0 화면은 미촬영. `minimap.png`·`user-guide.png` 생성 검사와 `update-screenshots.ps1` 목록을 준비했다. 기존 Windows 화면을 새 버전 검증으로 사용하지 않는다.
- 소스·바이너리 빌드 커밋과 릴리스 태그: `8949313baab34de68a26e20651be18f1c1b594a9` (Add minimap, block editing, and offline F1 manual). README 다운로드와 이 배포 기록은 공개 확인 후 별도 문서 커밋으로 갱신했다. 패키지에 포함되는 코드·내장 설명서·CHANGELOG는 빌드 커밋과 같다.
- 패키지: Linux 교차 게시·NSIS 생성 완료. `artifacts/distribution/wText-1.6.0/` 및 GitHub 릴리스에 `wText-1.6.0-win-x64-setup.exe` (121,220,207 bytes), `wText-1.6.0-win-x64-portable.zip` (122,686,696 bytes), `SHA256SUMS.txt` 제공.
- 무결성: ZIP CRC와 515개 publish 파일 일치, 내장 설명서 원문·CHANGELOG·바이너리 소스 커밋 확인. GitHub 첨부 3개를 다시 내려받아 체크섬 파일 원문과 EXE·ZIP SHA-256을 로컬 배포본과 대조했다. 로그와 업로드 확인 기록은 `artifacts/verification/1.6.0/`에 보관했다.
- 남은 Windows 검증: 실제 F1·설정/비교 대화상자의 도움말·검색·닫기·키보드 포커스, Alt+드래그/열 선택·외부 클립보드·한글/IME·DPI·자동 줄바꿈·실제 미니맵/설명서 화면, `scripts/build.ps1` 및 설치·업그레이드·제거. 이 한계를 릴리스에 명시한다.

로컬 검증 명령(.NET SDK 경로는 환경에 맞게 지정):

```bash
dotnet test tests/WookText.Core.Tests -c Release --no-restore
dotnet build tests/WookText.App.SmokeTests -c Release -p:EnableWindowsTargeting=true --no-restore
dotnet publish src/WookText.App -c Release -r win-x64 --self-contained true -p:EnableWindowsTargeting=true -o artifacts/publish/1.6.0-win-x64
git diff --check
```

Windows 실행 검증·화면 캡처 전에는 새 기능을 자동 실사용 검증 완료로 표시하지 않는다.

## 1.5.0 공개 배포 상태 (2026-10-22)

사용자가 1.5.0을 확인한 뒤 커밋·푸시·공개 릴리스를 요청했다. 소스와 공개 다운로드는 **1.5.0**이며 [wText 1.5.0](https://github.com/parkhw328/wook-text/releases/tag/v1.5.0)에 설치 EXE·무설치 ZIP·SHA-256을 제공한다. 추가 CI 중단을 유지한다.

- 앱 소스 커밋: `013c889a56f6333f7720828e23387b1ed0f3e510`. 사용자가 확인한 바이너리를 유지하고 공개 CHANGELOG를 반영해 다시 패키징했다. 공개 태그에는 README·배포 기록 정리도 포함한다.
- Linux: 파일 읽기·저장·인코딩·충돌 Core 테스트 18/18 통과. 앱과 WPF 회귀 프로젝트 Windows 대상 Release 컴파일 경고·오류 0개.
- WPF 회귀 검사: 자동 갱신, 인코딩·언어·커서 유지, 충돌 유지/취소/폐기, 반복 알림 억제, 원본 덮어쓰기 차단, 자체 저장, 삭제·재생성, 수동 갱신, 비활성 탭 보호를 추가했다. 컴파일 검증과 실제 실행을 구분한다.
- 패키지: `artifacts/distribution/wText-1.5.0/`에 설치 EXE·런타임 포함 무설치 ZIP·`SHA256SUMS.txt` 생성 완료. ZIP CRC와 513개 파일의 publish 일치, 배포 폴더 SHA-256을 확인했다. Linux 교차 게시와 NSIS 컴파일이며 Windows 설치 성공을 뜻하지 않는다.
- 문서: README 소개, 기능 안내, 요구사항 수용 기준, CHANGELOG를 갱신했다. 새 알림 화면은 미촬영이며 기존 Windows 화면을 새 버전 검증으로 간주하지 않는다.
- 남은 Windows 검증: `scripts/build.ps1`의 WPF 검사, 실제 편집 중 외부 저장·잠금·삭제·재생성 및 알림 화면, `scripts/test-installer.ps1`의 설치·제거. 향후 Windows 검증과 화면 촬영을 수행한 뒤 기능 안내에 반영한다. 사용자 확인을 자동 WPF·설치/제거 검증 완료로 확대하지 않는다.

릴리스 설명에는 자동 갱신, 미저장 충돌 선택, 수동 다시 불러오기, 삭제 시 버퍼 유지와 검증 범위를 기재했다. 다운로드 파일은 `wText-1.5.0-win-x64-setup.exe`, `wText-1.5.0-win-x64-portable.zip`, `SHA256SUMS.txt`이며 로컬 배포 폴더와 GitHub 첨부 파일의 SHA-256을 대조한다.

## 1.4.2 공개 배포 기록

2026-10-13 기준. 버전의 기준은 `Directory.Build.props`, 공개 여부의 기준은 GitHub Releases다.

| 항목 | 상태 |
| --- | --- |
| 현재 소스·패키지 | **1.4.2**, Ctrl+N·메뉴 새 문서 입력 포커스 수정 |
| 공개 다운로드 | **1.4.2**, 설치 EXE·무설치 ZIP·SHA-256 링크 갱신 |
| 1.4.2 패키지 | 설치 EXE, 런타임 포함 무설치 ZIP, SHA-256 생성·업로드 완료 |
| GitHub 게시 상태 | [wText 1.4.2](https://github.com/parkhw328/wook-text/releases/tag/v1.4.2) 공개·최신 릴리스 |
| Windows 화면 | 기존 1.3.0 화면 유지. 1.4.0 동시 편집·1.4.1 저장 단축키 화면은 미검증; 생성 코드는 준비 |
| 사용자 확인 | 사용자 PC에서 1.4.2 포커스 수정 확인 후 공개 요청 |
| 추가 CI | 사용자 요청으로 중단; 재개 지시 전에는 실행하지 않음 |
| 남은 검증 | 1.4.2 자동 Windows WPF 실행·새 화면·IME, 설치·재설치·제거 및 업그레이드 |

1.4.2 공개 릴리스의 첨부 파일은 다음과 같다. README의 공개 다운로드 링크도 1.4.2로 갱신했다.

- `wText-1.4.2-win-x64-setup.exe`
- `wText-1.4.2-win-x64-portable.zip`
- `SHA256SUMS.txt`

로컬 파일은 `artifacts/distribution/wText-1.4.2/`에도 모았다. 생성물은 Git에서 제외하며 공개 릴리스에 보관한다. 빌드 커밋과 SHA-256은 릴리스 설명과 첨부 체크섬에서 확인한다.

## 확인한 결과와 한계

사용자가 PC에서 1.4.2 포커스 수정 동작을 확인하고 공개를 요청했다. 확인된 앱 바이너리를 유지하고 공개 상태의 CHANGELOG만 반영해 다시 패키징했다. 앱 빌드 커밋은 `325bcc69f50c833d57718c655943433e6a502926`이며 공개 태그에는 문서 정리도 포함한다. 사용자 확인을 자동 WPF·IME·설치/제거 시험 완료로 확대하지 않는다.

| 환경·대상 | 결과와 근거 |
| --- | --- |
| Linux Core 테스트 | 1.4.0에서 138개 중 132개 통과. 동시 편집 18개와 검색 18개 모두 통과. 1.4.1·1.4.2는 Core 변경 없음 |
| 기존 환경 의존 실패 | Windows 경로·숨김 파일·잠금 관련 6개. 앞선 변경 전 코드에서도 재현한 실패이며 이번 작업에서 해당 코드는 변경하지 않음 |
| Windows 대상 컴파일 | 앱 및 WPF 검사 프로젝트 Release 빌드 경고·오류 0개 |
| WPF 회귀 검사 | 1.4.2: 새 문서 단축키/메뉴·검색창/편집기 포커스·입력·붙여넣기·비활성 탭 보호 검사 추가. 1.4.1: 저장창 Y/N/C·실제 종료 저장/버리기/취소·오류창 미적용 검사 추가. 1.4.0: 연속 입력, 붙여넣기, 잘라내기, Unicode 삭제, 인접한 빈 대상, 실행 취소/다시 실행, 모드 해제 검사 추가. 컴파일만 확인, 실행은 미검증 |
| 새 화면·실제 입력 | `new-document-focus.png`와 `search-linked-editing.png` 생성 코드 준비. Windows WPF·물리 키보드·한글 IME·DPI 검증 미실행 |
| 패키지 생성 | Linux .NET SDK 10.0.401 → Windows x64 self-contained. NSIS 3.13 POSIX 컴파일러와 동일 버전 공식 배포본 스텁·플러그인 사용 |
| 패키지 무결성 | ZIP CRC 및 513개 포함 파일과 publish 결과 일치, 업로드 파일 SHA-256 대조 |
| 설치 실행 | 자동 검증 미실행. 패키지 생성·체크섬 일치를 Windows 설치·제거 성공으로 간주하지 않음 |

**이전 1.3.0 검증과 구분:** [첫 Windows 실행](https://github.com/parkhw328/wook-text/actions/runs/38329032895)의 Build and test 단계에서 당시 단위 테스트 120개와 전체 WPF 검사가 통과했다. 해당 실행 전체는 패키징 옵션 전달 오류로 실패했고 PowerShell 인수 인용을 수정했다. 이후 추가 CI는 사용자 요청으로 중단했다. 이 결과를 새 동시 편집 기능의 Windows 검증으로 재사용하지 않는다.

`docs/images/search-focus.png`는 위 1.3.0 Windows 실행에서 직접 확인한 실제 화면이다. 새 체크박스가 보이지 않는 이유를 README에도 표시한다. 저장 확인창의 기존 이미지에도 1.4.1 단축키 표시는 없다. Windows 실행을 재개할 수 있을 때 새 WPF 검사와 `update-screenshots.ps1`을 실행하고 `search-linked-editing.png`와 `save-confirmation.png`를 검토한 뒤 사용 설명에 추가한다.

## 환경에 관계없이 적용할 완료 순서

1. **기능과 버전:** `Directory.Build.props`와 해당 CHANGELOG 항목을 맞춘다. README 첫 소개에 현재 소스·패키지 버전과 공개 버전을 각각 표시한다.
2. **사용 문서:** 바뀐 사용법·단축키·제약을 README와 `rules/requirements.md`에 반영한다. UI 변경은 실제 화면을 확인하고 이미지·설명을 갱신한다.
3. **검증 기록:** 실행한 환경·커밋·명령·결과와 미실행 이유를 기록한다. 환경 차이로 실패했다면 변경 전 결과와 대조한다. CI 중단 요청은 계속 지킨다.
4. **최종 패키지:** 패키지에 포함되는 CHANGELOG·라이선스·코드 수정이 끝난 커밋에서 생성한다. 문서만 수정했어도 포함 파일이 달라졌다면 패키지를 다시 만든다.
5. **첨부 파일:** ZIP 내용을 검사하고 EXE·ZIP 체크섬을 생성한다. 동일 파일명으로 초안을 갱신했다면 모든 첨부 파일의 크기·SHA-256을 다시 대조하고 빌드 커밋을 릴리스 설명에 기록한다.
6. **게시 상태:** 초안이면 README의 기존 공개 링크를 유지한다. 공개 게시 요청에 따라 게시했을 때만 README의 다운로드 버전·세 링크(EXE/ZIP/체크섬)·소개, CHANGELOG와 이 문서의 상태를 함께 갱신한다.
7. **전달:** 관련 변경을 커밋·푸시하고 작업 트리, 원격 커밋, 릴리스 상태를 확인한다. 최종 안내에 패키지 위치와 남은 검증을 명시한다.

## 환경별 실행 범위

Windows에서는 README의 `bootstrap.ps1`, `build.ps1`, `package.ps1 -SmokeInstaller`, `test-installer.ps1`, `package.ps1`을 순서대로 사용한다. 화면이 바뀌면 `update-screenshots.ps1` 결과를 검토한다. 검사와 패키징은 같은 `obj`를 사용하므로 동시에 실행하지 않는다.

Linux에서는 문서·소스·버전·릴리스 설명·체크섬 정리를 그대로 수행한다. `global.json`에 지정된 SDK로 Core 테스트를 실행할 수 있으며 Windows 대상 컴파일에는 `-p:EnableWindowsTargeting=true`가 필요하다. 앱을 빌드하려면 기존 스크립트와 같은 버전·체크섬의 Windows Node.js와 Prettier도 준비해야 한다. `package.ps1`은 Windows용이며 Linux에서 그대로 실행하는 명령으로 안내하지 않는다.

1.3.0의 Linux 패키징은 위 검증된 도구를 별도로 준비한 수동 작업이었다. NSIS 컴파일 방식은 [공식 POSIX 빌드 안내](https://nsis.sourceforge.io/Docs/AppendixG.html)를 따른다. Windows용 런타임의 라이선스·고지와 파일별 제거 목록은 `scripts/package.ps1`과 동일하게 포함한다. Linux 컴파일 성공을 WPF 실행·설치 검증으로 대체하지 않는다.

문서 수정 뒤에는 `git diff --check`와 상대 링크·이미지 경로·버전·파일명을 확인한다. 문서 작업 때문에 CI를 다시 실행할 필요는 없다.
