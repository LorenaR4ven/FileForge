Unicode true
RequestExecutionLevel user
SetCompressor zlib
Name "FileForge ${RELEASE_LABEL}"
OutFile "${OUTPUT}"
InstallDir "$LOCALAPPDATA\Programs\FileForge"
BrandingText "FileForge"
VIProductVersion "${FILE_VERSION}"
VIAddVersionKey "ProductName" "FileForge"
VIAddVersionKey "FileDescription" "FileForge per-user installer"
VIAddVersionKey "FileVersion" "${RELEASE_LABEL}"
VIAddVersionKey "LegalCopyright" "See licenses/FileForge-MIT.txt"
!include "MUI2.nsh"
!include "nsDialogs.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "WinVer.nsh"
!define MUI_ABORTWARNING
!define MUI_ICON "${BRAND}\FileForge.ico"
!define MUI_UNICON "${BRAND}\FileForge.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "${IMAGES}\welcome.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_BITMAP "${IMAGES}\header.bmp"
!define MUI_FINISHPAGE_RUN "$INSTDIR\FileForge.Desktop.exe"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
Page custom OptionsPage OptionsLeave
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
Var ExplorerCheck
Var StartCheck
Var DesktopCheck
Var ExplorerOption
Var StartOption
Var DesktopOption
Var Dialog
Function .onInit
  ${IfNot} ${AtLeastWin10}
    MessageBox MB_ICONSTOP "FileForge requires a supported 64-bit Windows 10 or Windows 11 version."
    Abort
  ${EndIf}
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "This package requires 64-bit Windows."
    Abort
  ${EndIf}
  SetRegView 64
  SetShellVarContext current
  StrCpy $ExplorerOption 1
  StrCpy $StartOption 1
  StrCpy $DesktopOption 0
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge" "FileForgeOwner"
  ${If} $0 == "FileForge.714b3d10-c191-4149-a821-f1dd3f550cb8"
    ReadRegStr $INSTDIR HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge" "InstallLocation"
    ClearErrors
    ReadRegDWORD $2 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge" "ExplorerIntegration"
    ${IfNot} ${Errors}
      StrCpy $ExplorerOption $2
    ${EndIf}
    ClearErrors
    ReadRegDWORD $2 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge" "StartMenuShortcut"
    ${IfNot} ${Errors}
      StrCpy $StartOption $2
    ${EndIf}
    ClearErrors
    ReadRegDWORD $2 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge" "DesktopShortcut"
    ${IfNot} ${Errors}
      StrCpy $DesktopOption $2
    ${EndIf}
    ReadRegStr $1 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge" "DisplayVersion"
    MessageBox MB_OK "An existing FileForge $1 installation was found at:$\r$\n$INSTDIR$\r$\n$\r$\nThis setup will reinstall or upgrade that location. Close its FileForge windows before installing."
  ${EndIf}
FunctionEnd
Function OptionsPage
  nsDialogs::Create 1018
  Pop $Dialog
  ${If} $Dialog == error
    Abort
  ${EndIf}
  !insertmacro MUI_HEADER_TEXT "Installation options" "Choose optional integration for the current user only."
  ${NSD_CreateCheckbox} 0 12u 100% 22u "Add FileForge to the Explorer context menu"
  Pop $ExplorerCheck
  ${NSD_SetState} $ExplorerCheck $ExplorerOption
  ${NSD_CreateCheckbox} 0 44u 100% 22u "Create Start Menu shortcut"
  Pop $StartCheck
  ${NSD_SetState} $StartCheck $StartOption
  ${NSD_CreateCheckbox} 0 76u 100% 22u "Create desktop shortcut"
  Pop $DesktopCheck
  ${NSD_SetState} $DesktopCheck $DesktopOption
  ${NSD_CreateLabel} 0 120u 100% 32u "No administrator access, startup service, automatic updater or file association will be added."
  Pop $0
  nsDialogs::Show
FunctionEnd
Function OptionsLeave
  ${NSD_GetState} $ExplorerCheck $ExplorerOption
  ${NSD_GetState} $StartCheck $StartOption
  ${NSD_GetState} $DesktopCheck $DesktopOption
FunctionEnd
Section "FileForge"
  SetShellVarContext current
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File /oname=FileForge.SetupHost.exe "${HOST}"
  WriteUninstaller "$PLUGINSDIR\FileForge.Uninstall.exe"
  CreateShortcut /NoWorkingDir "$PLUGINSDIR\FileForge.StartMenu.lnk" "$INSTDIR\FileForge.Desktop.exe" "" "$INSTDIR\FileForge.Desktop.exe" 0
  CreateShortcut /NoWorkingDir "$PLUGINSDIR\FileForge.Desktop.lnk" "$INSTDIR\FileForge.Desktop.exe" "" "$INSTDIR\FileForge.Desktop.exe" 0
  SetOutPath "$PLUGINSDIR\payload"
  File /r "${PAYLOAD}\*"
  install_retry:
  nsExec::ExecToStack '"$PLUGINSDIR\FileForge.SetupHost.exe" install --payload "$PLUGINSDIR\payload\." --target "$INSTDIR\." --uninstaller "$PLUGINSDIR\FileForge.Uninstall.exe" --start-link "$PLUGINSDIR\FileForge.StartMenu.lnk" --desktop-link "$PLUGINSDIR\FileForge.Desktop.lnk" --explorer $ExplorerOption --start-menu $StartOption --desktop $DesktopOption'
  Pop $0
  Pop $1
  DetailPrint "$1"
  ${If} $0 == 10
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$1" IDRETRY install_retry
    Abort "Installation cancelled; close FileForge before retrying."
  ${EndIf}
  ${If} $0 != 0
    MessageBox MB_ICONSTOP "FileForge was not installed successfully:$\r$\n$1"
    Abort "Installation failed. Review the reported error."
  ${EndIf}
SectionEnd
Section "Uninstall"
  SetRegView 64
  SetShellVarContext current
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File /oname=FileForge.SetupHost.exe "${HOST}"
  uninstall_retry:
  nsExec::ExecToStack '"$PLUGINSDIR\FileForge.SetupHost.exe" uninstall --target "$INSTDIR\."'
  Pop $0
  Pop $1
  DetailPrint "$1"
  ${If} $0 == 10
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$1" IDRETRY uninstall_retry
    Abort "Uninstallation cancelled; close FileForge before retrying."
  ${EndIf}
  ${If} $0 != 0
    MessageBox MB_ICONSTOP "FileForge uninstallation is incomplete:$\r$\n$1"
    Abort "Uninstallation failed; unowned/modified files were not indiscriminately removed."
  ${EndIf}
SectionEnd