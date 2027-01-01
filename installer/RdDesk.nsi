Unicode true

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "WinVer.nsh"

!ifndef SF_SELECTED
  !define SF_SELECTED 1
!endif

!define APP_NAME "RD-Grid"
!define APP_VERSION "1.4.4"
!define APP_VERSION_QUAD "1.4.4.0"
!define APP_EXE "RD-Grid.exe"
!define PUBLISHER "RaymonDaiX"
!define PAYLOAD_FILE "..\RD-Grid.exe"
!define LEGACY_APP_EXE "Rd桌面整理.exe"
!define ICON_FILE "..\src\GridDesk.ico"
!define RUN_KEY "Software\Microsoft\Windows\CurrentVersion\Run"
!define UNINST_ROOT "Software\Microsoft\Windows\CurrentVersion\Uninstall"
!define MUTEX_NAME "Local\GridDesk_Desktop_v1"
!define URL_WIN10 "https://www.microsoft.com/zh-cn/software-download/windows10"
!define URL_DOTNET "https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0"

!define CLSID_ShellLink {00021401-0000-0000-C000-000000000046}
!define IID_IShellLinkW {000214F9-0000-0000-C000-000000000046}
!define IID_IPersistFile {0000010B-0000-0000-C000-000000000046}

!ifdef RD_TEST
  !define INSTALL_SUBDIR "RdDesktop-Test"
  !define OUT_FILE "..\dist\RD-Grid-test.exe"
  !define ORIGINAL_FILENAME "RD-Grid-test.exe"
  !define UNINST_KEY "GridDesk-Test"
  !define RUN_VALUE "GridDesk-Test"
  !define SHORTCUT_NAME "RD-Grid-Test"
  !define DISPLAY_NAME "RD-Grid 测试版"
  !define LEGACY_DISPLAY_NAME "Rd桌面整理 测试版"
  !define LEGACY_SHORTCUT_NAME "Rd桌面整理-Test"
!else
  !define INSTALL_SUBDIR "RdDesktop"
  !define OUT_FILE "..\dist\RD-Grid-${APP_VERSION}-x64-Setup.exe"
  !define ORIGINAL_FILENAME "RD-Grid-${APP_VERSION}-x64-Setup.exe"
  !define UNINST_KEY "GridDesk"
  !define RUN_VALUE "GridDesk"
  !define SHORTCUT_NAME "RD-Grid"
  !define DISPLAY_NAME "RD-Grid"
  !define LEGACY_DISPLAY_NAME "Rd桌面整理"
  !define LEGACY_SHORTCUT_NAME "Rd桌面整理"
!endif

Name "${DISPLAY_NAME}"
OutFile "${OUT_FILE}"
RequestExecutionLevel user
ManifestSupportedOS all
InstallDir "$LOCALAPPDATA\Programs\Raymondaix\${INSTALL_SUBDIR}"
SetCompress off
SetOverwrite on
Icon "${ICON_FILE}"
UninstallIcon "${ICON_FILE}"

VIProductVersion "${APP_VERSION_QUAD}"
VIAddVersionKey /LANG=2052 "ProductName" "${DISPLAY_NAME}"
VIAddVersionKey /LANG=2052 "FileDescription" "${DISPLAY_NAME} 安装程序"
VIAddVersionKey /LANG=2052 "FileVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=2052 "ProductVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=2052 "CompanyName" "${PUBLISHER}"
VIAddVersionKey /LANG=2052 "LegalCopyright" "Copyright (C) ${PUBLISHER}"
VIAddVersionKey /LANG=2052 "OriginalFilename" "${ORIGINAL_FILENAME}"

!define MUI_ABORTWARNING
!define MUI_ICON "${ICON_FILE}"
!define MUI_UNICON "${ICON_FILE}"
!define MUI_WELCOMEPAGE_TITLE "欢迎安装 ${DISPLAY_NAME} ${APP_VERSION}"
!define MUI_WELCOMEPAGE_TEXT "本向导将在当前用户目录安装 ${DISPLAY_NAME} ${APP_VERSION}。$\r$\n$\r$\n安装无需管理员权限，也不会修改系统级设置；应用布局数据保存在 %LOCALAPPDATA%\GridDesk，卸载时不会删除。$\r$\n$\r$\n点击“下一步”继续。"
!define MUI_FINISHPAGE_TITLE "${DISPLAY_NAME} 安装完成"
!define MUI_FINISHPAGE_TEXT "${DISPLAY_NAME} ${APP_VERSION} 已安装到：$\r$\n$INSTDIR"
!ifndef RD_TEST
  !define MUI_FINISHPAGE_RUN
  !define MUI_FINISHPAGE_RUN_FUNCTION RunAppAfterInstall
  !define MUI_FINISHPAGE_RUN_TEXT "运行 ${APP_NAME}"
!endif

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"

Section "主程序（必需）" SecMain
  SectionIn RO

  !ifndef RD_TEST
  recheck_running:
    Call CheckRunning
    ${If} $R8 == "1"
      ${If} ${Silent}
        SetErrorLevel 11
        Abort
      ${EndIf}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "检测到 ${APP_NAME} 正在运行。$\r$\n请从系统托盘退出程序后点击“重试”，或点击“取消”退出安装。" IDRETRY recheck_running
      Abort
    ${EndIf}
  !endif

  SetOutPath "$INSTDIR"
  CreateDirectory "$INSTDIR"

  ClearErrors
  File "${PAYLOAD_FILE}"
  IfErrors 0 copy_noerr
    Push "复制主程序失败。请检查磁盘空间和目录权限后重试。"
    Call FailInstall
  copy_noerr:

  IfFileExists "$INSTDIR\${APP_EXE}" exe_ok exe_missing
exe_missing:
  Push "主程序文件校验失败，安装未完成。"
  Call FailInstall
exe_ok:

  ClearErrors
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfErrors uninst_fail uninst_ok
uninst_fail:
  Push "写入卸载程序失败，安装未完成。"
  Call FailInstall
uninst_ok:

  IfFileExists "$INSTDIR\Uninstall.exe" uninst_file_ok uninst_file_missing
uninst_file_missing:
  Push "卸载程序校验失败，安装未完成。"
  Call FailInstall
uninst_file_ok:

  WriteRegStr HKCU "${UNINST_ROOT}\${UNINST_KEY}" "DisplayName" "${DISPLAY_NAME}"
  WriteRegStr HKCU "${UNINST_ROOT}\${UNINST_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINST_ROOT}\${UNINST_KEY}" "Publisher" "${PUBLISHER}"
  WriteRegStr HKCU "${UNINST_ROOT}\${UNINST_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_ROOT}\${UNINST_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE},0"
  WriteRegStr HKCU "${UNINST_ROOT}\${UNINST_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINST_ROOT}\${UNINST_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINST_ROOT}\${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_ROOT}\${UNINST_KEY}" "NoRepair" 1

  ClearErrors
  ReadRegStr $0 HKCU "${UNINST_ROOT}\${UNINST_KEY}" "DisplayName"
  ClearErrors
  StrCmp $0 "${DISPLAY_NAME}" reg_ok reg_fail
reg_fail:
  Push "写入卸载登记失败，安装未完成。"
  Call FailInstall
reg_ok:

  CreateDirectory "$SMPROGRAMS"

  ; 开始菜单主程序快捷方式：同名但指向其他位置时不覆盖
  StrCpy $R2 "$SMPROGRAMS\${SHORTCUT_NAME}.lnk"
  StrCpy $R3 "1"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call ReadShortcut
    ${If} $R1 != "$INSTDIR\${APP_EXE}"
      StrCpy $R3 "0"
    ${EndIf}
  ${EndIf}
  ${If} $R3 == "1"
    ClearErrors
    CreateShortCut "$R2" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0 SW_SHOWNORMAL "" "启动 ${DISPLAY_NAME}"
    ClearErrors
  ${EndIf}

  ; 开始菜单卸载快捷方式：同名但指向其他位置时不覆盖
  StrCpy $R2 "$SMPROGRAMS\卸载 ${SHORTCUT_NAME}.lnk"
  StrCpy $R3 "1"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call ReadShortcut
    ${If} $R1 != "$INSTDIR\Uninstall.exe"
      StrCpy $R3 "0"
    ${EndIf}
  ${EndIf}
  ${If} $R3 == "1"
    ClearErrors
    CreateShortCut "$R2" "$INSTDIR\Uninstall.exe" "" "$INSTDIR\Uninstall.exe" 0 SW_SHOWNORMAL "" "卸载 ${DISPLAY_NAME}"
    ClearErrors
  ${EndIf}

  Call ApplyOptionalComponents
SectionEnd

Section /o "随 Windows 登录自动启动" SecAutoStart
SectionEnd

Section /o "创建桌面快捷方式" SecDesktop
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecMain} "安装 ${APP_NAME} ${APP_VERSION} 主程序（必需）。"
  !insertmacro MUI_DESCRIPTION_TEXT ${SecAutoStart} "登录 Windows 时自动启动 ${APP_NAME}（写入当前用户启动项）。"
  !insertmacro MUI_DESCRIPTION_TEXT ${SecDesktop} "在当前用户桌面创建 ${APP_NAME} 快捷方式。"
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Function ApplyOptionalComponents
  ; 桌面快捷方式：默认不勾选；先读取目标，指向其他位置时不覆盖、不删除
  StrCpy $R2 "$DESKTOP\${SHORTCUT_NAME}.lnk"
  SectionGetFlags ${SecDesktop} $0
  IntOp $0 $0 & ${SF_SELECTED}
  ${If} $0 != 0
    StrCpy $R3 "1"
    ClearErrors
    ${If} ${FileExists} "$R2"
      StrCpy $R0 "$R2"
      Call ReadShortcut
      ${If} $R1 != "$INSTDIR\${APP_EXE}"
        StrCpy $R3 "0"
        DetailPrint "检测到同名桌面快捷方式指向其他位置，已跳过，未覆盖。"
      ${EndIf}
    ${EndIf}
    ${If} $R3 == "1"
      ClearErrors
      CreateShortCut "$R2" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0 SW_SHOWNORMAL "" "启动 ${DISPLAY_NAME}"
      ClearErrors
    ${EndIf}
  ${Else}
    ClearErrors
    ${If} ${FileExists} "$R2"
      StrCpy $R0 "$R2"
      Call ReadShortcut
      ${If} $R1 == "$INSTDIR\${APP_EXE}"
        Delete "$R2"
        ClearErrors
      ${EndIf}
    ${EndIf}
  ${EndIf}

  SectionGetFlags ${SecAutoStart} $0
  IntOp $0 $0 & ${SF_SELECTED}
  ${If} $0 != 0
    WriteRegStr HKCU "${RUN_KEY}" "${RUN_VALUE}" '"$INSTDIR\${APP_EXE}" --startup'
  ${Else}
    Call RemoveOwnStartup
  ${EndIf}

  Call CleanupLegacy
FunctionEnd

; 仅当旧版卸载登记确认指向本安装目录后，清理确实属于旧安装的快捷方式与旧主程序
Function CleanupLegacy
  ${If} $R5 != "1"
    Return
  ${EndIf}

  StrCpy $R2 "$SMPROGRAMS\${LEGACY_SHORTCUT_NAME}.lnk"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call ReadShortcut
    ${If} $R1 == "$INSTDIR\${LEGACY_APP_EXE}"
      Delete "$R2"
    ${EndIf}
  ${EndIf}

  StrCpy $R2 "$SMPROGRAMS\卸载 ${LEGACY_SHORTCUT_NAME}.lnk"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call ReadShortcut
    ${If} $R1 == "$INSTDIR\Uninstall.exe"
      Delete "$R2"
    ${EndIf}
  ${EndIf}

  StrCpy $R2 "$DESKTOP\${LEGACY_SHORTCUT_NAME}.lnk"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call ReadShortcut
    ${If} $R1 == "$INSTDIR\${LEGACY_APP_EXE}"
      Delete "$R2"
    ${EndIf}
  ${EndIf}

  ; 仅删除经版本信息确认为旧版 1.4.x 可执行文件的旧主程序，避免误删同名数据
  ClearErrors
  GetDLLVersion "$INSTDIR\${LEGACY_APP_EXE}" $0 $1
  IfErrors legacy_exe_keep
  IntOp $2 $0 >> 16
  IntOp $3 $0 & 0xFFFF
  ${If} $2 == 1
  ${AndIf} $3 == 4
    Delete "$INSTDIR\${LEGACY_APP_EXE}"
  ${EndIf}
legacy_exe_keep:
  ClearErrors
FunctionEnd

Function FailInstall
  Exch $0
  ${IfNot} ${Silent}
    MessageBox MB_ICONSTOP "$0"
  ${EndIf}
  SetErrorLevel 20
  Abort
FunctionEnd

!ifndef RD_TEST
Function CheckRunning
  StrCpy $R8 "0"
  System::Call 'kernel32::OpenMutexW(i 0x00100000, i 0, w "${MUTEX_NAME}") p .r0'
  ${If} $0 != 0
    StrCpy $R8 "1"
    System::Call 'kernel32::CloseHandle(p r0)'
  ${EndIf}
FunctionEnd

Function un.CheckRunning
  StrCpy $R8 "0"
  System::Call 'kernel32::OpenMutexW(i 0x00100000, i 0, w "${MUTEX_NAME}") p .r0'
  ${If} $0 != 0
    StrCpy $R8 "1"
    System::Call 'kernel32::CloseHandle(p r0)'
  ${EndIf}
FunctionEnd
!endif

; 标准 NSIS 3.11 没有内置 ReadShortcut 指令，这里用标准 System 插件读取 .lnk 目标。
; 输入：$R0 = 快捷方式路径；输出：$R1 = 目标路径（失败为空）
Function ReadShortcut
  Push $0
  Push $1
  Push $2
  Push $3
  StrCpy $R1 ""
  StrCpy $0 0
  StrCpy $1 0
  ClearErrors
  System::Call "ole32::CoCreateInstance(g '${CLSID_ShellLink}', p 0, i 1, g '${IID_IShellLinkW}', *p .r0) i .r2"
  ${If} $2 == 0
  ${AndIf} $0 != 0
    System::Call "$0->0(g '${IID_IPersistFile}', *p .r1) i .r2"
    ${If} $2 == 0
    ${AndIf} $1 != 0
      System::Call "$1->5(w R0, i 0) i .r2"
      ${If} $2 == 0
        System::Call "$0->3(w .r3, i ${NSIS_MAX_STRLEN}, p 0, i 0) i .r2"
        ${If} $2 == 0
          StrCpy $R1 "$3"
        ${EndIf}
      ${EndIf}
    ${EndIf}
  ${EndIf}
  ${If} $1 != 0
    System::Call "$1->2()"
  ${EndIf}
  ${If} $0 != 0
    System::Call "$0->2()"
  ${EndIf}
  ClearErrors
  Pop $3
  Pop $2
  Pop $1
  Pop $0
FunctionEnd

Function un.ReadShortcut
  Push $0
  Push $1
  Push $2
  Push $3
  StrCpy $R1 ""
  StrCpy $0 0
  StrCpy $1 0
  ClearErrors
  System::Call "ole32::CoCreateInstance(g '${CLSID_ShellLink}', p 0, i 1, g '${IID_IShellLinkW}', *p .r0) i .r2"
  ${If} $2 == 0
  ${AndIf} $0 != 0
    System::Call "$0->0(g '${IID_IPersistFile}', *p .r1) i .r2"
    ${If} $2 == 0
    ${AndIf} $1 != 0
      System::Call "$1->5(w R0, i 0) i .r2"
      ${If} $2 == 0
        System::Call "$0->3(w .r3, i ${NSIS_MAX_STRLEN}, p 0, i 0) i .r2"
        ${If} $2 == 0
          StrCpy $R1 "$3"
        ${EndIf}
      ${EndIf}
    ${EndIf}
  ${EndIf}
  ${If} $1 != 0
    System::Call "$1->2()"
  ${EndIf}
  ${If} $0 != 0
    System::Call "$0->2()"
  ${EndIf}
  ClearErrors
  Pop $3
  Pop $2
  Pop $1
  Pop $0
FunctionEnd

Function RemoveOwnStartup
  Push $0
  ClearErrors
  ReadRegStr $0 HKCU "${RUN_KEY}" "${RUN_VALUE}"
  ClearErrors
  StrCmp $0 '"$INSTDIR\${APP_EXE}" --startup' 0 check_legacy_startup
    DeleteRegValue HKCU "${RUN_KEY}" "${RUN_VALUE}"
    Goto startup_value_done
check_legacy_startup:
    StrCmp $R5 "1" 0 startup_value_done
    StrCmp $0 '"$INSTDIR\${LEGACY_APP_EXE}" --startup' 0 startup_value_done
    DeleteRegValue HKCU "${RUN_KEY}" "${RUN_VALUE}"
startup_value_done:
  Pop $0
FunctionEnd

!ifndef RD_TEST
Function RunAppAfterInstall
  IfSilent run_done
  Exec '"$INSTDIR\${APP_EXE}"'
run_done:
FunctionEnd
!endif

Function .onInit
  SetShellVarContext current
  ; 固定安装目录，忽略命令行 /D= 覆盖
  StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Raymondaix\${INSTALL_SUBDIR}"
  StrCpy $R7 "0"

  ; 只有旧版 1.4.3 卸载登记的名称、图标、位置与卸载命令都精确指向本安装目录，才视作可信的旧版升级
  StrCpy $R5 "0"
  ClearErrors
  ReadRegStr $0 HKCU "${UNINST_ROOT}\${UNINST_KEY}" "InstallLocation"
  ClearErrors
  ReadRegStr $1 HKCU "${UNINST_ROOT}\${UNINST_KEY}" "UninstallString"
  ClearErrors
  ReadRegStr $2 HKCU "${UNINST_ROOT}\${UNINST_KEY}" "DisplayName"
  ClearErrors
  ReadRegStr $3 HKCU "${UNINST_ROOT}\${UNINST_KEY}" "DisplayIcon"
  ClearErrors
  ${If} $0 == "$INSTDIR"
  ${AndIf} $1 == '"$INSTDIR\Uninstall.exe"'
  ${AndIf} $2 == "${LEGACY_DISPLAY_NAME}"
  ${AndIf} $3 == "$INSTDIR\${LEGACY_APP_EXE},0"
    StrCpy $R5 "1"
  ${EndIf}

  !ifdef RD_TEST
    StrCpy $1 $CMDLINE
    ClearErrors
    System::Call 'shlwapi::StrStrIW(w r1, w "/AUTOSTART=1") p .r0'
    ClearErrors
    ${If} $0 != 0
      StrCpy $R7 "1"
    ${Else}
      ClearErrors
      System::Call 'shlwapi::StrStrIW(w r1, w "/AUTOSTART=0") p .r0'
      ClearErrors
      ${If} $0 != 0
        StrCpy $R7 "2"
      ${EndIf}
    ${EndIf}
  !endif

  StrCpy $R6 "0"
  ${If} ${RunningX64}
  ${AndIf} ${AtLeastWin10}
  ${AndIf} ${AtLeastBuild} 14393
  ${AndIfNot} ${IsServerOS}
    StrCpy $R6 "1"
  ${EndIf}

  ${If} $R6 == "0"
    ${If} ${Silent}
      SetErrorLevel 10
      Abort
    ${EndIf}
    MessageBox MB_YESNO|MB_ICONEXCLAMATION "本安装包支持 Windows 10 1607 x64（内部版本 14393）及以上系统，兼容 Windows 10 与 Windows 11。$\r$\n$\r$\n当前系统不符合要求。是否打开微软 Windows 10 官方下载页面？$\r$\n点击“否”将直接退出安装。" IDNO os_no_open
    ExecShell "open" "${URL_WIN10}"
os_no_open:
    Abort
  ${EndIf}

  !ifndef RD_TEST
  init_running_check:
    Call CheckRunning
    ${If} $R8 == "1"
      ${If} ${Silent}
        SetErrorLevel 11
        Abort
      ${EndIf}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "检测到 ${APP_NAME} 正在运行。$\r$\n请从系统托盘退出程序后点击“重试”，或点击“取消”退出安装。" IDRETRY init_running_check
      Abort
    ${EndIf}
  !endif

  StrCpy $R9 "0"
  ClearErrors
  FindFirst $0 $1 "$PROGRAMFILES64\dotnet\shared\Microsoft.WindowsDesktop.App\10.*"
  ${If} $0 != ""
    StrCpy $R9 "1"
    FindClose $0
    ClearErrors
  ${Else}
    ClearErrors
    StrCpy $2 0
  dotnet_enum:
    ClearErrors
    EnumRegValue $3 HKLM64 "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App" $2
    ClearErrors
    StrCmp $3 "" dotnet_enum_done
      StrCpy $4 $3 3
      StrCmp $4 "10." 0 dotnet_next
        StrCpy $R9 "1"
        Goto dotnet_enum_done
  dotnet_next:
      IntOp $2 $2 + 1
      Goto dotnet_enum
  dotnet_enum_done:
  ${EndIf}
  ClearErrors

  ${If} $R9 == "0"
    ${IfNot} ${Silent}
      MessageBox MB_YESNO|MB_ICONINFORMATION|MB_DEFBUTTON2 "未检测到 .NET Desktop Runtime 10 (x64)。$\r$\n$\r$\n本安装包已内置所需运行时，可直接离线安装，无需联网下载。$\r$\n$\r$\n是否打开微软 .NET 10 官方下载页面？（默认不下载）" IDNO dotnet_no_open
      ExecShell "open" "${URL_DOTNET}"
dotnet_no_open:
    ${EndIf}
  ${EndIf}

  StrCpy $R8 "0"
  ClearErrors
  ReadRegStr $0 HKCU "${RUN_KEY}" "${RUN_VALUE}"
  ClearErrors
  StrCmp $0 '"$INSTDIR\${APP_EXE}" --startup' 0 check_legacy_autostart
    StrCpy $R8 "1"
    Goto autostart_detected
check_legacy_autostart:
    StrCmp $R5 "1" 0 autostart_detected
    StrCmp $0 '"$INSTDIR\${LEGACY_APP_EXE}" --startup' 0 autostart_detected
    StrCpy $R8 "1"
autostart_detected:
  !ifdef RD_TEST
    ${If} $R7 == "1"
      StrCpy $R8 "1"
    ${ElseIf} $R7 == "2"
      StrCpy $R8 "0"
    ${EndIf}
  !endif
  ${If} $R8 == "1"
    SectionSetFlags ${SecAutoStart} ${SF_SELECTED}
  ${Else}
    SectionSetFlags ${SecAutoStart} 0
  ${EndIf}

  ; 已有指向本安装目录新主程序的桌面快捷方式时保留原勾选；旧版快捷方式指向旧主程序时同样保留
  StrCpy $R4 "0"
  StrCpy $R2 "$DESKTOP\${SHORTCUT_NAME}.lnk"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call ReadShortcut
    ${If} $R1 == "$INSTDIR\${APP_EXE}"
      StrCpy $R4 "1"
    ${EndIf}
  ${EndIf}
  ${If} $R4 == "0"
  ${AndIf} $R5 == "1"
    StrCpy $R2 "$DESKTOP\${LEGACY_SHORTCUT_NAME}.lnk"
    ClearErrors
    ${If} ${FileExists} "$R2"
      StrCpy $R0 "$R2"
      Call ReadShortcut
      ${If} $R1 == "$INSTDIR\${LEGACY_APP_EXE}"
        StrCpy $R4 "1"
      ${EndIf}
    ${EndIf}
  ${EndIf}
  ${If} $R4 == "1"
    SectionSetFlags ${SecDesktop} ${SF_SELECTED}
  ${Else}
    SectionSetFlags ${SecDesktop} 0
  ${EndIf}
FunctionEnd

Function un.onInit
  SetShellVarContext current

  ; 仅当注册的 InstallLocation/UninstallString 与固定安装路径一致时继续卸载
  StrCpy $R9 "$LOCALAPPDATA\Programs\Raymondaix\${INSTALL_SUBDIR}"
  ClearErrors
  ReadRegStr $0 HKCU "${UNINST_ROOT}\${UNINST_KEY}" "InstallLocation"
  ClearErrors
  ClearErrors
  ReadRegStr $1 HKCU "${UNINST_ROOT}\${UNINST_KEY}" "UninstallString"
  ClearErrors
  ${If} $0 != "$R9"
  ${OrIf} $1 != '"$R9\Uninstall.exe"'
    ${If} ${Silent}
      SetErrorLevel 12
      Abort
    ${EndIf}
    MessageBox MB_ICONSTOP "未找到有效的安装登记，或安装路径不匹配。为保护您的文件，已取消卸载。"
    Abort
  ${EndIf}
  StrCpy $INSTDIR "$R9"

  ${IfNot} ${Silent}
    MessageBox MB_YESNO|MB_ICONQUESTION "确定要卸载 ${DISPLAY_NAME} ${APP_VERSION} 吗？$\r$\n$\r$\n卸载将移除程序文件、快捷方式和所属启动项，但会保留 %LOCALAPPDATA%\GridDesk 中的布局数据和您的其他文件。" IDYES un_confirm_ok
    Abort
un_confirm_ok:
  ${EndIf}

  !ifndef RD_TEST
  un_recheck:
    Call un.CheckRunning
    ${If} $R8 == "1"
      ${If} ${Silent}
        SetErrorLevel 11
        Abort
      ${EndIf}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "检测到 ${APP_NAME} 正在运行。$\r$\n请从系统托盘退出程序后点击“重试”，或点击“取消”退出卸载。" IDRETRY un_recheck
      Abort
    ${EndIf}
  !endif
FunctionEnd

Section "Uninstall"
  SetShellVarContext current

  ; 只删除目标仍指向本安装目录的快捷方式
  StrCpy $R2 "$SMPROGRAMS\${SHORTCUT_NAME}.lnk"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call un.ReadShortcut
    ${If} $R1 == "$INSTDIR\${APP_EXE}"
      Delete "$R2"
    ${EndIf}
  ${EndIf}

  StrCpy $R2 "$SMPROGRAMS\卸载 ${SHORTCUT_NAME}.lnk"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call un.ReadShortcut
    ${If} $R1 == "$INSTDIR\Uninstall.exe"
      Delete "$R2"
    ${EndIf}
  ${EndIf}

  StrCpy $R2 "$DESKTOP\${SHORTCUT_NAME}.lnk"
  ClearErrors
  ${If} ${FileExists} "$R2"
    StrCpy $R0 "$R2"
    Call un.ReadShortcut
    ${If} $R1 == "$INSTDIR\${APP_EXE}"
      Delete "$R2"
    ${EndIf}
  ${EndIf}

  ClearErrors
  ReadRegStr $0 HKCU "${RUN_KEY}" "${RUN_VALUE}"
  ClearErrors
  StrCmp $0 '"$INSTDIR\${APP_EXE}" --startup' 0 un_startup_keep
    DeleteRegValue HKCU "${RUN_KEY}" "${RUN_VALUE}"
un_startup_keep:

  DeleteRegKey HKCU "${UNINST_ROOT}\${UNINST_KEY}"

  Delete "$INSTDIR\${APP_EXE}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
