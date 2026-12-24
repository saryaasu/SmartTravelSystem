; Akıllı Seyahat kurulum dosyası (NSIS 3).
; Önce uygulama kurulum/yayin klasörüne yayımlanır, sonra: makensis kurulum/kurulum.nsi
Unicode true
!include "MUI2.nsh"
!include "FileFunc.nsh"
!include "x64.nsh"

!define AD "Akıllı Seyahat"
!define SURUM "2.2.0"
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
  RMDir /r "$INSTDIR\uygulama"
  SetOutPath "$INSTDIR\uygulama"
  File /r "yayin\*.*"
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
  RMDir /r "$INSTDIR\uygulama"
  Delete "$INSTDIR\Kaldir.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\${AD}.lnk"
  Delete "$DESKTOP\${AD}.lnk"
  DeleteRegKey HKCU "${KAYIT}"
  DeleteRegKey HKCU "Software\AkilliSeyahat"
SectionEnd
