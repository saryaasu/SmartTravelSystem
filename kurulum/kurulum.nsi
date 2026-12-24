; Akıllı Seyahat kurulum dosyası (NSIS 3).
; Önce uygulama kurulum/yayin klasörüne yayımlanır, sonra: makensis kurulum/kurulum.nsi
Unicode true
!include "MUI2.nsh"
!include "FileFunc.nsh"
!include "x64.nsh"

!define AD "Akıllı Seyahat"
!define SURUM "2.2.1"
!define EXE "SmartTravel.UI.exe"
!define KAYIT "Software\Microsoft\Windows\CurrentVersion\Uninstall\AkilliSeyahat"

Name "${AD}"
OutFile "AkilliSeyahatKurulum.exe"
; Yalnızca oturum açan kullanıcıya kurulur, yönetici izni istemez.
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\AkilliSeyahat"
InstallDirRegKey HKCU "Software\AkilliSeyahat" "Klasor"
; /SOLID kullanılmaz: dosyalar tek tek açılır, geçici klasörde büyük yer gerekmez.
SetCompressor lzma
; Kopyalanamayan dosya atlanamaz: ya yeniden denenir ya da kurulum durur.
AllowSkipFiles off
ManifestDPIAware true

VIProductVersion "${SURUM}.0"
VIAddVersionKey "ProductName" "${AD}"
VIAddVersionKey "FileDescription" "${AD} Kurulumu"
VIAddVersionKey "FileVersion" "${SURUM}"
VIAddVersionKey "LegalCopyright" ""

!define MUI_ICON "..\SmartTravel.UI\simge.ico"
!define MUI_UNICON "..\SmartTravel.UI\simge.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\uygulama\${EXE}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Turkish"

; Uygulama açıkken dosyaları kilitlidir: silme yarım kalır ve kurulum bozulur.
; Bu yüzden kurmadan ve kaldırmadan önce uygulamanın kapatılması beklenir.
!macro KapanmasiniBekle
  ${If} ${FileExists} "$INSTDIR\uygulama\${EXE}"
    ${Do}
      ClearErrors
      FileOpen $0 "$INSTDIR\uygulama\${EXE}" a
      ${IfNot} ${Errors}
        FileClose $0
        ${Break}
      ${EndIf}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "${AD} şu anda açık. Uygulamayı kapatın, sonra Yeniden Dene'ye basın." /SD IDCANCEL IDRETRY +2
      Abort "${AD} açık olduğu için işlem yapılmadı."
    ${Loop}
  ${EndIf}
!macroend

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "${AD} yalnızca 64 bit Windows'ta çalışır."
    Abort
  ${EndIf}
  ; Önerilen sürücüde 400 MB yer yoksa ve D: uygunsa klasör olarak D: önerilir.
  StrCpy $0 $INSTDIR 3
  ${DriveSpace} "$0" "/D=F /S=M" $1
  ${If} $1 < 400
  ${AndIf} ${FileExists} "D:\*.*"
    ${DriveSpace} "D:\" "/D=F /S=M" $2
    ${If} $2 > 400
      StrCpy $INSTDIR "D:\AkilliSeyahat"
    ${EndIf}
  ${EndIf}
FunctionEnd

Section "Uygulama"
  ; Dosyalar kendi alt klasöründe durur; kaldırırken yalnızca o klasör silinir.
  !insertmacro KapanmasiniBekle
  RMDir /r "$INSTDIR\uygulama"
  SetOutPath "$INSTDIR\uygulama"
  ClearErrors
  File /r "yayin\*.*"
  ${If} ${Errors}
  ${OrIfNot} ${FileExists} "$OUTDIR\${EXE}"
  ${OrIfNot} ${FileExists} "$OUTDIR\SmartTravel.UI.deps.json"
  ${OrIfNot} ${FileExists} "$OUTDIR\SmartTravel.UI.runtimeconfig.json"
  ${OrIfNot} ${FileExists} "$OUTDIR\SmartTravel.Entities.dll"
  ${OrIfNot} ${FileExists} "$OUTDIR\SmartTravel.Data.dll"
  ${OrIfNot} ${FileExists} "$OUTDIR\SmartTravel.Services.dll"
    MessageBox MB_ICONSTOP "Bazı dosyalar kopyalanamadı, kurulum tamamlanmadı. ${AD} açıksa kapatın ve kurulumu yeniden çalıştırın." /SD IDOK
    Abort "Bazı dosyalar kopyalanamadı."
  ${EndIf}
  WriteUninstaller "$INSTDIR\Kaldir.exe"
  CreateShortcut "$SMPROGRAMS\${AD}.lnk" "$INSTDIR\uygulama\${EXE}"
  CreateShortcut "$DESKTOP\${AD}.lnk" "$INSTDIR\uygulama\${EXE}"
  WriteRegStr HKCU "Software\AkilliSeyahat" "Klasor" "$INSTDIR"
  WriteRegStr HKCU "${KAYIT}" "DisplayName" "${AD}"
  WriteRegStr HKCU "${KAYIT}" "DisplayVersion" "${SURUM}"
  WriteRegStr HKCU "${KAYIT}" "DisplayIcon" "$INSTDIR\uygulama\${EXE}"
  WriteRegStr HKCU "${KAYIT}" "UninstallString" '"$INSTDIR\Kaldir.exe"'
  WriteRegDWORD HKCU "${KAYIT}" "NoModify" 1
  WriteRegDWORD HKCU "${KAYIT}" "NoRepair" 1
SectionEnd

; Kayıtlı geziler (%LocalAppData%\SmartTravelSystem) kaldırmada silinmez.
Section "Uninstall"
  !insertmacro KapanmasiniBekle
  RMDir /r "$INSTDIR\uygulama"
  Delete "$INSTDIR\Kaldir.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\${AD}.lnk"
  Delete "$DESKTOP\${AD}.lnk"
  DeleteRegKey HKCU "${KAYIT}"
  DeleteRegKey HKCU "Software\AkilliSeyahat"
SectionEnd
