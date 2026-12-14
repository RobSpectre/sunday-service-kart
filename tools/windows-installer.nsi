; Build with windows-installer.py. Current-user installation, no elevation.
Target amd64-unicode
!include "MUI2.nsh"
!include "build.nsh"
!define GAME "Sunday Service Kart"
!define PLAYER "SundayServiceKart.exe"
!define LAUNCHER "SundayServiceKartLauncher.exe"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\SundayServiceKart"
!define HOME "$LOCALAPPDATA\Programs\${GAME}"

Name "${GAME} ${VERSION}"
OutFile "Sunday-Service-Kart-Setup.exe"
InstallDir "${HOME}"
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor /FINAL zlib
SetDatablockOptimize off
CRCCheck force
BrandingText "Chivalrous Productions"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${GAME}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "CompanyName" "Chivalrous Productions"
VIAddVersionKey "FileDescription" "${GAME} Setup"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Sunday Service Kart contributors"

!define MUI_ICON "Kart.ico"
!define MUI_UNICON "Kart.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Sunday Service Kart $\r$\n${VERSION} for Windows"
!define MUI_WELCOMEPAGE_TEXT "Close the game before installing or upgrading.$\r$\n$\r$\nSetup installs the game for your account in $INSTDIR and adds Desktop and Start menu shortcuts.$\r$\n$\r$\nThe shortcuts check for signed updates at launch. Your settings and saved runs are kept when you upgrade or uninstall."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${LAUNCHER}"
!define MUI_FINISHPAGE_RUN_TEXT "Play ${GAME}"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

!macro CheckClosed
  IfFileExists "$INSTDIR\${PLAYER}" 0 free
  retry:
    ClearErrors
    FileOpen $0 "$INSTDIR\${PLAYER}" a
    IfErrors busy
    FileClose $0
    Goto free
  busy:
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Close Sunday Service Kart, then choose Retry." /SD IDCANCEL IDRETRY retry
    SetErrorLevel 1
    Abort
  free:
!macroend

Section
  SetRegView 64
  SetShellVarContext current
  ; Never overlay a user-specified directory or invoke a registry command.
  StrCpy $INSTDIR "${HOME}"
  !insertmacro CheckClosed
  ReadRegStr $0 HKCU "${KEY}" "InstallLocation"
  StrCmp $0 "$INSTDIR" upgrade
  IfFileExists "$INSTDIR\*.*" 0 install
    MessageBox MB_OK|MB_ICONSTOP "The game folder already exists without an installation record. Move that folder aside before installing." /SD IDOK
    SetErrorLevel 1
    Abort
  upgrade:
    ; Each release's uninstaller knows exactly which files it owns. Wait
    ; in place so obsolete DLLs are gone before extracting the replacement.
    IfFileExists "$INSTDIR\Uninstall.exe" 0 install
    ClearErrors
    ExecWait '"$INSTDIR\Uninstall.exe" /S _?=$INSTDIR' $0
    IfErrors failed
    StrCmp $0 0 install failed
  install:
    SetOverwrite on
    SetOutPath "$INSTDIR"
    ClearErrors
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    IfErrors failed
    WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${KEY}" "DisplayName" "${GAME}"
    WriteRegStr HKCU "${KEY}" "Publisher" "Chivalrous Productions"
    WriteRegStr HKCU "${KEY}" "DisplayVersion" "${VERSION}"
    WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Kart.ico"
    WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegStr HKCU "${KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
    WriteRegDWORD HKCU "${KEY}" "NoModify" 1
    WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
    WriteRegDWORD HKCU "${KEY}" "EstimatedSize" ${SIZE_KIB}
    IfErrors failed
    !include "payload.nsh"
    SetOutPath "$INSTDIR"
    CreateShortcut "$SMPROGRAMS\${GAME}.lnk" "$INSTDIR\${LAUNCHER}" "" "$INSTDIR\Kart.ico"
    CreateShortcut "$DESKTOP\${GAME}.lnk" "$INSTDIR\${LAUNCHER}" "" "$INSTDIR\Kart.ico"
    Goto done
  failed:
    MessageBox MB_OK|MB_ICONSTOP "Setup could not complete. Close the game and try again." /SD IDOK
    SetErrorLevel 1
    Abort
  done:
SectionEnd

Section "Uninstall"
  SetRegView 64
  SetShellVarContext current
  StrCmp $INSTDIR "${HOME}" +3
    SetErrorLevel 1
    Abort
  !insertmacro CheckClosed
  Delete "$SMPROGRAMS\${GAME}.lnk"
  Delete "$DESKTOP\${GAME}.lnk"
  SetOutPath "$TEMP"
  !include "remove.nsh"
  Delete "$INSTDIR\SundayServiceKartLauncher.previous.exe"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${KEY}"
SectionEnd
