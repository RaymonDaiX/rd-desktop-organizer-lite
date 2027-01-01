using GridDesk;
int count=0;
void Check(bool ok,string name)
{
    if(!ok) throw new Exception(name);
    Console.WriteLine($"PASS  {++count}  {name}");
}
bool Near(LayoutRect r,double x,double y,double w,double h)=>
    Math.Abs(r.X-x)<0.01 && Math.Abs(r.Y-y)<0.01 && Math.Abs(r.Width-w)<0.01 && Math.Abs(r.Height-h)<0.01;
Check(Layout.Title(@"D:\AutoCAD 2026 - 简体中文 (Simplified Chinese).lnk")=="AutoCad" && Layout.Title(@"D:\AutoCAD LT.lnk")=="AutoCAD LT","short product names, preserve variants");
Check(Layout.Title(@"D:\3ds Max 2027.lnk")=="3ds Max" && Layout.Title(@"D:\Blender 5.3.lnk")=="Blender","preserve meaningful digits");
Check(AppOriginResolver.Classify(@"%WINDIR%\System32\notepad.exe")==AppOrigin.Windows,"Windows application");
Check(AppOriginResolver.Classify(@"%WINDIR%Tasks\notepad.exe")==AppOrigin.ThirdParty,"non-system path with same prefix");
Check(AppOriginResolver.Classify(@"%ProgramFiles%\WindowsApps\Microsoft.WindowsCalculator_2.1.0_x64__8wekyb3d8bbwe\CalculatorApp.exe")==AppOrigin.Windows,"builtin package");
Check(AppOriginResolver.Classify(@"%WINDIR%\explorer.exe",@"shell:AppsFolder\Contoso.Draw_abcd!App")==AppOrigin.ThirdParty,"third party packaged shortcut");
Check(AppOriginResolver.Classify(@"shell:AppsFolder\Microsoft.Windows.Photos_8wekyb3d8bbwe!App")==AppOrigin.Windows,"Windows Photos");
Check(AppOriginResolver.Classify(@"D:\docs\win.txt")==AppOrigin.Other,"regular file unaffected");
string Repo(string relative,[System.Runtime.CompilerServices.CallerFilePath] string source="")=>File.ReadAllText(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!,relative)));
var nsi=Repo("../installer/RdDesk.nsi");
Check(nsi.Contains("${AtLeastWin10}") && nsi.Contains("${AtLeastBuild} 14393") && nsi.Contains("${RunningX64}") && nsi.Contains("${AndIfNot} ${IsServerOS}")
    && !nsi.Contains("AtLeastWin11") && !nsi.Contains("22621") && nsi.Contains("Windows 10 1607 x64（内部版本 14393）") && !nsi.Contains("仅支持 Windows 11"),"installer accepts Windows 10 1607 x64 and later");
var csproj=Repo("../src/GridDesk.csproj");
Check(csproj.Contains("<TargetFramework>net10.0-windows10.0.22621.0</TargetFramework>") && csproj.Contains("<SupportedOSPlatformVersion>10.0.14393.0</SupportedOSPlatformVersion>") && csproj.Contains("<Version>1.4.4</Version>") && csproj.Contains("<IncludeSourceRevisionInInformationalVersion>false</IncludeSourceRevisionInInformationalVersion>"),"keep 22621 target with 14393 minimum and version 1.4.4 without source revision suffix");
Check(csproj.Contains("<AssemblyName>RD-Grid</AssemblyName>") && csproj.Contains("<Product>RD-Grid</Product>") && csproj.Contains("<AssemblyTitle>RD-Grid</AssemblyTitle>") && csproj.Contains("<RootNamespace>GridDesk</RootNamespace>") && csproj.Contains("<Company>RaymonDaiX</Company>"),"product identity is RD-Grid with separate author signature and GridDesk namespace");
var glass=Repo("../src/GlassLayer.cs");
Check(glass.Contains("[SupportedOSPlatform(\"windows10.0.22000.0\")]") && glass.Contains("SetRadius(float") && glass.Contains("Resize(w,h,radius)"),"glass layer marked Windows 11 only and resyncs size and radius on every show");
var effects=Repo("../src/WindowEffects.cs");
Check(effects.Contains("[MethodImpl(MethodImplOptions.NoInlining)]") && effects.Contains("OperatingSystem.IsWindowsVersionAtLeast(10,0,22000)") && effects.Contains("glassUnavailable") && effects.Contains("Set(19,dark)") && effects.Contains("return dpi==0?96:dpi") && effects.Contains("catch(EntryPointNotFoundException){return 96;}"),"runtime guards for glass, corner, dark mode and DPI");
Check(effects.Contains("Set(34,borderNone)") && effects.Contains("window.Background=Brushes.Transparent") && effects.Contains("DpiChanged+=") && effects.Contains("look.GlassBorder"),"Win11 border suppression, transparent background and glass resync hooks aligned with RdDock");
var cardSource=Repo("../src/Card.cs");
var looseSource=Repo("../src/Loose.cs");
var dragData=Repo("../src/DragData.cs");
var dropSource=Repo("../src/DesktopDrop.cs");
Check(nsi.Contains("!define APP_VERSION \"1.4.4\"") && nsi.Contains("!define APP_VERSION_QUAD \"1.4.4.0\""),"installer version matches 1.4.4");
Check(nsi.Contains("!define APP_NAME \"RD-Grid\"") && nsi.Contains("!define APP_EXE \"RD-Grid.exe\"") && nsi.Contains("!define PAYLOAD_FILE \"..\\RD-Grid.exe\"") && nsi.Contains("!define DISPLAY_NAME \"RD-Grid\"") && nsi.Contains("!define SHORTCUT_NAME \"RD-Grid\"") && nsi.Contains("RD-Grid-${APP_VERSION}-x64-Setup.exe") && nsi.Contains("Programs\\Raymondaix\\${INSTALL_SUBDIR}") && nsi.Contains("!define INSTALL_SUBDIR \"RdDesktop\"") && nsi.Contains("!define UNINST_KEY \"GridDesk\"") && nsi.Contains("!define RUN_VALUE \"GridDesk\""),"installer uses RD-Grid names, 1.4.4 and compatible install path and keys");
Check(nsi.Contains("!define LEGACY_APP_EXE \"Rd桌面整理.exe\"") && nsi.Contains("check_legacy_autostart") && nsi.Contains("CleanupLegacy") && nsi.Contains("!define LEGACY_SHORTCUT_NAME") && nsi.Contains("InstallLocation"),"installer migrates verified legacy startup and shortcuts only for the same install");
Check(nsi.Contains("!define LEGACY_DISPLAY_NAME \"Rd桌面整理\"") && nsi.Contains("!define LEGACY_DISPLAY_NAME \"Rd桌面整理 测试版\"") && nsi.Contains("ReadRegStr $2 HKCU \"${UNINST_ROOT}\\${UNINST_KEY}\" \"DisplayName\"") && nsi.Contains("ReadRegStr $3 HKCU \"${UNINST_ROOT}\\${UNINST_KEY}\" \"DisplayIcon\"") && nsi.Contains("${AndIf} $3 == \"$INSTDIR\\${LEGACY_APP_EXE},0\""),"legacy upgrade requires exact 1.4.3 display name and icon");
Check(nsi.Contains("GetDLLVersion \"$INSTDIR\\${LEGACY_APP_EXE}\" $0 $1") && nsi.Contains("IfErrors legacy_exe_keep") && nsi.Contains("${If} $2 == 1") && nsi.Contains("${AndIf} $3 == 4"),"legacy executable is deleted only after version 1.4.x verification");
Check(nsi.Contains("StrCpy $R2 \"$DESKTOP\\${SHORTCUT_NAME}.lnk\"") && nsi.Contains("${If} $R4 == \"0\"") && nsi.Contains("${AndIf} $R5 == \"1\""),"same-version reinstall preserves checked desktop shortcut");
Check(dragData.Contains("DataFormats.FileDrop") && dragData.Contains("DesktopDragFormats.PreferredDropEffect") && dragData.Contains("new MemoryStream(DragPayload.PreferredDropEffectBytes())"),
    "drag payload publishes standard FileDrop/CF_HDROP with copy-only preferred drop effect");
Check(looseSource.Contains("DragData.Create(path,(DesktopDragFormats.Loose,path))") && looseSource.Contains("DragDrop.DoDragDrop(this,data,DragDropEffects.Copy)")
    && !looseSource.Contains("DragDropEffects.Copy|DragDropEffects.Link") && looseSource.Contains("DesktopDrop.TryBlankDesktopAtCursor(hwnd,out int px,out int py)")
    && looseSource.Contains("PreviewQueryContinueDrag+=Guard") && looseSource.Contains("q.Action=DragAction.Cancel;q.Handled=true;")
    && looseSource.Contains("if(dropPoint is Point released && !escape") && looseSource.Contains("app.MoveLooseTo(this,path,Left+released.X-anchor.X,Top+released.Y-anchor.Y)")
    && looseSource.Contains("DragDropKeyStates.LeftMouseButton"),"loose icon drag keeps private format, adds copy-only FileDrop, cancels desktop OLE drop and only moves on real blank desktop");
Check(!looseSource.Contains("Math.Clamp(target.X,SystemParameters.VirtualScreenLeft") && looseSource.Contains("LoosePlacement.ResolveDrag") && looseSource.Contains("LoosePlacement.NearestFreeAnywhere(saved,destination,areas,occupied)"),
    "loose placement avoids overlap and no longer clamps drops blindly to the virtual screen");
Check(looseSource.Contains("if(!SameTopLeft(saved,target))") && looseSource.Contains("State.Positions[path]=[target.X,target.Y];dirty=true")
    && looseSource.Contains("if(dirty)Save();") && looseSource.Contains("!LoosePlacement.Collides(saved,widgetRects) && !LoosePlacement.Collides(saved,keptRects)"),
    "startup/refresh repair reserves non-conflicting positions first and persists only corrected coordinates");
Check(cardSource.Contains("DragData.Create(value,(format,value))") && cardSource.Contains("new DataObject(format,value)")
    && cardSource.Contains("var allowed=fileItem?DragDropEffects.Copy:DragDropEffects.Move") && cardSource.Contains("e.Data.GetDataPresent(ItemFormat)")
    && cardSource.Contains("allowed & DragDropEffects.Copy"),"card files drag with copy-only FileDrop while titles and internal ordering keep private formats");
Check(!cardSource.Contains("DoDragDrop(source,new DataObject(format,value),DragDropEffects.Move)"),"card drag no longer sends a private-only move payload");
Check(cardSource.Contains("PreviewQueryContinueDrag+=guard") && cardSource.Contains("DesktopDrop.IsBlankDesktopAtCursor(hwnd)")
    && cardSource.Contains("q.Action=DragAction.Cancel;q.Handled=true;"),"card drag cancels OLE drop on blank desktop instead of copying source files");
Check(cardSource.Contains("else if(data.GetData(DataFormats.FileDrop) is string[] files)")
    && cardSource.Contains("app.StateMove(files.Where(f=>Path.IsPathFullyQualified(f) && !SortRules.IsIgnored(f)),section,before)"),
    "card keeps external FileDrop intake while internal private formats keep priority");
Check(dropSource.Contains("Progman") && dropSource.Contains("WorkerW") && dropSource.Contains("WindowFromPoint") && dropSource.Contains("GetAncestor"),
    "desktop hit-test distinguishes Explorer desktop from external windows");
var widgetSource=Repo("../src/Widget.cs");
Check(!cardSource.Contains("DragMove()") && cardSource.Contains("AttachHeaderDrag(header"),"desktop widget header drag no longer relies on DragMove");
var dragStart=effects.IndexOf("AttachHeaderDrag(FrameworkElement header,Action? onDoubleClick)");
var dragEnd=effects.IndexOf("nint Hook(",dragStart);
var drag=dragStart>=0&&dragEnd>dragStart?effects[dragStart..dragEnd]:"";
Check(drag.Contains("GetCursorPos") && drag.Contains("GetWindowRect") && drag.Contains("CaptureMouse()") && drag.Contains("LostMouseCapture") && drag.Contains("HoverHold()") && drag.Contains("HoverRelease()")
    && drag.Contains("SetWindowPos(hwnd,0,target.L,target.T,0,0,SWP_NOSIZE|SWP_NOZORDER|SWP_NOACTIVATE)") && drag.Contains("SyncGlass()") && drag.Contains("GetKeyState(0x10)>=0")
    && drag.Contains("DragBox.Move(startRect,dx,dy)") && drag.Contains("SnapMove(hwnd,proposed)") && drag.Contains("ParentButton(e.OriginalSource)") && drag.Contains("ClickCount==2"),
    "pointer-captured header drag uses physical coordinates, snap, Win11 glass sync and ignores buttons");
Check(effects.Contains("Box SnapMove(nint hwnd,Box box)") && effects.Contains("else snapped=SnapMove(hwnd,box)"),"native WM_MOVING and direct drag share SnapMove");
var clipStart=effects.IndexOf("public void Clip(int radius)");
var clipEnd=effects.IndexOf("void Apply(",clipStart);
var clipText=clipStart>=0&&clipEnd>clipStart?effects[clipStart..clipEnd]:"";
Check(clipText.Contains("!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return;") && clipText.Contains("SetWindowRgn") && clipText.Contains("CreateRoundRectRgn"),
    "clip skips SetWindowRgn on Windows 10 and keeps Win11 rounded region");
Check(widgetSource.Contains("CommitPhysicalPosition"),"widget records the final physical drag position");
Check(!widgetSource.Contains("TransformFromDevice.M11")
    && widgetSource.Contains("target.TransformFromDevice.Transform(new Point(physicalX,physicalY))")
    && widgetSource.Contains("new Point(physicalX,physicalY)"),
    "widget converts physical drag coordinates with TransformFromDevice, never M11 division");
Check(DragBox.ToDip(800,600,1,1)==(800,600),"100% DPI keeps physical coordinates");
Check(DragBox.ToDip(1000,750,1.25,1.25)==(800,600),"125% DPI converts physical pixels to DIPs");
Check(DragBox.ToDip(1200,900,1.5,1.5)==(800,600),"150% DPI converts physical pixels to DIPs");
Check(DragBox.ToDip(1600,1200,2,2)==(800,600),"200% DPI converts physical pixels to DIPs");
Check(DragBox.ToDip(-2400,-1800,1.5,2)==(-1600,-900),"negative secondary-monitor coordinates convert at high DPI");
Check(DragBox.ToDip(1250,-750,1.25,1.5)==(1000,-500),"mixed per-axis DPI scales convert independently");
Check(DragBox.ToDip(640,480,0,-1)==(640,480),"invalid DPI scale falls back to 100%");
var desktopWork=new LayoutRect(0,0,1920,1040);
var freeDrop=LoosePlacement.NearestFree(new LayoutRect(300,200,96,94),desktopWork,Array.Empty<LayoutRect>());
Check(freeDrop is { } keptFree && keptFree==new LayoutRect(300,200,96,94),"blank desktop drag keeps the requested free position");
var edgeDrop=LoosePlacement.NearestFree(new LayoutRect(1900,1030,96,94),desktopWork,Array.Empty<LayoutRect>());
Check(edgeDrop is { } clampedDrop && clampedDrop==new LayoutRect(1824,946,96,94),"loose icon drop is clamped inside the monitor work area");
var looseA=new LayoutRect(300,200,96,94);
var aroundLoose=LoosePlacement.NearestFree(looseA,desktopWork,new[]{looseA});
Check(aroundLoose is { } shiftedLoose && shiftedLoose==new LayoutRect(300,106,96,94)
    && !LoosePlacement.Overlaps(shiftedLoose,looseA) && LoosePlacement.Inside(shiftedLoose,desktopWork),
    "conflicting loose icon moves to the nearest free slot");
var cardArea=new LayoutRect(250,150,390,310);
var aroundCard=LoosePlacement.NearestFree(new LayoutRect(300,200,96,94),desktopWork,new[]{cardArea});
Check(aroundCard is { } shiftedCard && !LoosePlacement.Overlaps(shiftedCard,cardArea) && LoosePlacement.Inside(shiftedCard,desktopWork),
    "loose icon drop avoids desktop cards");
var fullWork=new LayoutRect(0,0,96,94);
var occupiedFull=new[]{new LayoutRect(0,0,96,94)};
var fallbackSpot=new LayoutRect(500,400,96,94);
Check(LoosePlacement.NearestFree(new LayoutRect(0,0,96,94),fullWork,occupiedFull) is null
    && LoosePlacement.ResolveDrag(new LayoutRect(0,0,96,94),fullWork,occupiedFull,fallbackSpot)==fallbackSpot,
    "conflict without free space reverts to the original position");
var firstLegacy=new LayoutRect(0,0,96,94);
var repairedLegacy=LoosePlacement.NearestFree(new LayoutRect(0,0,96,94),desktopWork,new[]{firstLegacy});
Check(repairedLegacy is { } repaired && repaired==new LayoutRect(0,94,96,94) && !LoosePlacement.Overlaps(firstLegacy,repaired),
    "legacy overlapping [0,0] icons keep the first and move only the conflicting one");
Check(LoosePlacement.NearestFree(new LayoutRect(600,300,96,94),desktopWork,new[]{firstLegacy})==new LayoutRect(600,300,96,94),
    "non-conflicting saved loose icon position is preserved exactly");
var primaryArea=new LayoutRect(0,0,1920,1040);
var leftArea=new LayoutRect(-1920,0,1920,1040);
var screenAreas=new[]{primaryArea,leftArea};
Check(LoosePlacement.AreaAt(screenAreas,500,500)==primaryArea && LoosePlacement.AreaAt(screenAreas,-1800,300)==leftArea
    && LoosePlacement.AreaAt(screenAreas,5000,500) is null,"work area lookup supports multi-monitor and negative coordinates");
Check(LoosePlacement.NearestArea(screenAreas,5000,500)==primaryArea && LoosePlacement.NearestArea(screenAreas,-5000,300)==leftArea,
    "nearest work area fallback respects monitor placement");
var fullPrimary=new LayoutRect(0,0,96,94);
var secondaryArea=new LayoutRect(500,0,400,300);
Check(LoosePlacement.NearestFreeAnywhere(new LayoutRect(0,0,96,94),fullPrimary,new[]{fullPrimary,secondaryArea},new[]{fullPrimary})==new LayoutRect(500,0,96,94),
    "full monitor falls back to the nearest free slot on another monitor");
Check(Near(LoosePlacement.MapWorkArea(-1920,0,1920,1080,new LayoutRect(0,0,1920,1040),new LayoutRect(0,0,1536,832)),-1536,0,1536,864),
    "125% DPI negative secondary work area maps to logical pixels");
Check(Near(LoosePlacement.MapWorkArea(-1920,0,1920,1080,new LayoutRect(0,0,1920,1050),new LayoutRect(0,0,1280,700)),-1280,0,1280,720),
    "150% DPI negative secondary work area maps to logical pixels");
Check(Near(LoosePlacement.MapWorkArea(1920,0,2560,1400,new LayoutRect(0,0,1920,1100),new LayoutRect(0,0,960,550)),960,0,1280,700),
    "200% DPI right-hand secondary work area maps to logical pixels");
Check(Near(LoosePlacement.MapWorkArea(0,0,1920,1040,new LayoutRect(0,0,1920,1080),new LayoutRect(0,0,1536,864)),0,0,1536,832),
    "work area mapping excludes the taskbar height");
Check(DesktopDrop.IsDesktopClass("Progman") && DesktopDrop.IsDesktopClass("WorkerW")
    && !DesktopDrop.IsDesktopClass("Shell_TrayWnd") && !DesktopDrop.IsDesktopClass("HwndWrapper[GridDesk]") && !DesktopDrop.IsDesktopClass(null),
    "desktop surface detection accepts only Explorer desktop classes");
var root=Directory.CreateTempSubdirectory("GridDesk-tests-");
try
{
    Box work=new(0,0,1920,1080);
    Box original=new(500,400,890,710);
    Box Resize(Box p,int edge,bool compact=false,bool folded=false)=>GridSteps.Resize(p,original,edge,1,compact,folded,work);
    Check(Resize(original with{R=935},2)==original,"stay at 4 columns inside the threshold");
    var wider=Resize(original with{R=950},2);
    Check(wider==original with{R=980},"resize by one 90-unit column");
    Check(GridSteps.Resize(original with{R=931},wider,2,1,false,false,work)==wider,"prevent jitter at the same boundary");
    Check(Resize(original with{B=765},6)==original with{B=790},"resize by one 80-unit row");
    Check(Resize(new(411,321,890,710),4)==new Box(410,320,890,710),"top left resizing anchors bottom right");
    Check(Resize(new(500,400,986,790),8)==new Box(500,400,980,790),"diagonal changes both axes");
    Check(Resize(original with{B=780},6,false,true)==original,"folded height unchanged");
    Check(Resize(original with{R=1020,B=750},8,true)==original with{R=1070,B=750},"list steps use list metrics");
    Check(GridSteps.Resize(new(-1920,0,-1198,588),new(-1920,0,-1335,465),8,1.5,false,false,new(-1920,0,0,1080))==new Box(-1920,0,-1200,585),"scaled negative monitor");
    Box peer=new(200,100,500,300);
    Box Snap(Box b)=>Magnet.Snap(b,work,[peer],16,18);
    Check(Snap(new(510,109,810,309))==new Box(516,100,816,300),"right neighbor and top edge");
    Check(Snap(new(202,310,482,480))==new Box(200,316,480,486),"below and left alignment");
    Check(Snap(new(504,800,804,950))==new Box(504,800,804,950),"ignore distant peers");
    Check(Snap(new(8,0,308,200))==new Box(16,16,316,216),"screen corner");
    Check(Snap(new(1603,855,1903,1055))==new Box(1604,864,1904,1064),"bottom right work area");
    Check(Magnet.Snap(new(-1917,10,-1517,310),new(-1920,0,0,1080),[],16,18)==new Box(-1904,16,-1504,316),"negative monitor coordinates");
    Check(Snap(new(291,324,491,494))==new Box(300,316,500,486),"right edge with different sizes");
    Check(DragBox.Move(new(500,400,890,710),42,-18)==new Box(542,382,932,692),"drag box applies physical cursor delta without drift");
    Check(DragBox.Compute(new(506,109,806,309),100,100,104,100,true,work,[peer],16,18)==new Box(516,100,816,300),"drag box reuses magnet snap");
    Check(DragBox.Compute(new(506,109,806,309),100,100,104,100,false,work,[peer],16,18)==new Box(510,109,810,309),"drag box skips magnet while shift held");
    Check(DragBox.Compute(new(500,400,890,710),100,100,100,100,true,work,[peer],16,18)==new Box(500,400,890,710),"drag box with zero delta does not move");
    string[] paths=new[]{"ChatGpt.LNK","Blender 5.3.lnk","Example.url","foo.ZIP","Steam.lnk","draft.psd","notes.docx","clip.PrProj","README"}
        .Select(n=>Path.Combine(root.FullName,n)).ToArray();
    foreach(var f in paths) File.WriteAllText(f,"content");
    var folder=root.CreateSubdirectory("project.ZIP").FullName;
    var dragFile=Path.Combine(root.FullName,"拖拽 测试.txt");
    File.WriteAllText(dragFile,"drag");
    var payload=DragPayload.SingleAbsoluteFile(dragFile);
    Check(payload is {Length:1} && payload[0]==Path.GetFullPath(dragFile) && Path.IsPathFullyQualified(payload[0]),
        "FileDrop payload exposes the real absolute path");
    var dotted=Path.Combine(root.FullName,"sub","..","拖拽 测试.txt");
    Check(DragPayload.SingleAbsoluteFile(dotted) is {Length:1} normalized && normalized[0]==Path.GetFullPath(dragFile),
        "FileDrop payload normalizes to a canonical absolute path");
    Check(DragPayload.SingleAbsoluteFile("relative.txt") is null
        && DragPayload.SingleAbsoluteFile(Path.Combine(root.FullName,"missing.txt")) is null,
        "relative or missing paths are not published as FileDrop");
    Check(DragPayload.SingleAbsoluteFile(folder) is {Length:1} folderPayload && folderPayload[0]==folder,
        "folders are published as CF_HDROP paths");
    var preferred=DragPayload.PreferredDropEffectBytes();
    Check(preferred.SequenceEqual(new byte[]{1,0,0,0}) && DesktopDragFormats.EffectCopy==1
        && (DesktopDragFormats.EffectCopy & DesktopDragFormats.EffectMove)==0 && (DesktopDragFormats.EffectCopy & DesktopDragFormats.EffectLink)==0,
        "preferred drop effect only grants copy and never move or link");
    Check(Layout.Classify(folder)=="folder","directory with extension");
    Check(Layout.Title(paths[0])=="ChatGpt","hide shortcut extension");
    Check(Layout.Classify(paths[0])=="ai" && Layout.Classify(paths[1])=="art" && Layout.Classify(paths[2])=="apps" && Layout.Classify(paths[4])=="play","app categories");
    foreach(var (idx,type) in new[]{(3,"压缩包"),(5,"图片"),(6,"文档"),(7,"影音"),(8,"其他")})
        Check(SortRules.Category(paths[idx],false)==type,"classify "+type);
    Check(SortRules.IsIgnored("DESKTOP.ini") && SortRules.IsIgnored("Thumbs.db") && SortRules.IsIgnored("~$book.xlsx") && !SortRules.IsIgnored("notes.md"),"metadata");
    var l=new Layout();
    l.Organize(paths.Append(folder).Append(paths[0].ToUpperInvariant()));
    Check(l.Groups.Count==6 && l.All.Count()==10,"six groups and deduplication");
    var g=l.Groups[0];
    l.Move([paths[3],paths[5]],g,paths[0]);
    Check(g.Paths.SequenceEqual([paths[3],paths[5],paths[0]]) && l.All.Count()==10,"batch move before target");
    l.Move([paths[0]],g,paths[3]);
    Check(g.Paths[0]==paths[0],"reorder");
    l.RenamePath(paths[0],paths[0]+".bak");
    Check(g.Paths[0].EndsWith(".bak"),"rename preserves position");
    l.Remove(paths[3],true);
    Check(!l.All.Contains(paths[3]) && paths.All(f=>File.ReadAllText(f)=="content"),"references only, no changes on disk");
    var desktop=Path.Combine(Layout.Roots.First(),"test-grid-123.lnk");
    l.Move([desktop],g);l.Remove(desktop,true);
    Check(l.Hidden.Contains(desktop),"hide desktop entry");
    l.Move([desktop],g);
    Check(!l.Hidden.Contains(desktop),"re-add desktop entry");
    var store=new Storage(root.FullName);
    g.Folded=true;g.X=-120;g.Y=30;g.W=620;g.H=542;
    l.Compact=true;l.Widgets=true;store.Save(l);
    Check(Storage.Encode(store.Load())==Storage.Encode(l),"round trip layout and window bounds");
    var snapshot=Storage.Encode(l);g.Name="Changed";store.Save(l);
    File.WriteAllText(Path.Combine(root.FullName,"layout.json"),"{");
    Check(Storage.Encode(store.Load())==snapshot,"restore from backup after invalid layout");
    Check(Storage.Decode("{\"Look\":{\"Frost\":false,\"Transparency\":73}}").Look is {Material:"Clear",Transparency:73},"migrate 1.2 clear mode");
    Check(Storage.Decode("""{"Look":{"Transparency":85,"FolderColor":5,"Material":"Acrylic"}}""").Look is {Transparency:85,FolderColor:5,HoverExpand:true},"preserve 1.3 appearance and enable hover");
    Check(Storage.Decode("""{"Look":{"Transparency":80,"HoverExpand":true}}""").Look is {RedrawWindows:true,RedrawThirdParty:true},"previous redraw choices retained on migration");
    Check(new Appearance() is {GlassBorder:true,Radius:20,Transparency:48,Theme:"System"},"glass border defaults on and radius matches RdDock");
    Check(Storage.Decode("""{"Look":{"Transparency":80,"HoverExpand":true}}""").Look.GlassBorder,"legacy layout without GlassBorder defaults on");
    var borderOff=new Layout{Look=new Appearance(GlassBorder:false)};
    Check(Storage.Decode(Storage.Encode(borderOff)).Look==borderOff.Look && !Storage.Decode(Storage.Encode(borderOff)).Look.GlassBorder,"glass border choice survives restart");
    var rdMapped=RdDockSync.Parse("""{"Theme":"Light","DarkBlack":true,"Accent":"#278ce8","Material":"Frosted","Tone":"Cool","BackgroundOpacity":0.2,"DockRadius":34,"GlassBorderEnabled":false}""",new Appearance());
    Check(rdMapped is {Theme:"Light",Black:true,Accent:"#278CE8",Material:"Frosted",Tone:"Cool",Transparency:80,Radius:32,GlassBorder:false},"RdDock config maps theme, black, accent, material, tone, opacity, radius and border");
    var rdClassic=RdDockSync.Parse("""{"BackgroundOpacity":0.52,"DockRadius":20,"GlassBorderEnabled":true}""",new Appearance(GlassBorder:false));
    Check(rdClassic is {Transparency:48,Radius:20,GlassBorder:true},"RdDock opacity and border flags map both ways");
    Check(RdDockSync.ReadConfig(Path.Combine(root.FullName,"missing-config.json"),new Appearance())==null,"missing RdDock config returns null without throwing");
    var rdPath=Path.Combine(root.FullName,"rddock-config.json");
    File.WriteAllText(rdPath,"""{"Tone":"Warm","DarkBlack":true,"GlassBorderEnabled":false}""");
    Check(RdDockSync.ReadConfig(rdPath,new Appearance(Transparency:35)) is {Tone:"Warm",Black:true,GlassBorder:false,Transparency:35},"RdDock config file read preserves unrelated values");
    var choice=new Layout{Look=new Appearance(Transparency:80,HoverExpand:false,RedrawWindows:false,RedrawThirdParty:true)};
    Check(Storage.Decode(Storage.Encode(choice)).Look==choice.Look,"20 percent opacity and independent redraw options survive restart");
    var testFolder=DesktopFiles.Create(root.FullName,"新建文件夹");
    bool collision=false;try{DesktopFiles.Create(root.FullName,"新建文件夹");}catch(IOException){collision=true;}
    Check(collision,"do not merge folders");
    var loose=new Layout();
    loose.Organize([]);
    loose.Discover([testFolder,paths[1],paths[6]]);
    Check(loose.Loose.Count==3 && !loose.All.Any(),"new folders, documents and shortcuts stay on desktop");
    var rename=DesktopFiles.Rename(testFolder,"改名测试");
    loose.RenamePath(testFolder,rename);
    loose.Move([rename],loose.Groups[1]);
    loose.Look=new Appearance(68,31,3,"image.png","Clear","Dark","#FAA826","Cool",true);
    var copy=Storage.Decode(Storage.Encode(loose));
    Check(copy.Look==loose.Look && copy.Loose.Count==2 && copy.Groups[1].Paths.Single()==rename && Directory.Exists(rename),"appearance, manual grouping and desktop items survive restart");
    Check(DesktopFiles.Recycle(rename,0) && !Directory.Exists(rename),"recycle synthetic test directory");
    var tempFile=Path.Combine(root.FullName,"Rd-test-"+Guid.NewGuid().ToString("N")+".txt");
    File.WriteAllText(tempFile,"Rd smoke test");
    Check(DesktopFiles.Recycle(tempFile,0) && !File.Exists(tempFile),"recycle synthetic test file");
    var logDir=root.CreateSubdirectory("logs").FullName;
    AppLog.Configure(logDir);
    try
    {
        AppLog.Info("启动测试");
        AppLog.Warn("警告测试");
        AppLog.Error("错误测试");
        var logFile=Path.Combine(logDir,"app.log");
        var lines=File.ReadAllLines(logFile);
        Check(lines.Length==3
            && System.Text.RegularExpressions.Regex.IsMatch(lines[0],@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} \[INFO\] 启动测试$")
            && lines[1].EndsWith("[WARN] 警告测试") && lines[2].EndsWith("[ERROR] 错误测试"),
            "app log writes timestamped INFO/WARN/ERROR lines");
        string filler=new string('x',1000);
        for(int i=0;i<800;i++)AppLog.Info(filler);
        long size=new FileInfo(logFile).Length;
        Check(File.Exists(logFile+".1") && new FileInfo(logFile+".1").Length>0 && size<=AppLog.MaxBytes && size>AppLog.MaxBytes/2,
            $"app log rotates to app.log.1 at 512 KB (size={size})");
        AppLog.Configure(null);
        long frozen=new FileInfo(logFile).Length;
        AppLog.Info("disabled");
        Check(new FileInfo(logFile).Length==frozen,"app log can be disabled for preview runs");
    }
    finally
    {
        AppLog.Configure(null);
        Directory.Delete(logDir,true);
    }
    Console.WriteLine($"{count} checks passed.");
}
finally { root.Delete(true); }
