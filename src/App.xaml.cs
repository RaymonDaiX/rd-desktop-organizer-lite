using System.Threading;
using Forms=System.Windows.Forms;
using System.Diagnostics;

namespace GridDesk;
public partial class App : Application
{
    internal Layout State = new();
    internal Dashboard Board=null!;
    Storage store=null!;
    DesktopIcons? desktop;
    readonly DispatcherTimer desktopTimer=new(){Interval=TimeSpan.FromSeconds(2)};
    bool hideIcons;
    string optOut="";
    void ApplyVisibility(bool restore=false)
    {
        if(desktop==null)return;
        try
        {
            if(restore || !hideIcons)
            {
                desktop.Restore();
                if(restore)AppLog.Info("桌面图标层恢复完成");
            }
            else if(!desktop.Hide())Board.Status("正在等待 Windows 桌面");
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            AppLog.Warn("桌面图标层操作失败："+e.GetType().Name);
            Board.Status("无法保存桌面图标状态");
        }
    }
    Forms.NotifyIcon? tray;
    System.Drawing.Icon? appIcon;
    Mutex? mutex;
    EventWaitHandle? activate;
    RegisteredWaitHandle? listener;
    readonly List<FileSystemWatcher> watchers=[];
    readonly List<Widget> widgets=[];
    readonly List<string> history=[];
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(400)};
    internal bool CanUndo=>history.Count>0;
    internal bool IsPreview=false;
    internal string? Warning;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        InitHover();
        #if DEBUG
        IsPreview=e.Args.Contains("--preview");
        #endif
        if(!IsPreview)
        {
            mutex=new Mutex(true,@"Local\GridDesk_Desktop_v1",out bool first);
            activate=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\GridDesk_Open_v1");
            if(!first) { if(!e.Args.Contains("--startup"))activate.Set();Shutdown();return; }
            listener=ThreadPool.RegisterWaitForSingleObject(activate,(_,_)=>Dispatcher.BeginInvoke(new Action(ShowBoard)),null,-1,false);
        }
        try
        {
            string folder=IsPreview ? Path.Combine(Path.GetTempPath(),"GridDesk-Preview-"+Environment.ProcessId)
              : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GridDesk");
            store=new Storage(folder);
            AppLog.Configure(IsPreview?null:folder);
            State=store.Load();
            if(!IsPreview) RemoveMissing();
            if(State.Sync()) Save();
            ShellIcons.Start(Dispatcher);
            Skin.Apply(State.Look);
            Board=new Dashboard(this);
            MainWindow=Board;
            #if DEBUG
            if(IsPreview){ Board.Show();Preview.Run(this);return; }
            #endif
            Directory.CreateDirectory(folder);
            desktop=new DesktopIcons(folder);
            optOut=Path.Combine(folder,"show-original-icons");
            hideIcons=!File.Exists(optOut);
            if(e.Args.Contains("--enable-startup"))GridDesk.Startup.Enabled=true;
            SetupTray();
            Watch();
            bool startupArg=e.Args.Contains("--startup");
            bool widgetsMode=State.Widgets || startupArg || e.Args.Contains("--enable-startup");
            string mode=startupArg?"自启动":widgetsMode?"桌面分格":"管理窗口";
            int dpi=96;
            try{dpi=(int)Math.Round(96*VisualTreeHelper.GetDpi(Board).DpiScaleX);}catch(Exception){}
            var version=typeof(App).Assembly.GetName().Version;
            var os=Environment.OSVersion.Version;
            AppLog.Info($"启动 Rd桌面整理 {version?.ToString(3) ?? "1.4.3"} | Windows {os.Major}.{os.Minor}.{os.Build} | {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture} | DPI {dpi} | 启动模式：{mode}");
            AppLog.Info($"外观：主题 {State.Look.Theme}，材质 {State.Look.Material}，圆角 {State.Look.Radius}，不透明度 {State.Look.Transparency}");
            if(widgetsMode) ShowWidgets(); else Board.Show();
            ApplyVisibility();SyncLoose();
            desktopTimer.Tick+=(_,_)=>{
                if(hideIcons)ApplyVisibility();
                var look=previewLook??State.Look;
                if(look.Theme=="System" && Skin.IsDark!=Skin.SystemIsDark())
                {
                    if(Windows.OfType<AppearanceDialog>().FirstOrDefault() is { } d)d.Refresh();
                    else Draw();
                }
            };
            desktopTimer.Start();
            SessionEnding+=(_,_)=>{desktopTimer.Stop();ApplyVisibility(true);AppLog.Info("系统会话结束，已恢复桌面图标层");};
            DispatcherUnhandledException+=(_,fault)=>AppLog.Error("界面未捕获异常",fault.Exception);
            AppDomain.CurrentDomain.UnhandledException+=(_,fault)=>{
                AppLog.Error("未捕获异常",fault.ExceptionObject as Exception);
                try
                {
                    File.WriteAllText(Path.Combine(folder,"last-crash.log"),
                        $"{DateTimeOffset.Now:O}  Rd桌面整理 {typeof(App).Assembly.GetName().Version}\n{fault.ExceptionObject}");
                }
                catch(Exception){ /* Do not block desktop recovery if the log cannot be written. */ }
                ApplyVisibility(true);
            };
        }
        catch(Exception ex)
        {
            AppLog.Error("启动失败",ex);
            MessageBox.Show("Rd桌面整理启动失败\n"+ex.Message);Shutdown(1);
        }
    }
    void SetupTray()
    {
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("打开分格管理",null,(_,_)=>ShowBoard());
        menu.Items.Add("显示桌面分格",null,(_,_)=>ShowWidgets());
        menu.Items.Add("重排桌面小窗",null,(_,_)=>ResetPositions());
        menu.Items.Add("刷新桌面",null,(_,_)=>Refresh());
        menu.Items.Add("新建桌面文件夹",null,(_,_)=>NewFolder(widgets.FirstOrDefault() as Window??Board,null));
        menu.Items.Add("全局外观",null,(_,_)=>Customize(widgets.FirstOrDefault() as Window??Board));
        menu.Items.Add(new Forms.ToolStripSeparator());
        var auto=new Forms.ToolStripMenuItem("登录 Windows 时自启动"){Checked=GridDesk.Startup.Enabled};
        auto.Click+=(_,_)=>{
            try { GridDesk.Startup.Enabled=!GridDesk.Startup.Enabled; auto.Checked=GridDesk.Startup.Enabled; }
            catch(Exception e){ MessageBox.Show(e.Message,"无法更改自启动"); }
        };
        menu.Items.Add(auto);
        var icons=new Forms.ToolStripMenuItem("桌面仅显示未归类项目"){Checked=hideIcons};
        icons.Click+=(_,_)=>{
            try
            {
                if(hideIcons) File.WriteAllText(optOut,"1"); else File.Delete(optOut);
                icons.Checked=hideIcons=!hideIcons;
                ApplyVisibility();SyncLoose();
            }
            catch(Exception e){MessageBox.Show(e.Message,"无法更改图标设置");}
        };
        menu.Items.Add(icons);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出 Rd桌面整理",null,(_,_)=>Quit());
        using var stream=GetResourceStream(new Uri("pack://application:,,,/GridDesk.ico")).Stream;
        appIcon=new System.Drawing.Icon(stream,32,32);
        tray=new Forms.NotifyIcon{Text="Rd桌面整理（Raymondaix） · 双击打开管理窗口",Icon=appIcon,Visible=true,ContextMenuStrip=menu};
        tray.DoubleClick+=(_,_)=>ShowBoard();
    }
    internal void Watch()
    {
        timer.Tick+=(_,_)=>{timer.Stop();if(State.Sync()){ Save();Draw(); }};
        foreach(var path in Layout.Roots.Distinct(Layout.Same))
        {
            try
            {
                var w=new FileSystemWatcher(path){NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName,InternalBufferSize=32768};
                void Schedule() { timer.Stop();timer.Start(); }
                w.Created+=(_,_)=>Dispatcher.BeginInvoke(new Action(Schedule));
                w.Error+=(_,_)=>Dispatcher.BeginInvoke(new Action(Schedule));
                w.Deleted+=(_,e)=>Dispatcher.BeginInvoke(new Action(()=>{
                    if(!Path.Exists(e.FullPath)) { State.Remove(e.FullPath,false);Save();Draw(); }
                }));
                w.Renamed+=(_,e)=>Dispatcher.BeginInvoke(new Action(()=>{
                    State.RenamePath(e.OldFullPath,e.FullPath);Save();Draw();Schedule();
                }));
                w.EnableRaisingEvents=true;
                watchers.Add(w);
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){ Warning="部分桌面目录无法监控，请手动刷新"; }
        }
    }
    internal void Save()
    {
        try { store.Save(State); }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        { Warning="布局保存失败，请检查写入权限";Board?.Status(Warning); }
    }
    internal void Change(Action edit,string message="布局已保存")
    {
        string before=Storage.Encode(State);
        edit();
        if(before!=Storage.Encode(State))
        {
            history.Add(before); if(history.Count>30) history.RemoveAt(0);
            Save();
        }
        Draw();Board.Status(Warning??message);
    }
    internal void Undo()
    {
        if(!CanUndo) return;
        bool widgetsMode=State.Widgets;
        State=Storage.Decode(history[^1]);history.RemoveAt(history.Count-1);
        State.Widgets=widgetsMode;
        RemoveMissing();
        State.Sync();Save();Draw();Board.Status("已撤销上一步");
    }
    void RemoveMissing()
    {
        foreach(var path in State.All.Concat(State.Hidden).Concat(State.Loose).Where(Layout.OnDesktop).ToList())
            if(!Path.Exists(path)) State.Remove(path,false);
    }
    internal void Refresh()
    {
        ShellIcons.Clear();
        RemoveMissing();
        State.Sync();Save();Draw();Board.Status("已刷新桌面");
    }
    internal void Draw()
    {
        Skin.Apply(previewLook??State.Look);
        Board.Render();
        if(!State.Widgets){ResetHover(false);SyncLoose();return;}
        foreach(var w in widgets.ToArray())
        {
            if(!State.Groups.Contains(w.Section)) {w.Dismiss();widgets.Remove(w);}
            else w.Render();
        }
        foreach(var g in State.Groups.Where(g=>!widgets.Any(w=>w.Section==g)))
        {
            var w=new Widget(this,g,State.Groups.IndexOf(g));
            if(g.X==null && widgets.Any(existing=>Math.Abs(w.Left-existing.Left)<30 && Math.Abs(w.Top-existing.Top)<30))
            {
                double offset=24*(widgets.Count%7);
                w.Left=SystemParameters.WorkArea.Left+50+offset;
                w.Top=SystemParameters.WorkArea.Top+50+offset;
            }
            widgets.Add(w);w.Show();
        }
        SyncLoose();
    }
    internal void ShowBoard()
    {
        if(Board==null) return;
        ResetHover(false);
        foreach(var w in widgets) w.Dismiss();
        widgets.Clear();
        State.Widgets=false;
        Board.Show();
        if(Board.WindowState==WindowState.Minimized) Board.WindowState=WindowState.Normal;
        Board.Activate(); Save(); Board.Render();SyncLoose();
    }
    void ResetPositions()
    {
        ResetHover(false);
        foreach(var w in widgets) w.Dismiss();
        widgets.Clear();
        Change(()=>{foreach(var g in State.Groups){g.X=null;g.Y=null;}});
        ShowWidgets();
    }
    internal void ShowWidgets()
    {
        ResetHover(false);
        State.Widgets=true;Board.Hide();Draw();SyncHover();Save();
        foreach(var w in widgets) {w.WindowState=WindowState.Normal;w.Activate();}
    }
    internal void Quit()
    {
        Save();
        ResetHover(false);
        foreach(var l in looseWindows.Values)l.Close();
        foreach(var w in widgets) w.Dismiss();
        widgets.Clear();Shutdown();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        desktopTimer.Stop();ApplyVisibility(true);
        AppLog.Info("程序退出");
        foreach(var w in watchers) w.Dispose();
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        appIcon?.Dispose();listener?.Unregister(null);activate?.Dispose();mutex?.Dispose();
        base.OnExit(e);
    }

    internal void Edit(Window owner,Section? g=null)
    {
        var dialog=new SectionDialog(g,State.Groups.Count%6){Owner=owner};
        if(dialog.ShowDialog()!=true) return;
        Change(()=>{
            if(g==null){g=new Section();State.Groups.Insert(0,g);}
            g.Name=dialog.Value;g.Color=dialog.ColorIndex;
        });
        if(!State.Widgets) Board.ToTop();
    }
    internal void Delete(Window owner,Section g)
    {
        if(State.Groups.Count<=1) return;
        var dest=State.Groups.First(x=>x!=g);
        if(g.Paths.Count!=0 && MessageBox.Show(owner,$"移除「{g.Name}」并将其中的 {g.Paths.Count} 个项目放入「{dest.Name}」？\n原文件保持不变。","移除分格",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK) return;
        Change(()=>{dest.Paths.AddRange(g.Paths);State.Groups.Remove(g);});
    }
    internal static void Launch(string path,bool reveal=false)
    {
        try
        {
            if(!Path.Exists(path)) throw new FileNotFoundException("项目已移动或删除，请刷新桌面或移除此引用。");
            var psi=reveal?new ProcessStartInfo("explorer.exe","/select,\""+path+"\""):new ProcessStartInfo(path);
            psi.UseShellExecute=true;
            Process.Start(psi);
        }
        catch(Exception e){MessageBox.Show(e.Message,"无法打开项目");}
    }
}
