namespace GridDesk;
internal static class Preview
{
    [DllImport("gdi32.dll")]static extern nint CreateRectRgn(int l,int t,int r,int b);
    [DllImport("gdi32.dll")]static extern bool PtInRegion(nint r,int x,int y);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(nint r);
    [DllImport("user32.dll")]static extern int GetWindowRgn(nint h,nint r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h,nint after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern nint SendMessage(nint h,int msg,nint p,ref Box proposed);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd,out Box box);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint dx,uint dy,uint data,nint extra);
    [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,uint flags,nint extra);
    const uint MouseLeftDown=0x0002,MouseLeftUp=0x0004,KeyUp=0x0002;
    const byte VkShift=0x10;
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int ReadStyle(nint hwnd,int index);
    static bool ToolStyle(Window window)=>(ReadStyle(new WindowInteropHelper(window).Handle,-20)&0x40080)==0x80;
    static byte[] Pixels(FrameworkElement v)
    {
        v.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(v.ActualWidth),(int)Math.Ceiling(v.ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(v);
        var bytes=new byte[bitmap.PixelWidth*bitmap.PixelHeight*4];
        bitmap.CopyPixels(bytes,bitmap.PixelWidth*4,0);
        return bytes;
    }
    static IEnumerable<T> Find<T>(DependencyObject parent) where T:DependencyObject
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
        {
            var child=VisualTreeHelper.GetChild(parent,i);
            if(child is T match)yield return match;
            foreach(var next in Find<T>(child))yield return next;
        }
    }
    static void Click(AppearanceDialog dialog,string name)
    {
        dialog.UpdateLayout();
        var button=Find<Button>(dialog).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
    }
    internal static async void Run(App app)
    {
        const string report="ui-tests.txt";
        void Check(bool ok,string text)
        {
            if(!ok) throw new Exception(text);
            File.AppendAllText(report,"PASS  "+text+Environment.NewLine);
        }
        try
        {
            File.WriteAllText(report,"");
            await System.Threading.Tasks.Task.Delay(1900);
            var board=app.Board;
            Capture(board,"preview.png");
            app.Live(app.State.Look with {Theme="Light"});
            await System.Threading.Tasks.Task.Delay(120);
            Capture(board,"dashboard-light.png");
            app.Live(app.State.Look);app.EndPreview();
            var original=Storage.Encode(app.State);
            Check(board.BoardGrid.Children.Count==6,"render dashboard");
            void Nav(int index)=>board.NavList.Children.OfType<Button>().ElementAt(index).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Nav(1);await System.Threading.Tasks.Task.Delay(120);
            Check(board.BoardGrid.Children.Count==1,"sidebar filter");
            Capture(board,"focused.png");
            Nav(0);await System.Threading.Tasks.Task.Delay(120);
            Check(board.BoardGrid.Children.Count==6,"sidebar all items");
            var path=app.State.All.FirstOrDefault()??Path.GetFullPath("example.txt");
            var group=app.State.Groups.Last(g=>!g.Paths.Contains(path));
            var card=(Card)board.BoardGrid.Children[app.State.Groups.IndexOf(group)];
            if(app.State.All.Contains(path))
            {
                card.AcceptDrop(new DataObject("GridDesk.Item.1",path),null);
                Check(group.Paths.Contains(path) && app.State.All.Count(p=>p==path)==1,"drop internal item into another group");
                app.Undo();
                Check(Storage.Encode(app.State)==original,"undo move");
            }
            card=(Card)board.BoardGrid.Children[1];
            var files=new DataObject(DataFormats.FileDrop,new[]{Path.GetFullPath("preview.png"),Path.GetFullPath("desktop.ini")});
            card.AcceptDrop(files,null);
            Check(app.State.Groups[1].Paths.Contains(Path.GetFullPath("preview.png")) && !app.State.All.Contains(Path.GetFullPath("desktop.ini")),"Explorer drop handling and metadata filter");
            app.Undo();
            var id=app.State.Groups[0].Id;
            card=(Card)board.BoardGrid.Children[1];
            card.AcceptDrop(new DataObject("GridDesk.Section.1",id),null);
            Check(app.State.Groups[1].Id==id,"drop group to reorder");
            app.Undo();
            var bg=new Window{WindowStyle=WindowStyle.None,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
                Background=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,.6),
                    GradientStops={new GradientStop(Ui.Ink("#092352").Color,0),new GradientStop(Ui.Ink("#196AF7").Color,.4),
                    new GradientStop(Ui.Ink("#F36984").Color,.45),new GradientStop(Ui.Ink("#791E57").Color,1)}}};
            app.ShowWidgets();
            await System.Threading.Tasks.Task.Delay(480);
            var widgets=Application.Current.Windows.OfType<Widget>().ToArray();
            Check(widgets.Length==6 && widgets.All(w=>w.IsVisible && w.ActualHeight>=160),"switch to six widgets");
            Check(widgets.All(ToolStyle),"widgets are WS_EX_TOOLWINDOW without WS_EX_APPWINDOW");
            var widget=widgets.Single(w=>w.Section==app.State.Groups[0]);
            GetWindowRect(new WindowInteropHelper(widget).Handle,out var prior);
            var proposed=new Box(prior.L+7,prior.T+6,prior.R+7,prior.B+6);
            SendMessage(new WindowInteropHelper(widget).Handle,0x216,0,ref proposed);
            Check(proposed==prior,$"native WM_MOVING {proposed} vs {prior}");
            Check(widget.Effects.Glass,"Windows accepts glass backdrop");
            var modes=new AppearanceDialog(app){Owner=widget};
            modes.Show();
            await System.Threading.Tasks.Task.Delay(125);
            var win=new ShellIconView(32,app.CurrentAppearance);
            var third=new ShellIconView(32,app.CurrentAppearance);
            var doc=new ShellIconView(32,app.CurrentAppearance);
            var fixture=BitmapSource.Create(2,2,96,96,PixelFormats.Bgra32,null,Enumerable.Repeat((byte)255,16).ToArray(),8);
            win.Complete(fixture,AppOrigin.Windows);
            doc.Complete(fixture,AppOrigin.Other);
            Click(modes,"第三方应用");
            third.Restyle(modes.Value);third.Complete(fixture,AppOrigin.ThirdParty);
            win.Restyle(modes.Value);doc.Restyle(modes.Value);
            Check(modes.Value.RedrawWindows && !modes.Value.RedrawThirdParty && win.Children[0] is Grid && third.Children[0] is Image && doc.Children[0] is Grid,"independent third-party redraw including async completion");
            Click(modes,"Windows 自带应用");Click(modes,"第三方应用");
            win.Restyle(modes.Value);third.Restyle(modes.Value);
            Check(!modes.Value.RedrawWindows && modes.Value.RedrawThirdParty && win.Children[0] is Image && third.Children[0] is Grid,"independent Windows redraw");
            Click(modes,"第三方应用");
            await System.Threading.Tasks.Task.Delay(120);
            var liveShell=widgets.SelectMany(w=>Find<ShellIconView>(w)).ToArray();
            Check(liveShell.Any(t=>t.Children[0] is Image),"switches update existing application tiles in place");
            Click(modes,"恢复默认外观");
            Check(liveShell.All(t=>t.Children[0] is Grid),"switches restore all redraws");
            var directoryButton=widgets.SelectMany(w=>Find<Button>(w)).FirstOrDefault(b=>b.Tag is string dir && Directory.Exists(dir));
            if(directoryButton!=null)
            {
                var priorPixels=Pixels(directoryButton);
                Find<Button>(modes).Where(b=>b.Width==43 && b.Height==39).ElementAt(4).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await System.Threading.Tasks.Task.Delay(110);
                Check(directoryButton.IsLoaded && !Pixels(directoryButton).SequenceEqual(priorPixels),"live folder recolor in existing widget without replacing tile");
                Click(modes,"恢复默认外观");
            }
            Click(modes,"深色");Click(modes,"墨黑");Click(modes,"紫藤");Click(modes,"暖调");
            Click(modes,"毛玻璃");
            Check(modes.Value is {Black:true,Accent:"#A56AE4",Tone:"Warm",Material:"Frosted"} && Skin.IsDark && widgets.All(w=>w.Effects.Glass),"dark theme, palette, tone, frosted widgets");
            Click(modes,"纯色");
            Check(!Find<Slider>(modes).First().IsEnabled && widgets.All(w=>!w.Effects.Glass),"solid disables transparency and blur");
            Click(modes,"浅色");Click(modes,"湖蓝");Click(modes,"冷调");Click(modes,"毛玻璃");
            await System.Threading.Tasks.Task.Delay(130);
            Capture(modes,"light-frosted.png");
            Check(!Skin.IsDark && Skin.Accent.Color==Ink("#278CE8").Color,"light palette applied");
            Click(modes,"恢复默认外观");
            Check(Skin.IsDark==Skin.SystemIsDark() && modes.Value.Theme=="System","auto theme detects Windows");
            Skin.Apply(modes.Value,true);Check(Skin.IsDark,"simulated Windows dark preference");
            Skin.Apply(modes.Value,false);Check(!Skin.IsDark,"simulated Windows light preference");
            modes.Refresh();
            Click(modes,"清透面板");
            Check(!modes.Value.Frost && widgets.All(w=>!w.Effects.Glass),"click clear and update all six widgets");
            Click(modes,"清透面板");
            var sliders=Find<Slider>(modes).ToArray();
            Check(sliders[0].Maximum==85 && sliders[0].Minimum==15 && sliders[0].Value==52,"GlassDock opacity scale and default");
            foreach(var mode in new[]{"亚克力","毛玻璃","清透面板"})
            {
                Click(modes,mode);
                foreach(int value in new[]{15,20,52,85})
                {
                    sliders[0].Value=value;
                    double expected=mode switch{"亚克力"=>.10+.62*value/100,"毛玻璃"=>.22+.58*value/100,_=>.22+.50*value/100};
                    Check(modes.Value.Transparency==100-value && widgets.All(w=>w.Opacity==1 && Math.Abs(((Card)w.Content).Background.Opacity-expected)<.00001) &&
                        board.BoardGrid.Children.Cast<Card>().All(c=>Math.Abs(c.Background.Opacity-expected)<.00001),
                        mode+" GlassDock opacity "+value);
                }
            }
            Click(modes,"亚克力");sliders[0].Value=20;
            Click(modes,"冷调");
            Capture(modes,"glassdock-settings.png");
            Click(modes,"恢复默认外观");
            sliders[0].Value=65;sliders[1].Value=26;
            for(int i=0;i<10;i++){Click(modes,"毛玻璃");Click(modes,"清透面板");}
            Check(!modes.Value.Frost && modes.Value.Transparency==35 && modes.Value.Radius==26,"20 mode switches preserve custom transparency and radius");
            Capture(modes,"clear-panel.png");
            Click(modes,"恢复默认外观");Click(modes,"恢复默认外观");
            Check(modes.Value==new Appearance() && widgets.All(w=>w.Effects.Glass),"reset twice restores defaults and glass");
            Check(modes.Value.GlassBorder && Skin.Edge.Color.A>0 && Find<Button>(modes).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="同步 RdDock"),"glass border switch and RdDock sync button available");
            var borderCard=(Card)widgets.First(w=>w.Content is Card).Content;
            var borderLayers=(Grid)borderCard.Child;
            Check(borderLayers.Children[0] is Border p0 && p0.Margin==new Thickness(1) && borderLayers.Children[1] is Border t0 && t0.Margin==new Thickness(1),"glass layers keep a 1px border inset");
            Click(modes,"玻璃微光描边 关闭");
            Check(!modes.Value.GlassBorder && Skin.Edge.Color==System.Windows.Media.Colors.Transparent && widgets.All(w=>w.Effects.Glass) && ((SolidColorBrush)borderCard.BorderBrush).Color==System.Windows.Media.Colors.Transparent
                && ((Border)borderLayers.Children[0]).Margin==new Thickness(0) && ((Border)borderLayers.Children[1]).Margin==new Thickness(0),"glass border off uses transparent edge and keeps host glass");
            Click(modes,"玻璃微光描边 开启");
            Check(modes.Value.GlassBorder && Skin.Edge.Color.A>0 && ((Border)borderLayers.Children[0]).Margin==new Thickness(1) && ((Border)borderLayers.Children[1]).Margin==new Thickness(1),"glass border on restores subtle 1px edge");
            modes.Close();
            void EditAppearance(params string[] clicks)
            {
                Exception? error=null;
                app.Dispatcher.InvokeAsync(()=>{
                    var open=app.Windows.OfType<AppearanceDialog>().Single();
                    try{foreach(var action in clicks)Click(open,action);}
                    catch(Exception ex){error=ex;open.Close();}
                },DispatcherPriority.ApplicationIdle);
                app.Customize(widget);
                if(error!=null)throw new InvalidOperationException("modal appearance edit",error);
            }
            var defaultLook=app.State.Look;
            EditAppearance("Windows 自带应用","应用");
            Check(!app.State.Look.RedrawWindows && app.State.Look.RedrawThirdParty,"save just one redraw option");
            EditAppearance("第三方应用","Windows 自带应用","取消");
            Check(!app.State.Look.RedrawWindows && app.State.Look.RedrawThirdParty,"cancel restores independent redraw options");
            EditAppearance("恢复默认外观","应用");
            EditAppearance("浅色","清透面板","青碧","强调色","应用");
            Check(app.State.Look is {Theme:"Light",Tone:"Accent",Accent:"#21A4A6"} && !Skin.IsDark,"persist accent, tone and theme");
            Check(!app.State.Look.Frost && widgets.All(w=>!w.Effects.Glass),"apply clear mode from desktop dialog");
            EditAppearance("深色","亚克力","琥珀橙","取消");
            Check(!Skin.IsDark && Skin.Accent.Color==Ink("#21A4A6").Color,"cancel restores theme and accent");
            Check(!app.State.Look.Frost && widgets.All(w=>!w.Effects.Glass),"cancel restores applied clear mode");
            EditAppearance("恢复默认外观","应用");
            Check(app.State.Look==defaultLook && widgets.All(w=>w.Effects.Glass),"apply restored defaults");

            // Real pointer-captured header drag acceptance on this Windows build.
            var dragPointer=System.Windows.Forms.Cursor.Position;
            var dragWork=SystemParameters.WorkArea;
            var dragOthers=widgets.Where(w=>w!=widget).ToArray();
            double parkX=Math.Max(dragWork.Left+180+widget.ActualWidth+30,dragWork.Right-Math.Max(widget.ActualWidth,420)-20);
            foreach(var w in dragOthers){w.Topmost=false;w.Left=parkX;w.Top=dragWork.Top+60;}
            widget.Topmost=true;widget.Left=dragWork.Left+180;widget.Top=dragWork.Top+160;widget.Activate();
            await System.Threading.Tasks.Task.Delay(180);
            var dragHwnd=new WindowInteropHelper(widget).Handle;
            var header=Find<DockPanel>((Card)widget.Content).First(d=>Math.Abs(d.Height-56)<0.1 && d.Cursor==Cursors.SizeAll);
            async System.Threading.Tasks.Task<Box> RealDrag(double left,double top,int dx,int dy,bool shift)
            {
                widget.Left=left;widget.Top=top;widget.Topmost=true;widget.Activate();widget.UpdateLayout();
                await System.Threading.Tasks.Task.Delay(170);
                GetWindowRect(dragHwnd,out var origin);
                var point=header.PointToScreen(new Point(header.ActualWidth*0.5,24));
                int x=(int)Math.Round(point.X),y=(int)Math.Round(point.Y);
                SetCursorPos(x,y);Mouse.Synchronize();
                await System.Threading.Tasks.Task.Delay(140);
                try
                {
                    if(shift){keybd_event(VkShift,0,0,0);await System.Threading.Tasks.Task.Delay(60);}
                    mouse_event(MouseLeftDown,0,0,0,0);
                    await System.Threading.Tasks.Task.Delay(70);
                    for(int step=1;step<=4;step++)
                    {
                        SetCursorPos(x+dx*step/4,y+dy*step/4);
                        await System.Threading.Tasks.Task.Delay(45);
                    }
                    mouse_event(MouseLeftUp,0,0,0,0);
                    await System.Threading.Tasks.Task.Delay(155);
                }
                finally
                {
                    mouse_event(MouseLeftUp,0,0,0,0);
                    if(shift)keybd_event(VkShift,0,KeyUp,0);
                }
                return origin;
            }
            GetWindowRect(dragHwnd,out var dragOrigin);
            var clickPoint=header.PointToScreen(new Point(header.ActualWidth*0.5,24));
            int clickX=(int)Math.Round(clickPoint.X),clickY=(int)Math.Round(clickPoint.Y);
            SetCursorPos(clickX,clickY);Mouse.Synchronize();
            await System.Threading.Tasks.Task.Delay(120);
            mouse_event(MouseLeftDown,0,0,0,0);
            await System.Threading.Tasks.Task.Delay(45);
            mouse_event(MouseLeftUp,0,0,0,0);
            await System.Threading.Tasks.Task.Delay(140);
            GetWindowRect(dragHwnd,out var afterClick);
            Check(afterClick==dragOrigin,"header press and release without movement keeps widget position");
            await System.Threading.Tasks.Task.Delay(600);
            double? oldSectionX=null,oldSectionY=null;
            Box dragMoved=default;
            for(int attempt=0;attempt<3;attempt++)
            {
                if(attempt>0)await System.Threading.Tasks.Task.Delay(650);
                var beforeX=widget.Section.X;var beforeY=widget.Section.Y;
                dragOrigin=await RealDrag(dragWork.Left+180,dragWork.Top+160,36,24,false);
                GetWindowRect(dragHwnd,out dragMoved);
                if(Math.Abs((dragMoved.L-dragOrigin.L)-36)<=1 && Math.Abs((dragMoved.T-dragOrigin.T)-24)<=1)
                {
                    oldSectionX=beforeX;oldSectionY=beforeY;break;
                }
            }
            Check(Math.Abs((dragMoved.L-dragOrigin.L)-36)<=1 && Math.Abs((dragMoved.T-dragOrigin.T)-24)<=1,
                $"header drag moves widget by physical delta {dragMoved.L-dragOrigin.L},{dragMoved.T-dragOrigin.T}");
            Check(Math.Abs((widget.Section.X??double.NaN)-widget.Left)<0.75 && Math.Abs((widget.Section.Y??double.NaN)-widget.Top)<0.75
                && (widget.Section.X!=oldSectionX || widget.Section.Y!=oldSectionY),
                $"header drag updates Section.X/Y ({widget.Section.X:0.#},{widget.Section.Y:0.#})");
            // Near the work-area edge, Shift must pause magnet snapping during direct drag.
            Box shiftOrigin=default,shiftMoved=default;
            for(int attempt=0;attempt<3;attempt++)
            {
                if(attempt>0)await System.Threading.Tasks.Task.Delay(650);
                shiftOrigin=await RealDrag(dragWork.Left+5,dragWork.Top+160,4,24,true);
                GetWindowRect(dragHwnd,out shiftMoved);
                if(Math.Abs((shiftMoved.L-shiftOrigin.L)-4)<=1 && Math.Abs((shiftMoved.T-shiftOrigin.T)-24)<=1)break;
            }
            Check(Math.Abs((shiftMoved.L-shiftOrigin.L)-4)<=1 && Math.Abs((shiftMoved.T-shiftOrigin.T)-24)<=1,
                $"shift pauses magnet snapping during direct drag ({shiftMoved.L-shiftOrigin.L},{shiftMoved.T-shiftOrigin.T})");
            Check(Math.Abs((widget.Section.X??double.NaN)-widget.Left)<0.75 && Math.Abs((widget.Section.Y??double.NaN)-widget.Top)<0.75,"shift drag still saves Section.X/Y");
            widget.Topmost=false;
            SetCursorPos(dragPointer.X,dragPointer.Y);Mouse.Synchronize();

            widget.Left=50;widget.Top=140;bg.Topmost=true;
            bg.Left=widget.Left-6;bg.Top=widget.Top-6;bg.Width=widget.Width+12;bg.Height=widget.Height+12;
            bg.Show();widget.Topmost=true;widget.Activate();
            bg.Width+=140;bg.Height+=80;
            await System.Threading.Tasks.Task.Delay(750);
            CaptureGlass(widget,"active.png");
            widgets.Last(w=>w!=widget).Activate();
            await System.Threading.Tasks.Task.Delay(550);
            CaptureGlass(widget,"inactive.png");
            bg.Background=Ink("#132542");
            await System.Threading.Tasks.Task.Delay(480);
            CaptureGlass(widget,"corners.png");
            var cornerHandle=new WindowInteropHelper(widget).Handle;
            var region=CreateRectRgn(0,0,1,1);
            var regionType=GetWindowRgn(cornerHandle,region);
            Check(regionType==3 && !PtInRegion(region,1,1) && PtInRegion(region,80,80),"window clips actual rounded corners");
            DeleteObject(region);
            void VerifyCorners(string file)
            {
                using var im=new System.Drawing.Bitmap(file);
                bool Correct(int x,int y)=>(im.GetPixel(x,y).ToArgb() & 0xffffff)==0x132542;
                Check(Correct(1,1)&&Correct(im.Width-2,1)&&Correct(1,im.Height-2)&&Correct(im.Width-2,im.Height-2)
                    && !Correct(20,20),"four clean corners and visible panel: "+file);
            }
            VerifyCorners("corners.png");
            var layoutGrid=Find<System.Windows.Controls.Primitives.UniformGrid>(widget).Single();
            var originalItems=layoutGrid.Children.Cast<UIElement>().ToArray();
            GetWindowRect(cornerHandle,out var box);
            int commits=0;
            for(int shift=0;shift<=92;shift+=2)
            {
                var proposal=box with{R=box.R+shift,B=box.B+shift};
                SendMessage(cornerHandle,0x214,8,ref proposal);
                GetWindowRect(cornerHandle,out var actual);
                if(proposal==actual)continue;
                commits++;
                SetWindowPos(cornerHandle,0,proposal.L,proposal.T,proposal.R-proposal.L,proposal.B-proposal.T,0x14);
                await System.Threading.Tasks.Task.Delay(95);
            }
            Check(commits==2 && layoutGrid.Columns==5 && widget.ActualHeight==390 && widget.ActualWidth==480,
                $"stepped resize from 4 x 3 to 5 x 4 in {commits} layout changes");
            Check(layoutGrid.Children.Cast<UIElement>().SequenceEqual(originalItems) && originalItems.Cast<FrameworkElement>().All(t=>t.ActualHeight==80),
                "resize keeps original icon controls and stable row height");
            bg.Height+=90;
            app.Live(app.State.Look with{Theme="Light",Transparency=85,Radius=26,Material="Frosted"});
            await System.Threading.Tasks.Task.Delay(400);
            CaptureGlass(widget,"resized.png");VerifyCorners("resized.png");
            app.Live(app.State.Look);app.EndPreview();
            SetWindowPos(cornerHandle,0,box.L,box.T,box.R-box.L,box.B-box.T,0x14);
            await System.Threading.Tasks.Task.Delay(260);
            app.Change(()=>widget.Section.Folded=true);
            await System.Threading.Tasks.Task.Delay(260);
            CaptureGlass(widget,"folded.png");VerifyCorners("folded.png");
            app.Change(()=>widget.Section.Folded=false);
            await System.Threading.Tasks.Task.Delay(180);
            widget.Topmost=false;
            var art=widgets.Single(w=>w.Section==app.State.Groups[1]);
            art.Left=50;art.Top=140;art.Topmost=true;art.Activate();
            while(art.Section.Paths.Count<13)art.Section.Paths.Add(Path.GetFullPath("sample"+art.Section.Paths.Count+".txt"));
            art.Render();
            await System.Threading.Tasks.Task.Delay(320);
            var artCard=(Card)art.Content;
            var marker=Find<System.Windows.Controls.Primitives.Thumb>(artCard).Single(t=>t.Template==app.FindResource("ScrollHint"));
            var tileGrid=Find<System.Windows.Controls.Primitives.UniformGrid>(artCard).Single();
            var firstTile=(FrameworkElement)tileGrid.Children[0];
            var initialWidth=firstTile.ActualWidth;
            Check(artCard.Scroll.ScrollableHeight>0 && marker.Opacity==0 && !marker.IsHitTestVisible,"overflow card is clean at rest");
            CaptureGlass(art,"design-idle.png");
            artCard.Scroll.ScrollToBottom();
            await System.Threading.Tasks.Task.Delay(185);
            Check(artCard.Scroll.VerticalOffset>0 && marker.Opacity>0 && ((Border)marker.Template.FindName("Pill",marker)).ActualWidth==3,"scroll reaches extra row with 3 DIP hint");
            CaptureGlass(art,"design-scroll.png");
            await System.Threading.Tasks.Task.Delay(800);
            Check(marker.Opacity==0 && !marker.IsHitTestVisible && firstTile.ActualWidth==initialWidth && tileGrid.Columns==4,"fade leaves no hit area or layout change");
            CaptureGlass(art,"design-rest.png");
            art.Topmost=false;bg.Close();
            Capture(widget,"widget.png");
            var h=widget.Height;
            app.Change(()=>widget.Section.Folded=true);
            await System.Threading.Tasks.Task.Delay(100);
            Check(widget.ActualHeight==58,"collapse widget");
            app.Change(()=>widget.Section.Folded=false);
            await System.Threading.Tasks.Task.Delay(100);
            Check(Math.Abs(widget.ActualHeight-h)<1,$"restore expanded height {h} -> {widget.ActualHeight}, setting {widget.Section.H}, target {widget.Height}");
            var compactCard=widgets.First(w=>w.Section.Paths.Count<=8 && w!=widget && w!=art);
            var extras=widgets.Where(w=>w!=widget && w!=art && w!=compactCard).ToArray();
            var overflowA=extras[0];
            var overflowB=extras[1];
            void FillOverflow(Widget target,string tag)
            {
                while(target.Section.Paths.Count<14)target.Section.Paths.Add(Path.GetFullPath(tag+target.Section.Paths.Count+".txt"));
            }
            FillOverflow(overflowA,"overflowA-");
            FillOverflow(overflowB,"overflowB-");
            var pointer=System.Windows.Forms.Cursor.Position;
            var work=SystemParameters.WorkArea;
            int hoverX=(int)(work.Left+Math.Min(400,work.Width/2));
            int hoverY=(int)(work.Top+Math.Min(200,work.Height/3));
            void TestPointer()
            {
                System.Windows.Forms.Cursor.Position=new System.Drawing.Point(hoverX,hoverY);
                Mouse.Synchronize();
            }
            TestPointer();
            double parked=hoverX<work.Left+work.Width/2?work.Right-440:work.Left+8;
            foreach(var w in widgets){w.Left=parked;w.Top=75;w.Topmost=false;}
            app.Change(()=>{widget.Section.Folded=true;art.Section.Folded=true;});
            await System.Threading.Tasks.Task.Delay(180);
            var steady=compactCard.Content;
            var savedA=overflowA.Section.H;
            var savedB=overflowB.Section.H;
            void Position(Widget target)
            {
                TestPointer();
                var at=System.Windows.Forms.Cursor.Position;
                target.Topmost=false;target.Left=parked;target.Top=75;
                var center=target.PointFromScreen(new Point(at.X,at.Y));
                target.Topmost=true;
                target.Left+=center.X-120;target.Top+=center.Y-25;
                Mouse.Synchronize();target.UpdateLayout();
            }
            void Away(Widget target)
            {
                target.Left=parked;target.Top=75;target.Topmost=false;
                TestPointer();
            }
            void CheckHover(bool ok,string text)
            {
                TestPointer();
                Check(ok,text);
            }
            async System.Threading.Tasks.Task<bool> Until(Func<bool> condition,int timeout)
            {
                long start=Environment.TickCount64;
                while(!condition() && Environment.TickCount64-start<timeout)
                    await System.Threading.Tasks.Task.Delay(25);
                return condition();
            }
            CheckHover(widget.ActualHeight==58 && art.ActualHeight==58 && widget.Section.Folded && art.Section.Folded && widget.Section.H==h,"folded widgets stay at 58 before hover checks");
            app.Live(app.State.Look with{HoverExpand=false});
            Position(overflowA);
            await System.Threading.Tasks.Task.Delay(520);
            CheckHover(!overflowA.PeekExpanded && overflowA.ActualHeight==savedA && !widget.PeekExpanded,"hover expand disabled in appearance");
            Away(overflowA);app.Live(app.State.Look);app.EndPreview();
            await System.Threading.Tasks.Task.Delay(90);
            Position(overflowA);
            await System.Threading.Tasks.Task.Delay(100);
            Away(overflowA);
            await System.Threading.Tasks.Task.Delay(460);
            CheckHover(!overflowA.PeekExpanded && !overflowB.PeekExpanded && widget.ActualHeight==58 && art.ActualHeight==58,"fast pointer pass does not expand");
            Position(widget);
            await System.Threading.Tasks.Task.Delay(560);
            CheckHover(!widget.PeekExpanded && widget.ActualHeight==58 && !art.PeekExpanded && art.ActualHeight==58 && !overflowA.PeekExpanded && !overflowB.PeekExpanded,"hovering a fully folded widget never expands it");
            Away(widget);
            await System.Threading.Tasks.Task.Delay(130);
            Position(overflowA);
            CheckHover(await Until(()=>overflowA.PeekExpanded,900),"hover overflow expands after dwell");
            await System.Threading.Tasks.Task.Delay(80);
            CheckHover(overflowA.PeekExpanded && overflowA.ActualHeight>=390 && overflowA.Section.H==savedA
                && !overflowB.PeekExpanded && overflowB.ActualHeight==savedB
                && !widget.PeekExpanded && widget.ActualHeight==58 && widget.Section.H==h
                && !art.PeekExpanded && art.ActualHeight==58
                && !compactCard.PeekExpanded && compactCard.Content==steady,
                $"hover expands only the single overflow widget (height={overflowA.ActualHeight}, saved={savedA})");
            Away(overflowA);
            Position(overflowB);
            CheckHover(await Until(()=>overflowB.PeekExpanded && !overflowA.PeekExpanded,1000),"pointer switch hands peek to the second overflow widget");
            await System.Threading.Tasks.Task.Delay(80);
            CheckHover(overflowB.PeekExpanded && overflowB.ActualHeight>=390 && overflowB.Section.H==savedB
                && !overflowA.PeekExpanded && overflowA.ActualHeight==savedA && overflowA.Section.H==savedA
                && !widget.PeekExpanded && widget.ActualHeight==58
                && !compactCard.PeekExpanded && compactCard.Content==steady,
                $"only second overflow widget expanded, first restored (A={overflowA.ActualHeight}/{savedA}, B={overflowB.ActualHeight}/{savedB})");
            app.HoverHold();
            Away(overflowB);
            await System.Threading.Tasks.Task.Delay(900);
            CheckHover(overflowB.PeekExpanded && overflowB.ActualHeight>=390 && overflowB.Section.H==savedB,"drag and context menu hold keeps current preview");
            app.HoverRelease();
            CheckHover(await Until(()=>!overflowB.PeekExpanded && overflowB.ActualHeight==savedB,1400),"hover release then leave restores saved height");
            await System.Threading.Tasks.Task.Delay(90);
            CheckHover(overflowB.ActualHeight==savedB && overflowB.Section.H==savedB && !overflowB.PeekExpanded
                && overflowA.ActualHeight==savedA && overflowA.Section.H==savedA
                && compactCard.Content==steady && !compactCard.PeekExpanded,
                "hover leave restores saved size without changing Section.H or rebuilding tiles");
            Position(overflowA);
            CheckHover(await Until(()=>overflowA.PeekExpanded,900),"second overflow expands again");
            Away(overflowA);
            Position(widget);
            await System.Threading.Tasks.Task.Delay(980);
            CheckHover(!overflowA.PeekExpanded && overflowA.ActualHeight==savedA && overflowA.Section.H==savedA
                && !widget.PeekExpanded && widget.ActualHeight==58
                && !overflowB.PeekExpanded && overflowB.ActualHeight==savedB,
                "moving onto a folded widget closes the peek and never expands the folded card");
            Away(widget);
            Position(overflowA);
            CheckHover(await Until(()=>overflowA.PeekExpanded,900),"overflow expands for manual toggle check");
            app.HoverManualToggle(overflowA);
            CheckHover(!overflowA.PeekExpanded,"manual toggle resets peek state immediately");
            overflowA.Render();
            await System.Threading.Tasks.Task.Delay(130);
            CheckHover(overflowA.ActualHeight==savedA && overflowA.Section.H==savedA,"manual toggle collapses preview to saved height");
            Away(overflowA);
            await System.Threading.Tasks.Task.Delay(350);
            System.Windows.Forms.Cursor.Position=pointer;
            foreach(var w in widgets)w.Topmost=false;
            app.Change(()=>{widget.Section.Folded=false;art.Section.Folded=false;});
            await System.Threading.Tasks.Task.Delay(120);
            app.ShowBoard();
            board.Query.Text="AI";
            await System.Threading.Tasks.Task.Delay(150);
            Check(board.IsVisible && board.BoardGrid.Children.Count>=1 && !Application.Current.Windows.OfType<Widget>().Any(),"return to dashboard and search");
            board.Query.Clear();
            board.Width=790;board.Height=560;
            app.State.Compact=true;app.Draw();
            await System.Threading.Tasks.Task.Delay(240);
            Capture(board,"compact.png");
            Check(board.BoardGrid.ColumnDefinitions.Count==2,"responsive compact layout");
            var d=new SectionDialog(null,1){Owner=board};
            d.Show();
            await System.Threading.Tasks.Task.Delay(140);
            Capture(d,"dialog.png");
            d.Close();
            var a=new AppearanceDialog(app){Owner=board};
            a.Show();
            await System.Threading.Tasks.Task.Delay(220);
            Capture(a,"appearance.png");
            Click(a,"清透面板");Click(a,"亚克力");
            Check(a.Value.Frost,"dashboard mode switching");
            a.Close();
            var m=((Card)board.BoardGrid.Children[0]).Options();
            m.PlacementTarget=board;m.IsOpen=true;
            await System.Threading.Tasks.Task.Delay(200);
            CaptureVisual(m,"menu.png");m.IsOpen=false;
            var fm=Card.FileMenu(app,board,app.State.All.First(),app.State.Groups[0]);
            fm.PlacementTarget=board;fm.IsOpen=true;
            await System.Threading.Tasks.Task.Delay(180);
            CaptureVisual(fm,"file-menu.png");fm.IsOpen=false;
            var root=Directory.CreateTempSubdirectory("RdDesktop-");
            try
            {
                app.TestDesktop(root.FullName);
                var folder=Directory.CreateDirectory(Path.Combine(root.FullName,"Project")).FullName;
                var file=Path.Combine(root.FullName,"Project.txt");
                File.WriteAllText(file,"test");
                var link=Path.Combine(root.FullName,"App.lnk");File.WriteAllText(link,"test");
                await System.Threading.Tasks.Task.Delay(920);
                Check(app.State.Loose.Count==3 && app.Windows.OfType<Loose>().Count()==3,"watcher shows three new desktop icons");
                var loose=app.Windows.OfType<Loose>().Single(l=>l.FilePath==folder);
                Capture(loose,"loose.png");
                Check(app.Windows.OfType<Loose>().All(ToolStyle),"loose icons hidden from window switcher");
                var before=Pixels(loose);
                var picker=new AppearanceDialog(app){Owner=board};
                picker.Show();picker.UpdateLayout();
                var swatch=Find<Button>(picker).Where(b=>b.Width==43 && b.Height==39).ElementAt(3);
                swatch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,swatch));
                await System.Threading.Tasks.Task.Delay(80);
                Check(picker.Value.FolderColor==3 && !Pixels(loose).SequenceEqual(before),"folder recolors immediately on swatch click");
                Click(picker,"恢复默认外观");picker.Close();
                await System.Threading.Tasks.Task.Delay(80);
                Check(Pixels(loose).SequenceEqual(before),"folder restores original color");
                var newFile=Path.Combine(root.FullName,"New.txt");
                File.Move(file,newFile);
                await System.Threading.Tasks.Task.Delay(620);
                Check(app.State.Loose.Contains(newFile) && !app.State.Loose.Contains(file),"renaming keeps a new file ungrouped");
                var target=(Card)board.BoardGrid.Children[0];
                target.AcceptDrop(new DataObject("GridDesk.LoosePath",folder),null);
                ((Card)board.BoardGrid.Children[0]).AcceptDrop(new DataObject("GridDesk.LoosePath",link),null);
                await System.Threading.Tasks.Task.Delay(125);
                Check(app.Windows.OfType<Loose>().Count()==1 && app.State.Groups[0].Paths.Contains(folder) && Directory.Exists(folder),"dropping into group removes desktop icon only");
                board.Query.Text="Project";
                await System.Threading.Tasks.Task.Delay(160);
                Capture(board,"folder-search.png");
                var boardFolder=Find<Button>(board).Single(b=>(b.Tag as string)==folder);
                boardFolder.BringIntoView();
                await System.Threading.Tasks.Task.Delay(110);
                var originalPixels=Pixels(boardFolder);
                Check(originalPixels.Any(b=>b!=0),"visible folder test tile");
                app.Live(app.State.Look with {FolderColor=4});
                await System.Threading.Tasks.Task.Delay(85);
                Check(boardFolder.IsLoaded && !Pixels(boardFolder).SequenceEqual(originalPixels),"live folder recolor in existing dashboard list");
                app.Live(app.State.Look);app.EndPreview();
                board.Query.Clear();app.Undo();app.Undo();await System.Threading.Tasks.Task.Delay(125);
                Check(app.Windows.OfType<Loose>().Count()==3,"undo grouping restores desktop icons");
                Check(Visuals.Picture(Path.GetFullPath("active.png"))!=null,"load local background image");
                app.Change(()=>app.State.Look=new Appearance(63,30,2,Path.GetFullPath("active.png"),"Clear"));
                await System.Threading.Tasks.Task.Delay(120);
                Check(((Card)board.BoardGrid.Children[0]).CornerRadius.TopLeft==30,"apply global radius");
                var custom=new AppearanceDialog(app){Owner=board};
                custom.Show();
                Click(custom,"毛玻璃");Click(custom,"清透面板");
                Check(custom.Value==app.State.Look,"mode changes retain image path, folder color and slider settings");
                Click(custom,"恢复默认外观");
                Check(custom.Value==new Appearance(),"reset with background image");
                custom.Close();
            }
            finally { root.Delete(true); }
            app.Quit();
        }
        catch(Exception e){File.AppendAllText(report,e.ToString());Application.Current.Shutdown(1);}
    }
    static void CaptureGlass(Widget w,string name)
    {
        var origin=w.PointToScreen(new Point(0,0));
        var edge=w.PointToScreen(new Point(w.ActualWidth,w.ActualHeight));
        using var picture=new System.Drawing.Bitmap((int)(edge.X-origin.X),(int)(edge.Y-origin.Y));
        using var graphics=System.Drawing.Graphics.FromImage(picture);
        graphics.CopyFromScreen((int)origin.X,(int)origin.Y,0,0,picture.Size);
        picture.Save(name,System.Drawing.Imaging.ImageFormat.Png);
    }
    static void Capture(Window window,string path)=>CaptureVisual(window,path);
    static void CaptureVisual(FrameworkElement window,string path)
    {
        window.UpdateLayout();
        var b=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);
        b.Render(window);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(b));
        using var stream=File.Create(path);png.Save(stream);
    }
}


